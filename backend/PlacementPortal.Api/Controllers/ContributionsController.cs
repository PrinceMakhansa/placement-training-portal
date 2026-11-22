using Microsoft.AspNetCore.Mvc;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Controllers;

[ApiController]
[Route("api/v1")]
public class ContributionsController(ContributionService contributionService) : ControllerBase
{
    [HttpPost("contributions")]
    public async Task<IActionResult> Submit(
        [FromBody] CreateQuestionRequest request,
        CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var result = await contributionService.SubmitAsync(user.Id, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new ApiResponse<ContributionCreatedDto>(result));
    }

    [HttpGet("me/contributions")]
    public async Task<IActionResult> GetMine(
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

        var (items, total) = await contributionService.GetMineAsync(user.Id, safePage, safePageSize, cancellationToken);
        return Ok(new ApiResponse<IReadOnlyList<MyContributionDto>>(
            items,
            new PagedMeta(total, safePage, safePageSize)));
    }
}
