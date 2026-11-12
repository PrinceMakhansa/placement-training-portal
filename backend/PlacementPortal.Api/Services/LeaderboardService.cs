using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Dtos;

namespace PlacementPortal.Api.Services;

public static class LeaderboardFilters
{
    public const string All = "all";
    public const string AllTopics = "all";

    public static readonly string[] Periods = [All, "week", "today"];
    public static readonly string[] Modes = [All, TestMode.Normal, TestMode.Strict];

    public static string NormalizeTopic(string? topic)
    {
        if (string.IsNullOrWhiteSpace(topic) || string.Equals(topic, All, StringComparison.OrdinalIgnoreCase))
        {
            return AllTopics;
        }

        var candidate = topic.Trim().ToLowerInvariant();
        return TopicConstants.All.Contains(candidate) ? candidate : AllTopics;
    }

    public static string NormalizePeriod(string? period)
    {
        if (string.IsNullOrWhiteSpace(period))
        {
            return All;
        }

        var candidate = period.Trim().ToLowerInvariant();
        return Periods.Contains(candidate) ? candidate : All;
    }

    public static string NormalizeMode(string? mode)
    {
        if (string.IsNullOrWhiteSpace(mode))
        {
            return All;
        }

        var candidate = mode.Trim().ToLowerInvariant();
        return Modes.Contains(candidate) ? candidate : All;
    }

    public static string GroupName(string topic, string period, string mode)
        => $"{topic}|{period}|{mode}";

    public static (string Topic, string Period, string Mode) ParseGroupName(string groupName)
    {
        var parts = groupName.Split('|');
        if (parts.Length != 3)
        {
            return (AllTopics, All, All);
        }

        return (
            NormalizeTopic(parts[0]),
            NormalizePeriod(parts[1]),
            NormalizeMode(parts[2]));
    }

    /// <summary>
    /// A just-submitted attempt always falls inside every period window, so only
    /// topic and mode decide whether a live group should receive an update.
    /// </summary>
    public static bool MatchesAttempt(string topic, string mode, IReadOnlyCollection<string> attemptTopics, string attemptMode)
        => (topic == AllTopics || attemptTopics.Contains(topic, StringComparer.OrdinalIgnoreCase))
            && (mode == All || string.Equals(mode, attemptMode, StringComparison.OrdinalIgnoreCase));
}

public sealed record LeaderboardSnapshot(
    string Topic,
    string Period,
    string Mode,
    IReadOnlyList<(int Rank, LeaderboardEntryDto Entry)> Ranked
);

public class LeaderboardService(PlacementPortalDbContext db)
{
    private const int MaxEntries = 100;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<LeaderboardResponseDto> GetLeaderboardAsync(
        string? topic,
        string? period,
        string? mode,
        string? currentNickname,
        CancellationToken ct = default)
    {
        var normalizedTopic = LeaderboardFilters.NormalizeTopic(topic);
        var normalizedPeriod = LeaderboardFilters.NormalizePeriod(period);
        var normalizedMode = LeaderboardFilters.NormalizeMode(mode);

        var snapshot = await BuildSnapshotAsync(normalizedTopic, normalizedPeriod, normalizedMode, ct);
        return CreateLeaderboardResponse(snapshot, currentNickname);
    }

    private LeaderboardResponseDto CreateLeaderboardResponse(LeaderboardSnapshot snapshot, string? currentNickname)
    {
        var entries = snapshot.Ranked
            .Take(MaxEntries)
            .Select(row => row.Entry)
            .ToList();

        var yourRank = FindYourRank(snapshot.Ranked, currentNickname);

        return new LeaderboardResponseDto(
            snapshot.Topic,
            snapshot.Period,
            snapshot.Mode,
            entries,
            yourRank);
    }

    public async Task<LeaderboardSnapshot> BuildSnapshotAsync(
        string topic,
        string period,
        string mode,
        CancellationToken ct = default)
    {
        var rows = await QueryEntriesAsync(topic, period, mode, ct);
        var ranked = Rank(rows);
        return new LeaderboardSnapshot(topic, period, mode, ranked);
    }

    public async Task<LeaderboardUpdateDto> GetSnapshotAsync(
        string topic,
        string period,
        string mode,
        string? currentNickname = null,
        CancellationToken ct = default)
    {
        var snapshot = await BuildSnapshotAsync(topic, period, mode, ct);
        return CreateLeaderboardUpdate(snapshot, currentNickname);
    }

