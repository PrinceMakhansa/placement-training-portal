using System.Collections.Concurrent;

namespace PlacementPortal.Api.Hubs;

/// <summary>
/// Tracks which SignalR connections are subscribed to each leaderboard filter group.
/// The notifier walks this registry after a submit so only matching groups get a snapshot.
/// </summary>
public static class LeaderboardGroups
{
    private static readonly ConcurrentDictionary<string, HashSet<string>> Groups = new();

    public static void Join(string groupName, string connectionId)
    {
        Groups.AddOrUpdate(
            groupName,
            _ => [connectionId],
            (_, connections) =>
            {
                lock (connections)
                {
                    connections.Add(connectionId);
                }

                return connections;
            });
    }

    public static void Leave(string groupName, string connectionId)
    {
        if (!Groups.TryGetValue(groupName, out var connections))
        {
            return;
        }

        lock (connections)
        {
            connections.Remove(connectionId);
            if (connections.Count == 0)
            {
                Groups.TryRemove(groupName, out _);
            }
        }
    }

    public static IReadOnlyList<string> Snapshot() => Groups.Keys.ToList();
}
