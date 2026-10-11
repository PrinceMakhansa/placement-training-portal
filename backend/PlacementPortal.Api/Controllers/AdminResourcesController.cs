using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Controllers;

[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/v1/admin/resources")]
public class AdminResourcesController(IResourceService resourceService) : ControllerBase
{
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteResource(
        [FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var deleted = await resourceService.DeleteResourceByAdminAsync(id, cancellationToken);
        if (!deleted)
        {
            return NotFound(new ApiErrorResponse(new ApiError(ErrorCodes.NotFound, "Resource not found.")));
        }

        return NoContent();
    }
}
