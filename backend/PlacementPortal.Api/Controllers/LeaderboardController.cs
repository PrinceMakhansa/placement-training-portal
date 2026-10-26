using Microsoft.AspNetCore.Mvc;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Controllers;

[ApiController]
[Route("api/v1/leaderboard")]
public class LeaderboardController(LeaderboardService leaderboardService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetLeaderboard(
        [FromQuery] string? topic,
        [FromQuery] string? period,
        [FromQuery] string? mode,
        CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var result = await leaderboardService.GetLeaderboardAsync(
            topic,
            period,
            mode,
            user.Nickname,
            cancellationToken);

        return Ok(new ApiResponse<LeaderboardResponseDto>(result));
    }
}
