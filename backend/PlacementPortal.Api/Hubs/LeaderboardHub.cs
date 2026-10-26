using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Hubs;

public class LeaderboardHub(PlacementPortalDbContext db, LeaderboardService leaderboardService) : Hub
{
    private const string CurrentGroupKey = "leaderboard:group";

    public override async Task OnConnectedAsync()
    {
        var tokenValue = Context.GetHttpContext()?.Request.Query["sessionToken"].ToString();

        if (!Guid.TryParse(tokenValue, out var sessionToken) ||
            !await db.Users.AsNoTracking().AnyAsync(user => user.SessionToken == sessionToken))
        {
            Context.Abort();
            return;
        }

        await base.OnConnectedAsync();
    }

    public async Task JoinLeaderboard(JoinLeaderboardRequest? request)
    {
        await LeaveCurrentGroupAsync();

        var topic = LeaderboardFilters.NormalizeTopic(request?.Topic);
        var period = LeaderboardFilters.NormalizePeriod(request?.Period);
        var mode = LeaderboardFilters.NormalizeMode(request?.Mode);
        var groupName = LeaderboardFilters.GroupName(topic, period, mode);

        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
        LeaderboardGroups.Join(groupName, Context.ConnectionId);
        Context.Items[CurrentGroupKey] = groupName;

        var snapshot = await leaderboardService.GetSnapshotAsync(topic, period, mode);
        await Clients.Caller.SendAsync("ReceiveLeaderboardUpdate", snapshot);
    }

    public async Task LeaveLeaderboard()
    {
        await LeaveCurrentGroupAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await LeaveCurrentGroupAsync();
        await base.OnDisconnectedAsync(exception);
    }

    private async Task LeaveCurrentGroupAsync()
    {
        if (Context.Items.TryGetValue(CurrentGroupKey, out var value) && value is string groupName)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
            LeaderboardGroups.Leave(groupName, Context.ConnectionId);
            Context.Items.Remove(CurrentGroupKey);
        }
    }
}
