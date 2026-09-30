using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Dtos;

namespace PlacementPortal.Api.Controllers;

[ApiController]
[Route("api/v1/health")]
public class HealthController(PlacementPortalDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var databaseReachable = await db.Database.CanConnectAsync(cancellationToken);
        var response = new ApiResponse<HealthResponse>(
            new HealthResponse("ok", databaseReachable ? "ok" : "unreachable"));

        return databaseReachable
            ? Ok(response)
            : StatusCode(StatusCodes.Status503ServiceUnavailable, response);
    }
}
