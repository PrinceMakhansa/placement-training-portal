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
        var user = Guid.TryParse(tokenValue, out var sessionToken)
            ? await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.SessionToken == sessionToken)
            : null;

        if (user is null)
        {
            Context.Abort();
            return;
        }

        Context.Items["leaderboard:nickname"] = user.Nickname;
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
        if (Context.Items["leaderboard:nickname"] is not string nickname)
        {
            return;
        }

        LeaderboardGroups.Join(groupName, Context.ConnectionId, nickname);
        Context.Items[CurrentGroupKey] = groupName;

        var snapshot = await leaderboardService.GetSnapshotAsync(topic, period, mode, nickname);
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
            LeaderboardGroups.Leave(Context.ConnectionId);
            Context.Items.Remove(CurrentGroupKey);
        }
    }
}
