using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Dtos.Session;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Controllers;

[ApiController]
[Route("api/v1/session")]
public class SessionController(SessionService sessionService) : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting("session-create")]
    public async Task<IActionResult> Create([FromBody] CreateSessionRequest request, CancellationToken cancellationToken)
    {
        var user = await sessionService.CreateAsync(request.Nickname ?? string.Empty, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new ApiResponse<SessionUserResponse>(user));
    }

    [HttpPost("guest")]
    [EnableRateLimiting("session-create")]
    public async Task<IActionResult> CreateGuest([FromBody] CreateSessionRequest? request, CancellationToken cancellationToken)
    {
        var user = await sessionService.CreateGuestAsync(request?.Nickname, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new ApiResponse<SessionUserResponse>(user));
    }

    [HttpGet("me")]
    public IActionResult Me()
    {
        var user = HttpContext.GetCurrentUser();
        var streak = StreakCalculator.Effective(
            user.CurrentStreak,
            user.LastStreakDate,
            DateOnly.FromDateTime(DateTime.UtcNow));
        var response = new ApiResponse<SessionMeResponse>(
            new SessionMeResponse(user.Id, user.Nickname, streak, user.LastStreakDate, user.CreatedAt, user.IsGuest));

        return Ok(response);
    }
}
