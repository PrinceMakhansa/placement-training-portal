namespace PlacementPortal.Api.Services;

using System.Text.Json;
using Microsoft.Extensions.Logging;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Dtos;

public class ScoringService : IScoringService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly IPistonService _pistonService;
    private readonly ILogger<ScoringService> _logger;

    public ScoringService(IPistonService pistonService, ILogger<ScoringService> logger)
    {
        _pistonService = pistonService;
        _logger = logger;
    }

    public async Task<AttemptScoreResult> ScoreAttemptAsync(
        Test test,
        IReadOnlyList<Question> questions,
        IReadOnlyList<UserAnswer> answers,
        CancellationToken cancellationToken = default)
    {
        var answersByQuestionId = answers.ToLookup(a => a.QuestionId);
        var questionResults = new List<QuestionScoreResult>(questions.Count);

        foreach (var question in questions)
        {
            var answer = answersByQuestionId[question.Id].FirstOrDefault();
            var result = await ScoreQuestionAsync(question, answer, cancellationToken);
            questionResults.Add(result);
        }

        var totalScore = Math.Round(questionResults.Sum(q => q.ScoreAwarded), 2);
        var maxScore = questions.Count;

        return new AttemptScoreResult(totalScore, maxScore, questionResults);
    }

    private async Task<QuestionScoreResult> ScoreQuestionAsync(
        Question question,
        UserAnswer? answer,
        CancellationToken cancellationToken)
    {
        if (string.Equals(question.Type, QuestionType.Mcq, StringComparison.OrdinalIgnoreCase))
        {
            return ScoreMcqQuestion(question, answer);
        }

        if (string.Equals(question.Type, QuestionType.Coding, StringComparison.OrdinalIgnoreCase))
        {
            return await ScoreCodingQuestionAsync(question, answer, cancellationToken);
        }

        return new QuestionScoreResult(question.Id, false, 0.0m, null);
    }

    private static QuestionScoreResult ScoreMcqQuestion(Question question, UserAnswer? answer)
    {
        var isCorrect = answer?.SelectedOptionIndex != null
            && question.CorrectOptionIndex != null
            && answer.SelectedOptionIndex == question.CorrectOptionIndex;

        var scoreAwarded = isCorrect ? 1.0m : 0.0m;

        return new QuestionScoreResult(question.Id, isCorrect, scoreAwarded, null);
    }

    private async Task<QuestionScoreResult> ScoreCodingQuestionAsync(
        Question question,
        UserAnswer? answer,
        CancellationToken cancellationToken)
    {
        List<CodingTestCaseDto>? testCases = null;
        if (!string.IsNullOrWhiteSpace(question.TestCases))
        {
            try
            {
                testCases = JsonSerializer.Deserialize<List<CodingTestCaseDto>>(question.TestCases, JsonOptions);
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Failed to deserialize test cases for question {QuestionId}", question.Id);
                testCases = null;
            }
        }

        if (testCases == null || testCases.Count == 0 || string.IsNullOrWhiteSpace(answer?.Code))
        {
            return new QuestionScoreResult(
                question.Id,
                IsCorrect: false,
                ScoreAwarded: 0.0m,
                ExecutionDetails: Array.Empty<TestCaseExecutionDto>()
            );
        }

        var language = !string.IsNullOrWhiteSpace(answer.Language)
            ? answer.Language
            : (!string.IsNullOrWhiteSpace(question.Language) ? question.Language : "python");

        var code = answer.Code;

        var executionTasks = testCases.Select(async (testCase, index) =>
        {
            var result = await _pistonService.ExecuteCodeAsync(
                language,
                code,
                testCase.Input ?? string.Empty,
                cancellationToken
            );

            var normalizedActual = (result.Stdout ?? string.Empty).Trim().Replace("\r\n", "\n");
            var normalizedExpected = (testCase.ExpectedOutput ?? string.Empty).Trim().Replace("\r\n", "\n");
            var passed = result.Success && normalizedActual == normalizedExpected;
            var error = result.CompileError ?? (!result.Success ? result.Stderr : null);

            return new TestCaseExecutionDto(
                CaseIndex: index,
                Input: testCase.Input ?? string.Empty,
                ExpectedOutput: testCase.ExpectedOutput ?? string.Empty,
                ActualOutput: result.Stdout ?? string.Empty,
                Passed: passed,
                Error: error,
                IsSample: testCase.IsSample
            );
        });

        var executionDetails = await Task.WhenAll(executionTasks);
        var passedCount = executionDetails.Count(c => c.Passed);
        var totalCases = testCases.Count;

        var scoreAwarded = Math.Round((decimal)passedCount / totalCases, 2);
        var isCorrect = passedCount == totalCases;

        return new QuestionScoreResult(
            QuestionId: question.Id,
            IsCorrect: isCorrect,
            ScoreAwarded: scoreAwarded,
            ExecutionDetails: executionDetails
        );
    }
}
