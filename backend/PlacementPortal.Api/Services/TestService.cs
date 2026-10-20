using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Dtos;

namespace PlacementPortal.Api.Services;

public class TestService(PlacementPortalDbContext db)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly string[] TestQuestionTypes = [QuestionType.Mcq, QuestionType.Coding];

    public async Task<TestSummaryDto> CreateTestAsync(
        int userId,
        CreateTestRequest request,
        CancellationToken cancellationToken = default)
    {
        var validationError = ValidateCreateTest(request);
        if (validationError != null)
        {
            throw new ApiException(ErrorCodes.ValidationError, validationError, StatusCodes.Status400BadRequest);
        }

        var topics = NormalizeTopics(request.Topics!);
        var type = request.Type!.Trim().ToLowerInvariant();
        var difficulty = string.IsNullOrWhiteSpace(request.Difficulty)
            ? null
            : request.Difficulty.Trim().ToLowerInvariant();
        var mode = string.IsNullOrWhiteSpace(request.Mode)
            ? TestMode.Normal
            : request.Mode.Trim().ToLowerInvariant();

        var poolQuery = db.Questions
            .AsNoTracking()
            .Where(q => q.Status == QuestionStatus.Approved);
        poolQuery = poolQuery.Where(q => q.Type == type);
        poolQuery = poolQuery.Where(q => topics.Contains(q.Topic));
        if (difficulty != null)
        {
            poolQuery = poolQuery.Where(q => q.Difficulty == difficulty);
        }

        var available = await poolQuery.CountAsync(cancellationToken);
        if (available < request.QuestionCount)
        {
            throw new ApiException(
                ErrorCodes.InsufficientQuestions,
                $"Only {available} questions match this configuration. Available: {available}. Reduce the question count or adjust the filters.",
                StatusCodes.Status400BadRequest);
        }

        var candidateIds = await poolQuery
            .Select(q => q.Id)
            .ToListAsync(cancellationToken);
        Shuffle(candidateIds);
        var selectedIds = candidateIds.Take(request.QuestionCount).ToList();

        var test = new Test
        {
            CreatedById = userId,
            Topics = JsonSerializer.Serialize(topics, JsonOptions),
            Type = type,
            Difficulty = difficulty,
            QuestionCount = request.QuestionCount,
            TimeLimitMinutes = request.TimeLimitMinutes,
            Mode = mode,
            CreatedAt = DateTime.UtcNow
        };

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        db.Tests.Add(test);
        await db.SaveChangesAsync(cancellationToken);

        db.TestQuestions.AddRange(selectedIds.Select((questionId, index) => new TestQuestion
        {
            TestId = test.Id,
            QuestionId = questionId,
            OrderIndex = index
        }));
        await db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return MapToSummaryDto(test);
    }

    public async Task<TestSummaryDto> GetTestAsync(
        int testId,
        int userId,
        CancellationToken cancellationToken = default)
    {
        var test = await db.Tests
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == testId && t.CreatedById == userId, cancellationToken);

        if (test is null)
        {
            throw new ApiException(ErrorCodes.NotFound, "Test not found.", StatusCodes.Status404NotFound);
        }

        return MapToSummaryDto(test);
    }

    public static string? ValidateCreateTest(CreateTestRequest? request)
    {
        if (request is null)
        {
            return "Request body cannot be null.";
        }

        var topics = request.Topics?
            .Where(topic => !string.IsNullOrWhiteSpace(topic))
            .Select(topic => topic.Trim().ToLowerInvariant())
            .Distinct()
            .ToList();

        if (topics is null || topics.Count == 0)
        {
            return "At least one topic is required.";
        }

        if (topics.Count > TopicConstants.All.Length)
        {
            return $"At most {TopicConstants.All.Length} topics are allowed.";
        }

        var invalidTopic = topics.FirstOrDefault(topic => !TopicConstants.All.Contains(topic));
        if (invalidTopic != null)
        {
            return $"Topic '{invalidTopic}' is invalid. Valid topics: {string.Join(", ", TopicConstants.All)}.";
        }

        if (string.IsNullOrWhiteSpace(request.Type) ||
            !TestQuestionTypes.Contains(request.Type.Trim().ToLowerInvariant()))
        {
            return "Type must be 'mcq' or 'coding'.";
        }

        if (!string.IsNullOrWhiteSpace(request.Difficulty) &&
            !Difficulty.All.Contains(request.Difficulty.Trim().ToLowerInvariant()))
        {
            return $"Difficulty '{request.Difficulty}' is invalid. Valid difficulties: {string.Join(", ", Difficulty.All)}.";
        }

        if (request.QuestionCount is < 5 or > 50)
        {
            return "Question count must be between 5 and 50.";
        }

        if (request.TimeLimitMinutes is < 5 or > 120)
        {
            return "Time limit must be between 5 and 120 minutes.";
        }

        if (!string.IsNullOrWhiteSpace(request.Mode) &&
            !TestMode.IsValid(request.Mode.Trim().ToLowerInvariant()))
        {
            return $"Mode '{request.Mode}' is invalid. Valid modes: {string.Join(", ", TestMode.All)}.";
        }

        return null;
    }

    public static TestSummaryDto MapToSummaryDto(Test test)
    {
        IReadOnlyList<string> topics;
        try
        {
            topics = JsonSerializer.Deserialize<List<string>>(test.Topics, JsonOptions) ?? [];
        }
        catch (JsonException)
        {
            topics = [];
        }

        return new TestSummaryDto(
            Id: test.Id,
            Topics: topics,
            Type: test.Type,
            Difficulty: test.Difficulty,
            QuestionCount: test.QuestionCount,
            TimeLimitMinutes: test.TimeLimitMinutes,
            Mode: test.Mode,
            CreatedAt: test.CreatedAt
        );
    }

    private static List<string> NormalizeTopics(IReadOnlyList<string> topics) =>
        topics
            .Where(topic => !string.IsNullOrWhiteSpace(topic))
            .Select(topic => topic.Trim().ToLowerInvariant())
            .Distinct()
            .ToList();

    private static void Shuffle<T>(IList<T> items)
    {
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = Random.Shared.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}
