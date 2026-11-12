using System.Collections.Concurrent;

namespace PlacementPortal.Api.Hubs;

public sealed record LeaderboardSubscriber(string GroupName, string ConnectionId, string Nickname);

/// <summary>
/// Tracks which SignalR connections are subscribed to each leaderboard filter group.
/// The notifier walks this registry after a submit so only matching groups get an update.
/// </summary>
public static class LeaderboardGroups
{
    private static readonly ConcurrentDictionary<string, Dictionary<string, LeaderboardSubscriber>> Groups = new();

    public static void Join(string groupName, string connectionId, string nickname)
    {
        Leave(connectionId);

        var subscriber = new LeaderboardSubscriber(groupName, connectionId, nickname);
        Groups.AddOrUpdate(
            groupName,
            _ => new Dictionary<string, LeaderboardSubscriber> { [connectionId] = subscriber },
            (_, subscribers) =>
            {
                lock (subscribers)
                {
                    subscribers[connectionId] = subscriber;
                }

                return subscribers;
            });
    }

    public static void Leave(string connectionId)
    {
        foreach (var (groupName, subscribers) in Groups.ToArray())
        {
            lock (subscribers)
            {
                if (!subscribers.Remove(connectionId))
                {
                    continue;
                }

                if (subscribers.Count == 0)
                {
                    Groups.TryRemove(groupName, out _);
                }
            }
        }
    }

    public static IReadOnlyList<LeaderboardSubscriber> Subscribers()
        => Groups.Values
            .SelectMany(subscribers =>
            {
                lock (subscribers)
                {
                    return subscribers.Values.ToArray();
                }
            })
            .ToList();
}
