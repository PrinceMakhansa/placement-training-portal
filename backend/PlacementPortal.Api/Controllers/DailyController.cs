using Microsoft.AspNetCore.Mvc;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Controllers;

[ApiController]
[Route("api/v1/daily")]
public class DailyController(DailyChallengeService dailyChallengeService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetToday(CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var result = await dailyChallengeService.GetTodayAsync(user.Id, cancellationToken);
        return Ok(new ApiResponse<DailyChallengeResponse>(result));
    }

    [HttpPost("answer")]
    public async Task<IActionResult> Answer(
        [FromBody] DailyAnswerRequest request,
        CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var result = await dailyChallengeService.AnswerAsync(user.Id, request, cancellationToken);
        return Ok(new ApiResponse<DailyAnswerResponse>(result));
    }
}