    public LeaderboardUpdateDto CreateLeaderboardUpdate(LeaderboardSnapshot snapshot, string? currentNickname)
    {
        var entries = snapshot.Ranked
            .Take(MaxEntries)
            .Select(row => row.Entry)
            .ToList();

        return new LeaderboardUpdateDto(
            snapshot.Topic,
            snapshot.Period,
            snapshot.Mode,
            entries,
            FindYourRank(snapshot.Ranked, currentNickname));
    }

    private static YourRankDto? FindYourRank(
        IReadOnlyList<(int Rank, LeaderboardEntryDto Entry)> ranked,
        string? currentNickname)
    {
        if (string.IsNullOrWhiteSpace(currentNickname))
        {
            return null;
        }

        var match = ranked.FirstOrDefault(row =>
            string.Equals(row.Entry.Nickname, currentNickname, StringComparison.OrdinalIgnoreCase));

        return match.Entry is null
            ? null
            : new YourRankDto(match.Rank, match.Entry.Score, match.Entry.AverageAccuracyPercent);
    }

    private async Task<List<(int UserId, LeaderboardEntryDto Entry)>> QueryEntriesAsync(
        string topic,
        string period,
        string mode,
        CancellationToken ct)
    {
        var query = db.TestAttempts
            .AsNoTracking()
            .Include(a => a.Test)
            .Include(a => a.User)
            .Where(a => a.Status == AttemptStatus.Submitted && !a.IsFlagged && a.Score != null);

        if (mode != LeaderboardFilters.All)
        {
            query = query.Where(a => a.Test != null && a.Test.Mode == mode);
        }

        if (period == "week")
        {
            var since = DateTime.UtcNow.AddDays(-7);
            query = query.Where(a => a.SubmittedAt != null && a.SubmittedAt >= since);
        }
        else if (period == "today")
        {
            var since = DateTime.UtcNow.Date;
            query = query.Where(a => a.SubmittedAt != null && a.SubmittedAt >= since);
        }

        if (topic != LeaderboardFilters.AllTopics)
        {
            query = ApplyTopicFilter(query, db, topic);
        }

        var attempts = await query
            .Select(a => new
            {
                a.UserId,
                Nickname = a.User!.Nickname,
                Score = a.Score ?? 0m,
                a.MaxScore,
                a.SubmittedAt,
                a.StartedAt
            })
            .ToListAsync(ct);

        return attempts
            .GroupBy(a => new { a.UserId, a.Nickname })
            .Select(g =>
            {
                var accuracies = g
                    .Where(a => a.MaxScore is > 0)
                    .Select(a => (double)a.Score * 100d / a.MaxScore!.Value)
                    .ToList();

                var averageAccuracy = accuracies.Count > 0 ? (decimal)accuracies.Average() : 0m;
                return (
                    g.Key.UserId,
                    new LeaderboardEntryDto(
                        g.Key.Nickname,
                        g.Sum(a => a.Score),
                        g.Count(),
                        g.Max(a => a.SubmittedAt ?? a.StartedAt),
                        Math.Round(averageAccuracy, 2)));
            })
            .ToList();
    }

    /// <summary>
    /// `test.topics` is a jsonb column in PostgreSQL, where LIKE is invalid. Use jsonb
    /// containment in production and a string match only on the InMemory provider.
    /// </summary>
    public static IQueryable<Domain.Entities.TestAttempt> ApplyTopicFilter(
        IQueryable<Domain.Entities.TestAttempt> query,
        PlacementPortalDbContext db,
        string topic)
    {
        var needle = $"\"{topic}\"";

        if (db.Database.IsNpgsql())
        {
            return query.Where(attempt =>
                attempt.Test != null && EF.Functions.JsonContains(attempt.Test.Topics, needle));
        }

        return query.Where(attempt => attempt.Test != null && attempt.Test.Topics.Contains(needle));
    }

    private static List<(int Rank, LeaderboardEntryDto Entry)> Rank(
        IEnumerable<(int UserId, LeaderboardEntryDto Entry)> rows)
    {
        var ordered = rows
            .OrderByDescending(row => row.Entry.Score)
            .ThenByDescending(row => row.Entry.AverageAccuracyPercent)
            .ThenBy(row => row.Entry.LastAttemptAt)
            .ThenBy(row => row.Entry.Nickname, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return ordered
            .Select((row, index) => (Rank: index + 1, row.Entry))
            .ToList();
    }
}
