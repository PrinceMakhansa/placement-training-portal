using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public class AuthController(PlacementPortalDbContext db, JwtTokenService jwtTokenService) : ControllerBase
{
    [HttpPost("login")]
    [EnableRateLimiting("admin-login")]
    public async Task<IActionResult> Login([FromBody] AdminLoginRequest request, CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new ApiErrorResponse(new ApiError(ErrorCodes.ValidationError, "Username and password are required.")));
        }

        var admin = await db.AdminUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username == request.Username, cancellationToken);

        if (admin is null || !BCrypt.Net.BCrypt.Verify(request.Password, admin.PasswordHash))
        {
            return StatusCode(StatusCodes.Status401Unauthorized,
                new ApiErrorResponse(new ApiError(ErrorCodes.Unauthorized, "Invalid username or password.")));
        }

        var (token, expiresIn) = jwtTokenService.GenerateToken(admin);

        return Ok(new ApiResponse<AdminLoginResponse>(new AdminLoginResponse(token, expiresIn)));
    }
}
