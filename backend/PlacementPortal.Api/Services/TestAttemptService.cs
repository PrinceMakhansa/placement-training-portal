using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Dtos;

namespace PlacementPortal.Api.Services;

public class TestAttemptService(
    PlacementPortalDbContext db,
    IPistonService pistonService,
    IScoringService scoringService,
    ILogger<TestAttemptService> logger,
    ILeaderboardNotifier? leaderboardNotifier = null)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task<StartAttemptResponse> StartAttemptAsync(
        int testId,
        int userId,
        CancellationToken ct = default)
    {
        var test = await db.Tests
            .Include(t => t.Questions.OrderBy(q => q.OrderIndex))
                .ThenInclude(tq => tq.Question)
            .FirstOrDefaultAsync(t => t.Id == testId, ct);

        if (test == null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, ErrorCodes.TestNotFound, "Test not found.");
        }

        var hasActiveAttempt = await db.TestAttempts
            .AnyAsync(a => a.TestId == testId && a.UserId == userId && a.Status == AttemptStatus.InProgress, ct);

        if (hasActiveAttempt)
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                ErrorCodes.AttemptInProgress,
                "You already have an in-progress attempt for this test.");
        }

        var startedAt = DateTime.UtcNow;
        var expiresAt = startedAt.AddMinutes(test.TimeLimitMinutes);

        var attempt = new TestAttempt
        {
            TestId = test.Id,
            UserId = userId,
            Status = AttemptStatus.InProgress,
            StartedAt = startedAt,
            ExpiresAt = expiresAt,
            IsAutoSubmitted = false,
            IsFlagged = false,
            ViolationCount = 0
        };

        db.TestAttempts.Add(attempt);
        await db.SaveChangesAsync(ct);

        var sanitizedQuestions = test.Questions
            .OrderBy(tq => tq.OrderIndex)
            .Select(tq => tq.Question!)
            .Where(q => q != null)
            .Select(SanitizeQuestion)
            .ToList();

        return new StartAttemptResponse(
            AttemptId: attempt.Id,
            TestId: test.Id,
            Status: attempt.Status,
            ServerTime: startedAt,
            ExpiresAt: expiresAt,
            TimeLimitMinutes: test.TimeLimitMinutes,
            Mode: test.Mode,
            Questions: sanitizedQuestions
        );
    }

    public async Task<AttemptProgressResponse> GetAttemptProgressAsync(
        int attemptId,
        int userId,
        CancellationToken ct = default)
    {
        var attempt = await db.TestAttempts
            .Include(a => a.Test)
                .ThenInclude(t => t!.Questions.OrderBy(q => q.OrderIndex))
                    .ThenInclude(tq => tq.Question)
            .Include(a => a.Answers)
            .FirstOrDefaultAsync(a => a.Id == attemptId, ct);

        if (attempt == null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, ErrorCodes.AttemptNotFound, "Attempt not found.");
        }

        if (attempt.UserId != userId)
        {
            throw new ApiException(StatusCodes.Status403Forbidden, ErrorCodes.Forbidden, "You do not have permission to access this attempt.");
        }

        var serverTime = DateTime.UtcNow;
        var remainingSeconds = Math.Max(0, (int)(attempt.ExpiresAt - serverTime).TotalSeconds);

        var questions = attempt.Test?.Questions
            .OrderBy(tq => tq.OrderIndex)
            .Select(tq => tq.Question!)
            .Where(q => q != null)
            .Select(SanitizeQuestion)
            .ToList() ?? (IReadOnlyList<SanitizedQuestionDto>)Array.Empty<SanitizedQuestionDto>();

        var answers = attempt.Answers
            .Select(a => new UserAnswerProgressDto(
                QuestionId: a.QuestionId,
                SelectedOptionIndex: a.SelectedOptionIndex,
                Code: a.Code,
                Language: a.Language,
                AnsweredAt: a.AnsweredAt,
                UpdatedAt: a.UpdatedAt
            ))
            .ToList();

        return new AttemptProgressResponse(
            AttemptId: attempt.Id,
            TestId: attempt.TestId,
            Status: attempt.Status,
            ServerTime: serverTime,
            ExpiresAt: attempt.ExpiresAt,
            RemainingSeconds: remainingSeconds,
            Questions: questions,
            Answers: answers,
            Mode: attempt.Test?.Mode ?? "normal",
            ViolationCount: attempt.ViolationCount,
            IsFlagged: attempt.IsFlagged
        );
    }

    public async Task<SaveAnswerResponse> SaveAnswerAsync(
        int attemptId,
        int questionId,
        int userId,
        SaveAnswerRequest request,
        CancellationToken ct = default)
    {
        var attempt = await db.TestAttempts
            .Include(a => a.Test)
                .ThenInclude(t => t!.Questions)
            .FirstOrDefaultAsync(a => a.Id == attemptId, ct);

        if (attempt == null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, ErrorCodes.AttemptNotFound, "Attempt not found.");
        }

        if (attempt.UserId != userId)
        {
            throw new ApiException(StatusCodes.Status403Forbidden, ErrorCodes.Forbidden, "You do not have permission to modify this attempt.");
        }

        if (attempt.Status != AttemptStatus.InProgress)
        {
            throw new ApiException(StatusCodes.Status409Conflict, ErrorCodes.AttemptNotActive, "This attempt is not active.");
        }

        if (DateTime.UtcNow > attempt.ExpiresAt)
        {
            throw new ApiException(StatusCodes.Status409Conflict, ErrorCodes.TestExpired, "The time limit for this test has expired.");
        }

        var questionBelongs = attempt.Test?.Questions.Any(tq => tq.QuestionId == questionId)
            ?? await db.TestQuestions.AnyAsync(tq => tq.TestId == attempt.TestId && tq.QuestionId == questionId, ct);

        if (!questionBelongs)
        {
            throw new ApiException(StatusCodes.Status404NotFound, ErrorCodes.QuestionNotFound, "Question does not belong to this test.");
        }

        var answer = await db.UserAnswers
            .FirstOrDefaultAsync(a => a.AttemptId == attemptId && a.QuestionId == questionId, ct);

        var now = DateTime.UtcNow;

        if (answer != null)
        {
            answer.SelectedOptionIndex = request.SelectedOptionIndex;
            answer.Code = request.Code;
            answer.Language = request.Language;
            answer.UpdatedAt = now;
        }
        else
        {
            answer = new UserAnswer
            {
                AttemptId = attemptId,
                QuestionId = questionId,
                SelectedOptionIndex = request.SelectedOptionIndex,
                Code = request.Code,
                Language = request.Language,
                AnsweredAt = now,
                UpdatedAt = now
            };
            db.UserAnswers.Add(answer);
        }

        await db.SaveChangesAsync(ct);

        return new SaveAnswerResponse(
            QuestionId: questionId,
            AnsweredAt: answer.AnsweredAt,
            UpdatedAt: answer.UpdatedAt
        );
    }

    public async Task<IReadOnlyList<TestCaseExecutionDto>> RunSampleCasesAsync(
        int attemptId,
        int userId,
        RunSampleRequest request,
        CancellationToken ct = default)
    {
        var attempt = await db.TestAttempts
            .Include(a => a.Test)
                .ThenInclude(t => t!.Questions)
            .FirstOrDefaultAsync(a => a.Id == attemptId, ct);

        if (attempt == null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, ErrorCodes.AttemptNotFound, "Attempt not found.");
        }

        if (attempt.UserId != userId)
        {
            throw new ApiException(StatusCodes.Status403Forbidden, ErrorCodes.Forbidden, "You do not have permission to run sample cases for this attempt.");
        }

        if (attempt.Status != AttemptStatus.InProgress)
        {
            throw new ApiException(StatusCodes.Status409Conflict, ErrorCodes.AttemptNotActive, "This attempt is not active.");
        }

        if (DateTime.UtcNow > attempt.ExpiresAt)
        {
            throw new ApiException(StatusCodes.Status409Conflict, ErrorCodes.TestExpired, "The time limit for this test has expired.");
        }

        var questionBelongs = attempt.Test?.Questions.Any(tq => tq.QuestionId == request.QuestionId)
            ?? await db.TestQuestions.AnyAsync(tq => tq.TestId == attempt.TestId && tq.QuestionId == request.QuestionId, ct);

        if (!questionBelongs)
        {
            throw new ApiException(StatusCodes.Status404NotFound, ErrorCodes.QuestionNotFound, "Question does not belong to this test.");
        }

        var question = await db.Questions.FirstOrDefaultAsync(q => q.Id == request.QuestionId, ct);
        if (question == null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, ErrorCodes.QuestionNotFound, "Question not found.");
        }

        List<CodingTestCaseDto>? allCases = null;
        if (!string.IsNullOrWhiteSpace(question.TestCases))
        {
            try
            {
                allCases = JsonSerializer.Deserialize<List<CodingTestCaseDto>>(question.TestCases, JsonOptions);
            }
            catch (JsonException ex)
            {
                logger.LogWarning(ex, "Failed to deserialize test cases for question {QuestionId}", question.Id);
                allCases = null;
            }
        }

        var sampleCases = allCases?.Where(tc => tc.IsSample).ToList() ?? [];
        if (sampleCases.Count == 0)
        {
            return Array.Empty<TestCaseExecutionDto>();
        }

        var tasks = sampleCases.Select(async (testCase, index) =>
        {
            var result = await pistonService.ExecuteCodeAsync(
                request.Language,
                request.Code,
                testCase.Input ?? string.Empty,
                ct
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
                IsSample: true
            );
        });

        var results = await Task.WhenAll(tasks);
        return results;
    }

    public async Task<SubmitAttemptResponse> SubmitAttemptAsync(
        int attemptId,
        int userId,
        SubmitAttemptRequest request,
        CancellationToken ct = default)
    {
        var attempt = await db.TestAttempts
            .Include(a => a.Test)
                .ThenInclude(t => t!.Questions.OrderBy(q => q.OrderIndex))
                    .ThenInclude(tq => tq.Question)
            .Include(a => a.Answers)
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.Id == attemptId, ct);

        if (attempt == null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, ErrorCodes.AttemptNotFound, "Attempt not found.");
        }

        if (attempt.UserId != userId)
        {
            throw new ApiException(StatusCodes.Status403Forbidden, ErrorCodes.Forbidden, "You do not have permission to submit this attempt.");
        }

        // Idempotency check: If attempt.Status == AttemptStatus.Submitted, return existing score and submission details immediately!
        if (attempt.Status == AttemptStatus.Submitted)
        {
            return new SubmitAttemptResponse(
                AttemptId: attempt.Id,
                Score: attempt.Score ?? 0m,
                MaxScore: attempt.MaxScore ?? 0,
                IsAutoSubmitted: attempt.IsAutoSubmitted,
                IsFlagged: attempt.IsFlagged,
                SubmittedAt: attempt.SubmittedAt ?? DateTime.UtcNow
            );
        }

        if (attempt.Status != AttemptStatus.InProgress)
        {
            throw new ApiException(StatusCodes.Status409Conflict, ErrorCodes.AttemptNotActive, "Attempt is not in progress.");
        }

        var now = DateTime.UtcNow;
        if (now > attempt.ExpiresAt || request.AutoSubmitted == true)
        {
            attempt.IsAutoSubmitted = true;
        }

        if (attempt.Test == null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, ErrorCodes.TestNotFound, "Associated test not found.");
        }

        var questions = attempt.Test.Questions
            .OrderBy(tq => tq.OrderIndex)
            .Select(tq => tq.Question!)
            .Where(q => q != null)
            .ToList();

        var answers = attempt.Answers.ToList();

        var scoreResult = await scoringService.ScoreAttemptAsync(attempt.Test, questions, answers, ct);

        var existingAnswersByQuestionId = attempt.Answers
            .GroupBy(a => a.QuestionId)
            .ToDictionary(g => g.Key, g => g.Last());

        foreach (var qResult in scoreResult.QuestionScores)
        {
            if (existingAnswersByQuestionId.TryGetValue(qResult.QuestionId, out var existingAnswer))
            {
                existingAnswer.IsCorrect = qResult.IsCorrect;
                existingAnswer.ScoreAwarded = qResult.ScoreAwarded;
                existingAnswer.ExecutionOutput = qResult.ExecutionDetails != null
                    ? JsonSerializer.Serialize(qResult.ExecutionDetails, JsonOptions)
                    : null;
                existingAnswer.UpdatedAt = now;
            }
            else
            {
                var newAnswer = new UserAnswer
                {
                    AttemptId = attempt.Id,
                    QuestionId = qResult.QuestionId,
                    IsCorrect = qResult.IsCorrect,
                    ScoreAwarded = qResult.ScoreAwarded,
                    ExecutionOutput = qResult.ExecutionDetails != null
                        ? JsonSerializer.Serialize(qResult.ExecutionDetails, JsonOptions)
                        : null,
                    AnsweredAt = now,
                    UpdatedAt = now
                };
                db.UserAnswers.Add(newAnswer);
            }
        }

        attempt.Score = scoreResult.TotalScore;
        attempt.MaxScore = scoreResult.MaxScore;
        attempt.Status = AttemptStatus.Submitted;
        attempt.SubmittedAt = now;

        await db.SaveChangesAsync(ct);

        if (leaderboardNotifier != null)
        {
            try
            {
                await leaderboardNotifier.NotifyAttemptSubmittedAsync(attempt, attempt.Test, attempt.User, ct);
            }
            catch (Exception ex)
            {
                // A live-push failure must never fail the student's submission.
                logger.LogWarning(ex, "Failed to broadcast leaderboard update for attempt {AttemptId}", attempt.Id);
            }
        }

        return new SubmitAttemptResponse(
            AttemptId: attempt.Id,
            Score: attempt.Score.Value,
            MaxScore: attempt.MaxScore.Value,
            IsAutoSubmitted: attempt.IsAutoSubmitted,
            IsFlagged: attempt.IsFlagged,
            SubmittedAt: attempt.SubmittedAt.Value
        );
    }

    public async Task<FullAttemptResultResponse> GetAttemptResultsAsync(
        int attemptId,
        int userId,
        CancellationToken ct = default)
    {
        var attempt = await db.TestAttempts
            .Include(a => a.Test)
                .ThenInclude(t => t!.Questions.OrderBy(q => q.OrderIndex))
                    .ThenInclude(tq => tq.Question)
            .Include(a => a.Answers)
            .Include(a => a.Violations)
            .FirstOrDefaultAsync(a => a.Id == attemptId, ct);

        if (attempt == null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, ErrorCodes.AttemptNotFound, "Attempt not found.");
        }

        if (attempt.UserId != userId)
        {
            throw new ApiException(StatusCodes.Status403Forbidden, ErrorCodes.Forbidden, "You do not have permission to view this attempt.");
        }

        // Results contain answers/explanations; only reveal them once the attempt is finished.
        if (attempt.Status == AttemptStatus.InProgress)
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                ErrorCodes.AttemptNotActive,
                "Results are available after the attempt is submitted.");
        }

        var answersByQuestionId = attempt.Answers
            .GroupBy(a => a.QuestionId)
            .ToDictionary(g => g.Key, g => g.Last());

        var questions = attempt.Test?.Questions
            .OrderBy(tq => tq.OrderIndex)
            .Select(tq => tq.Question!)
            .Where(q => q != null)
            .ToList() ?? [];

        var fullAnswers = questions.Select(q =>
        {
            answersByQuestionId.TryGetValue(q.Id, out var ua);

            IReadOnlyList<TestCaseExecutionDto>? executionDetails = null;
            if (!string.IsNullOrWhiteSpace(ua?.ExecutionOutput))
            {
                try
                {
                    executionDetails = JsonSerializer.Deserialize<List<TestCaseExecutionDto>>(ua.ExecutionOutput, JsonOptions);
                }
                catch (JsonException ex)
                {
                    logger.LogWarning(ex, "Failed to deserialize execution output for user answer on question {QuestionId}", q.Id);
                    executionDetails = null;
                }
            }

            IReadOnlyList<string>? options = null;
            if (!string.IsNullOrWhiteSpace(q.Options))
            {
                try
                {
                    options = JsonSerializer.Deserialize<List<string>>(q.Options, JsonOptions);
                }
                catch (JsonException ex)
                {
                    logger.LogWarning(ex, "Failed to deserialize options for question {QuestionId}", q.Id);
                }
            }

            return new FullUserAnswerDto(
                QuestionId: q.Id,
                SelectedOptionIndex: ua?.SelectedOptionIndex,
                Code: ua?.Code,
                Language: ua?.Language,
                IsCorrect: ua?.IsCorrect,
                ScoreAwarded: ua?.ScoreAwarded,
                ExecutionOutput: executionDetails,
                Explanation: q.Explanation,
                CorrectOptionIndex: q.CorrectOptionIndex,
                Title: q.Title,
                Type: q.Type,
                Topic: q.Topic,
                Difficulty: q.Difficulty,
                Statement: q.Statement,
                Options: options
            );
        }).ToList();

        var topics = ParseTopics(attempt.Test?.Topics);

        return new FullAttemptResultResponse(
            AttemptId: attempt.Id,
            TestId: attempt.TestId,
            Status: attempt.Status,
            Score: attempt.Score,
            MaxScore: attempt.MaxScore,
            IsAutoSubmitted: attempt.IsAutoSubmitted,
            IsFlagged: attempt.IsFlagged,
            ViolationCount: attempt.ViolationCount,
            StartedAt: attempt.StartedAt,
            ExpiresAt: attempt.ExpiresAt,
            SubmittedAt: attempt.SubmittedAt,
            Answers: fullAnswers,
            TestTopics: topics,
            TestType: attempt.Test?.Type,
            Mode: attempt.Test?.Mode,
            Violations: attempt.Violations
                .OrderBy(v => v.OccurredAt)
                .Select(v => new AttemptViolationDto(v.Type, v.OccurredAt))
                .ToList()
        );
    }

    private static IReadOnlyList<string> ParseTopics(string? topicsJson)
    {
        if (string.IsNullOrWhiteSpace(topicsJson))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(topicsJson, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public async Task<RecordViolationResponse> RecordViolationAsync(
        int attemptId,
        int userId,
        RecordViolationRequest request,
        CancellationToken ct = default)
    {
        var attempt = await db.TestAttempts.FirstOrDefaultAsync(a => a.Id == attemptId, ct);
        if (attempt == null)
        {
            throw new ApiException(StatusCodes.Status404NotFound, ErrorCodes.AttemptNotFound, "Attempt not found.");
        }

        if (attempt.UserId != userId)
        {
            throw new ApiException(StatusCodes.Status403Forbidden, ErrorCodes.Forbidden, "You do not have permission to record violations for this attempt.");
        }

        if (attempt.Status != AttemptStatus.InProgress)
        {
            throw new ApiException(StatusCodes.Status409Conflict, ErrorCodes.AttemptNotActive, "This attempt is not active.");
        }

        if (DateTime.UtcNow > attempt.ExpiresAt)
        {
            throw new ApiException(StatusCodes.Status409Conflict, ErrorCodes.TestExpired, "The time limit for this test has expired.");
        }

        var normalizedType = (request.Type ?? "").Trim().ToLowerInvariant();
        if (!ViolationType.IsValid(normalizedType))
        {
            normalizedType = ViolationType.Other;
        }

        var violation = new TestViolation
        {
            AttemptId = attempt.Id,
            Type = normalizedType,
            OccurredAt = DateTime.UtcNow
        };

        db.TestViolations.Add(violation);
        attempt.ViolationCount++;
        if (attempt.ViolationCount >= 3)
        {
            attempt.IsFlagged = true;
        }

        await db.SaveChangesAsync(ct);

        return new RecordViolationResponse(attempt.ViolationCount, attempt.IsFlagged);
    }

    private static SanitizedQuestionDto SanitizeQuestion(Question question)
    {
        IReadOnlyList<string>? options = null;
        if (!string.IsNullOrWhiteSpace(question.Options))
        {
            try
            {
                options = JsonSerializer.Deserialize<List<string>>(question.Options, JsonOptions);
            }
            catch
            {
                options = null;
            }
        }

        IReadOnlyList<CodingTestCaseDto>? sampleTestCases = null;
        if (!string.IsNullOrWhiteSpace(question.TestCases))
        {
            try
            {
                var allCases = JsonSerializer.Deserialize<List<CodingTestCaseDto>>(question.TestCases, JsonOptions);
                sampleTestCases = allCases?.Where(tc => tc.IsSample).ToList();
            }
            catch
            {
                sampleTestCases = null;
            }
        }

        return new SanitizedQuestionDto(
            Id: question.Id,
            Title: question.Title,
            Type: question.Type,
            Topic: question.Topic,
            Difficulty: question.Difficulty,
            Statement: question.Statement,
            Options: options,
            Language: question.Language,
            StarterCode: question.StarterCode,
            SampleTestCases: sampleTestCases
        );
    }
}
