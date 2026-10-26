using Microsoft.AspNetCore.Mvc;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Dtos.Auth;
using PlacementPortal.Api.Dtos.Session;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Controllers;

[ApiController]
[Route("api/v1/auth/user")]
public class UserAuthController(UserAuthService userAuthService) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] UserRegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await userAuthService.RegisterAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new ApiResponse<SessionUserResponse>(result));
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] UserLoginRequest request, CancellationToken cancellationToken)
    {
        var result = await userAuthService.LoginAsync(request, cancellationToken);
        return Ok(new ApiResponse<SessionUserResponse>(result));
    }

    [HttpPost("upgrade")]
    public async Task<IActionResult> Upgrade([FromBody] UserUpgradeRequest request, CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var result = await userAuthService.UpgradeAsync(user, request, cancellationToken);
        return Ok(new ApiResponse<SessionUserResponse>(result));
    }
}
