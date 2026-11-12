namespace PlacementPortal.Api.Services;

using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using PlacementPortal.Api.Common;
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
        var maxScore = questionResults.Sum(q => q.MaxScore);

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

        var maxScore = GetQuestionMaxScore(question);
        return new QuestionScoreResult(question.Id, false, 0.0m, null, maxScore);
    }

    private static int GetQuestionMaxScore(Question question)
    {
        var difficulty = (question.Difficulty ?? Difficulty.Easy).Trim().ToLowerInvariant();
        var multiplier = difficulty switch
        {
            Difficulty.Medium => 2,
            Difficulty.Hard => 3,
            _ => 1
        };
        var basePoints = string.Equals(question.Type, QuestionType.Coding, StringComparison.OrdinalIgnoreCase)
            ? 20
            : 10;

        return basePoints * multiplier;
    }

    private static QuestionScoreResult ScoreMcqQuestion(Question question, UserAnswer? answer)
    {
        var isCorrect = answer?.SelectedOptionIndex != null
            && question.CorrectOptionIndex != null
            && answer.SelectedOptionIndex == question.CorrectOptionIndex;

        var maxScore = GetQuestionMaxScore(question);
        var scoreAwarded = isCorrect ? (decimal)maxScore : 0.0m;

        return new QuestionScoreResult(question.Id, isCorrect, scoreAwarded, null, maxScore);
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
                ExecutionDetails: Array.Empty<TestCaseExecutionDto>(),
                MaxScore: GetQuestionMaxScore(question)
            );
        }

        var language = !string.IsNullOrWhiteSpace(answer.Language)
            ? answer.Language
            : (!string.IsNullOrWhiteSpace(question.Language) ? question.Language : "python");

        var code = CodingHarness.Wrap(language, answer.Code);

        var executionTasks = testCases.Select(async (testCase, index) =>
        {
            var result = await _pistonService.ExecuteCodeAsync(
                language,
                code,
                testCase.Input ?? string.Empty,
                cancellationToken
            );

            var passed = result.Success && OutputComparer.Matches(result.Stdout, testCase.ExpectedOutput);
            var error = result.CompileError ?? (!result.Success ? result.Stderr : null);

            return (Details: new TestCaseExecutionDto(
                CaseIndex: index,
                Input: testCase.Input ?? string.Empty,
                ExpectedOutput: testCase.ExpectedOutput ?? string.Empty,
                ActualOutput: result.Stdout ?? string.Empty,
                Passed: passed,
                Error: error,
                IsSample: testCase.IsSample
            ), Failure: result.Failure);
        });

        var executionResults = await Task.WhenAll(executionTasks);
        if (executionResults.Any(r => r.Failure == ExecutionFailureKind.Infrastructure))
        {
            throw new ApiException(
                StatusCodes.Status503ServiceUnavailable,
                ErrorCodes.CodeExecutionUnavailable,
                "Code execution is temporarily unavailable. Your answers are saved; please retry.");
        }

        var executionDetails = executionResults.Select(r => r.Details).ToArray();
        var passedCount = executionDetails.Count(c => c.Passed);
        var totalCases = testCases.Count;

        var maxScore = GetQuestionMaxScore(question);
        var scoreAwarded = Math.Round(maxScore * ((decimal)passedCount / totalCases), 2);
        var isCorrect = passedCount == totalCases;

        return new QuestionScoreResult(
            QuestionId: question.Id,
            IsCorrect: isCorrect,
            ScoreAwarded: scoreAwarded,
            ExecutionDetails: executionDetails,
            MaxScore: maxScore
        );
    }
}
