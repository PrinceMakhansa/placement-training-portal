using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Dtos;

namespace PlacementPortal.Api.Services;

public class MockInterviewService(PlacementPortalDbContext db)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<MockInterviewCreatedDto> CreateAsync(
        int userId,
        CreateMockInterviewRequest request,
        CancellationToken ct = default)
    {
        var topics = NormalizeTopics(request.Topics);
        var questionCount = request.QuestionCount ?? MockInterviewConstants.MaxQuestions;

        if (questionCount < MockInterviewConstants.MinQuestions ||
            questionCount > MockInterviewConstants.MaxQuestions)
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                ErrorCodes.ValidationError,
                $"Question count must be between {MockInterviewConstants.MinQuestions} and {MockInterviewConstants.MaxQuestions}.");
        }

        var poolQuery = db.Questions
            .AsNoTracking()
            .Where(q => q.Type == QuestionType.InterviewPrompt &&
                        q.Status == QuestionStatus.Approved &&
                        topics.Contains(q.Topic));

        var available = await poolQuery.CountAsync(ct);
        if (available < questionCount)
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                ErrorCodes.InsufficientQuestions,
                $"Only {available} interview prompts are available for the selected topics.");
        }

        var selectedIds = await poolQuery
            .OrderBy(_ => Guid.NewGuid())
            .Take(questionCount)
            .Select(q => q.Id)
            .ToListAsync(ct);

        var now = DateTime.UtcNow;
        var session = new MockInterviewSession
        {
            UserId = userId,
            Topics = JsonSerializer.Serialize(topics, JsonOptions),
            QuestionCount = questionCount,
            QuestionIds = JsonSerializer.Serialize(selectedIds, JsonOptions),
            StartedAt = now
        };

        db.MockInterviewSessions.Add(session);
        await db.SaveChangesAsync(ct);

        return new MockInterviewCreatedDto(session.Id, questionCount, topics, session.StartedAt);
    }

    public async Task<MockInterviewDetailDto> GetAsync(
        int sessionId,
        int userId,
        CancellationToken ct = default)
    {
        var session = await GetOwnedSessionAsync(sessionId, userId, ct);
        var questionIds = Deserialize<int>(session.QuestionIds) ?? [];

        List<Question> questions = questionIds.Count == 0
            ? []
            : await db.Questions
                .AsNoTracking()
                .Where(q => questionIds.Contains(q.Id))
                .ToListAsync(ct);

        var byId = questions.ToDictionary(q => q.Id);
        var prompts = new List<MockInterviewPromptDto>();
        for (var index = 0; index < questionIds.Count; index++)
        {
            if (!byId.TryGetValue(questionIds[index], out var question))
            {
                continue;
            }

            prompts.Add(new MockInterviewPromptDto(
                question.Id,
                index,
                question.Title,
                question.Topic,
                question.Difficulty,
                question.Statement,
                Deserialize<string>(question.ExpectedPoints) ?? []));
        }

        var answers = session.Answers
            .OrderBy(answer => answer.QuestionId)
            .Select(MapAnswer)
            .ToList();

        return new MockInterviewDetailDto(
            session.Id,
            Deserialize<string>(session.Topics) ?? [],
            session.QuestionCount,
            prompts,
            answers,
            session.TotalSelfScore,
            session.StartedAt,
            session.CompletedAt);
    }

    public async Task<MockInterviewAnswerDto> SaveAnswerAsync(
        int sessionId,
        int questionId,
        int userId,
        SaveMockInterviewAnswerRequest request,
        CancellationToken ct = default)
    {
        var session = await GetOwnedSessionAsync(sessionId, userId, ct);

        if (session.CompletedAt is not null)
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                ErrorCodes.Conflict,
                "This session is already completed.");
        }

        var questionIds = Deserialize<int>(session.QuestionIds) ?? [];
        if (!questionIds.Contains(questionId))
        {
            throw new ApiException(
                StatusCodes.Status404NotFound,
                ErrorCodes.QuestionNotFound,
                "This question is not part of the session.");
        }

        if (request.SelfRating is < 1 or > 5)
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                ErrorCodes.ValidationError,
                "Self rating must be between 1 and 5.");
        }

        var question = await db.Questions
            .AsNoTracking()
            .FirstOrDefaultAsync(q => q.Id == questionId, ct);

        var expectedPoints = question is null ? [] : Deserialize<string>(question.ExpectedPoints) ?? [];
        var scores = request.ChecklistSelfScores ?? [];

        if (scores.Count > 0 &&
            (scores.Count != expectedPoints.Count ||
             scores.Select(score => score.Point.Trim()).ToList()
                 .Zip(expectedPoints, (actual, expected) =>
                     string.Equals(actual, expected.Trim(), StringComparison.OrdinalIgnoreCase))
                 .Any(matches => !matches)))
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                ErrorCodes.ValidationError,
                "Checklist scores must match the question's expected points exactly, in order.");
        }

        if (scores.Any(score => score.Score is < 1 or > 5))
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                ErrorCodes.ValidationError,
                "Checklist scores must be between 1 and 5.");
        }

        var answer = session.Answers.FirstOrDefault(a => a.QuestionId == questionId);
        if (answer is null)
        {
            answer = new MockInterviewAnswer
            {
                SessionId = sessionId,
                QuestionId = questionId
            };
            session.Answers.Add(answer);
        }

        answer.ResponseNotes = string.IsNullOrWhiteSpace(request.ResponseNotes)
            ? null
            : request.ResponseNotes.Trim();
        answer.ChecklistSelfScores = scores.Count == 0
            ? null
            : JsonSerializer.Serialize(scores, JsonOptions);
        answer.SelfRating = request.SelfRating;
        answer.DurationSeconds = request.DurationSeconds;
        answer.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return MapAnswer(answer);
    }

    public async Task<CompleteMockInterviewDto> CompleteAsync(
        int sessionId,
        int userId,
        CancellationToken ct = default)
    {
        var session = await GetOwnedSessionAsync(sessionId, userId, ct);

        var rated = session.Answers
            .Where(answer => answer.SelfRating.HasValue)
            .Select(answer => answer.SelfRating!.Value)
            .ToList();

        decimal? total = rated.Count == 0
            ? null
            : Math.Round(rated.Sum() / (decimal)rated.Count, 2, MidpointRounding.AwayFromZero);

        if (session.CompletedAt is null)
        {
            session.CompletedAt = DateTime.UtcNow;
            session.TotalSelfScore = total;
            await db.SaveChangesAsync(ct);
        }

        return new CompleteMockInterviewDto(total, rated.Count);
    }

    public async Task<(IReadOnlyList<MockInterviewHistoryDto> Items, int Total)> GetHistoryAsync(
        int userId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = db.MockInterviewSessions
            .AsNoTracking()
            .Where(session => session.UserId == userId);

        var total = await query.CountAsync(ct);

        var entities = await query
            .OrderByDescending(session => session.StartedAt)
            .ThenByDescending(session => session.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var items = entities.Select(session => new MockInterviewHistoryDto(
                session.Id,
                Deserialize<string>(session.Topics) ?? [],
                session.QuestionCount,
                session.TotalSelfScore,
                session.StartedAt,
                session.CompletedAt))
            .ToList();

        return (items, total);
    }

    private async Task<MockInterviewSession> GetOwnedSessionAsync(
        int sessionId,
        int userId,
        CancellationToken ct)
    {
        var session = await db.MockInterviewSessions
            .Include(item => item.Answers)
            .FirstOrDefaultAsync(item => item.Id == sessionId, ct);

        if (session is null || session.UserId != userId)
        {
            throw new ApiException(
                StatusCodes.Status404NotFound,
                ErrorCodes.NotFound,
                "Mock interview session not found.");
        }

        return session;
    }

    private static IReadOnlyList<string> NormalizeTopics(IReadOnlyList<string>? topics)
    {
        if (topics is null || topics.Count == 0 || topics.Count > 3)
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                ErrorCodes.ValidationError,
                "Choose between 1 and 3 topics.");
        }

        var normalized = topics
            .Select(topic => (topic ?? string.Empty).Trim().ToLowerInvariant())
            .Distinct()
            .ToList();

        if (normalized.Count == 0 || normalized.Count > 3 ||
            normalized.Any(topic => !MockInterviewConstants.Topics.Contains(topic)))
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                ErrorCodes.ValidationError,
                $"Topics must be 1-3 of: {string.Join(", ", MockInterviewConstants.Topics)}.");
        }

        return normalized;
    }

    private static List<T>? Deserialize<T>(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<List<T>>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static MockInterviewAnswerDto MapAnswer(MockInterviewAnswer answer) =>
        new(
            answer.QuestionId,
            answer.ResponseNotes,
            Deserialize<ChecklistSelfScoreDto>(answer.ChecklistSelfScores),
            answer.SelfRating,
            answer.DurationSeconds);
}
