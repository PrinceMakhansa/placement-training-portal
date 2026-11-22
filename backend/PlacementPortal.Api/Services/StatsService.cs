using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Dtos;

namespace PlacementPortal.Api.Services;

public class StatsService(PlacementPortalDbContext db)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task<(IReadOnlyList<AttemptHistoryItemDto> Items, int Total)> GetAttemptHistoryAsync(
        int userId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = db.TestAttempts
            .AsNoTracking()
            .Include(a => a.Test)
            .Where(a => a.UserId == userId
                && a.Status == AttemptStatus.Submitted);

        var total = await query.CountAsync(ct);

        var attempts = await query
            .OrderByDescending(a => a.SubmittedAt ?? a.StartedAt)
            .ThenByDescending(a => a.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (attempts.Select(ToHistoryItem).ToList(), total);
    }

    public async Task<MeStatsResponse> GetStatsAsync(int userId, CancellationToken ct = default)
    {
        var attempts = await db.TestAttempts
            .AsNoTracking()
            .Include(a => a.Test)
            .Where(a => a.UserId == userId && a.Status == AttemptStatus.Submitted)
            .ToListAsync(ct);

        var answers = await db.UserAnswers
            .AsNoTracking()
            .Where(ua => ua.Attempt != null
                && ua.Attempt.UserId == userId
                && ua.Attempt.Status == AttemptStatus.Submitted
                && (ua.SelectedOptionIndex != null || ua.Code != null))
            .Select(ua => new
            {
                ua.Question!.Topic,
                ua.IsCorrect
            })
            .ToListAsync(ct);

        var perTopic = answers
            .GroupBy(a => a.Topic ?? "unknown")
            .Select(g =>
            {
                var attempted = g.Count();
                var correct = g.Count(a => a.IsCorrect == true);
                return new TopicStatDto(
                    Topic: g.Key,
                    Attempted: attempted,
                    Correct: correct,
                    AccuracyPercent: attempted == 0 ? 0 : Math.Round(correct * 100d / attempted, 1));
            })
            .OrderByDescending(t => t.Attempted)
            .ThenBy(t => t.Topic)
            .ToList();

        var percentages = attempts
            .Where(a => a.MaxScore is > 0 && a.Score != null)
            .Select(a => (double)a.Score!.Value * 100d / a.MaxScore!.Value)
            .ToList();

        var recent = attempts
            .OrderByDescending(a => a.SubmittedAt ?? a.StartedAt)
            .ThenByDescending(a => a.Id)
            .Take(10)
            .Select(ToHistoryItem)
            .ToList();

        return new MeStatsResponse(
            AttemptsTotal: attempts.Count,
            QuestionsAnswered: answers.Count,
            CorrectCount: answers.Count(a => a.IsCorrect == true),
            AvgScorePercent: percentages.Count == 0 ? 0 : Math.Round(percentages.Average(), 1),
            BestScorePercent: percentages.Count == 0 ? 0 : Math.Round(percentages.Max(), 1),
            PerTopic: perTopic,
            RecentAttempts: recent
        );
    }

    private static AttemptHistoryItemDto ToHistoryItem(Domain.Entities.TestAttempt attempt)
    {
        var timeTaken = attempt.SubmittedAt.HasValue
            ? (int?)Math.Max(0, Math.Round((attempt.SubmittedAt.Value - attempt.StartedAt).TotalMinutes))
            : null;

        return new AttemptHistoryItemDto(
            Id: attempt.Id,
            TestId: attempt.TestId,
            TestTopics: ParseTopics(attempt.Test?.Topics),
            Type: attempt.Test?.Type ?? string.Empty,
            Mode: attempt.Test?.Mode ?? TestMode.Normal,
            Score: attempt.Score,
            MaxScore: attempt.MaxScore,
            Status: attempt.Status,
            Flagged: attempt.IsFlagged,
            SubmittedAt: attempt.SubmittedAt,
            TimeTakenMinutes: timeTaken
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
}
