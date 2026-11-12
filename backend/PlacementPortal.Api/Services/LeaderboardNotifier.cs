using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Hubs;

namespace PlacementPortal.Api.Services;

public interface ILeaderboardNotifier
{
    Task NotifyAttemptSubmittedAsync(
        TestAttempt attempt,
        Test? test,
        User? user,
        CancellationToken ct = default);
}

public class LeaderboardNotifier(
    LeaderboardService leaderboardService,
    IHubContext<LeaderboardHub> hubContext,
    ILogger<LeaderboardNotifier> logger) : ILeaderboardNotifier
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task NotifyAttemptSubmittedAsync(
        TestAttempt attempt,
        Test? test,
        User? user,
        CancellationToken ct = default)
    {
        // Flagged attempts are deliberately absent from the broadcast board.
        if (attempt.IsFlagged || attempt.Score is null)
        {
            return;
        }

        var topics = ParseTopics(test?.Topics);
        var mode = test?.Mode ?? TestMode.Normal;
        var nickname = user?.Nickname ?? "student";

        await hubContext.Clients.All.SendAsync(
            "ReceiveActivityItem",
            new ActivityItemDto(
                Nickname: nickname,
                Score: attempt.Score.Value,
                Topics: topics,
                Mode: mode,
                At: attempt.SubmittedAt ?? DateTime.UtcNow),
            ct);

        var subscribersByGroup = LeaderboardGroups.Subscribers()
            .GroupBy(subscriber => subscriber.GroupName);

        foreach (var group in subscribersByGroup)
        {
            var (topic, period, groupMode) = LeaderboardFilters.ParseGroupName(group.Key);

            if (!LeaderboardFilters.MatchesAttempt(topic, groupMode, topics, mode))
            {
                continue;
            }

            try
            {
                var snapshot = await leaderboardService.BuildSnapshotAsync(topic, period, groupMode, ct);
                foreach (var subscriber in group)
                {
                    var personalized = leaderboardService.CreateLeaderboardUpdate(snapshot, subscriber.Nickname);
                    await hubContext.Clients.Client(subscriber.ConnectionId)
                        .SendAsync("ReceiveLeaderboardUpdate", personalized, ct);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to push leaderboard snapshot to group {Group}", group.Key);
            }
        }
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
