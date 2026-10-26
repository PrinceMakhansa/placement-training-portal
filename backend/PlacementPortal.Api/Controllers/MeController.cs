using Microsoft.AspNetCore.Mvc;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Controllers;

[ApiController]
[Route("api/v1/me")]
public class MeController(StatsService statsService) : ControllerBase
{
    [HttpGet("attempts")]
    public async Task<IActionResult> GetAttempts(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var user = HttpContext.GetCurrentUser();
        var safePage = page < 1 ? 1 : page;
        var safePageSize = pageSize switch
        {
            < 1 => 20,
            > 100 => 100,
            _ => pageSize
        };

        var (items, total) = await statsService.GetAttemptHistoryAsync(user.Id, safePage, safePageSize, cancellationToken);
        return Ok(new ApiResponse<IReadOnlyList<AttemptHistoryItemDto>>(
            items,
            new PagedMeta(total, safePage, safePageSize)));
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetStats(CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var stats = await statsService.GetStatsAsync(user.Id, cancellationToken);
        return Ok(new ApiResponse<MeStatsResponse>(stats));
    }
}
