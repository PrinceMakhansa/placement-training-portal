using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Controllers;

[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/v1/admin/contributions")]
public class AdminContributionsController(ContributionService contributionService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetQueue(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var safePage = page < 1 ? 1 : page;
        var safePageSize = pageSize switch
        {
            < 1 => 20,
            > 100 => 100,
            _ => pageSize
        };

        var (items, total) = await contributionService.GetAdminQueueAsync(
            status, safePage, safePageSize, cancellationToken);

        return Ok(new ApiResponse<IReadOnlyList<AdminContributionDto>>(
            items,
            new PagedMeta(total, safePage, safePageSize)));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Review(
        int id,
        [FromBody] ReviewContributionRequest request,
        CancellationToken cancellationToken)
    {
        await contributionService.ReviewAsync(id, request, cancellationToken);
        return NoContent();
    }
}
