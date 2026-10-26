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

        var rows = await QueryEntriesAsync(normalizedTopic, normalizedPeriod, normalizedMode, ct);
        var ranked = Rank(rows);

        var entries = ranked
            .Take(MaxEntries)
            .Select(row => row.Entry)
            .ToList();

        YourRankDto? yourRank = null;
        if (!string.IsNullOrWhiteSpace(currentNickname))
        {
            var matchIndex = ranked.FindIndex(row =>
                string.Equals(row.Entry.Nickname, currentNickname, StringComparison.OrdinalIgnoreCase));

            if (matchIndex >= 0)
            {
                var match = ranked[matchIndex];
                yourRank = new YourRankDto(match.Rank, match.Entry.Score);
            }
        }

        return new LeaderboardResponseDto(
            normalizedTopic,
            normalizedPeriod,
            normalizedMode,
            entries,
            yourRank);
    }

    public async Task<LeaderboardUpdateDto> GetSnapshotAsync(
        string topic,
        string period,
        string mode,
        CancellationToken ct = default)
    {
        var rows = await QueryEntriesAsync(topic, period, mode, ct);
        var entries = Rank(rows)
            .Take(MaxEntries)
            .Select(row => row.Entry)
            .ToList();

        return new LeaderboardUpdateDto(topic, period, mode, entries);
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

        var grouped = await query
            .GroupBy(a => new { a.UserId, a.User!.Nickname })
            .Select(g => new
            {
                g.Key.UserId,
                g.Key.Nickname,
                Score = g.Sum(a => a.Score ?? 0m),
                AttemptCount = g.Count(),
                LastAttemptAt = g.Max(a => a.SubmittedAt ?? a.StartedAt)
            })
            .ToListAsync(ct);

        return grouped
            .Select(g => (
                g.UserId,
                new LeaderboardEntryDto(g.Nickname, g.Score, g.AttemptCount, g.LastAttemptAt)))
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
            .ThenBy(row => row.Entry.LastAttemptAt)
            .ThenBy(row => row.Entry.Nickname, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return ordered
            .Select((row, index) => (Rank: index + 1, row.Entry))
            .ToList();
    }
}
