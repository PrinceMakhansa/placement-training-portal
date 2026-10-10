using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Controllers;

[ApiController]
[Route("api/v1/resources")]
public class ResourcesController(IResourceService resourceService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetResources(
        [FromQuery] ResourceFilter filter,
        CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var result = await resourceService.GetResourcesAsync(user.Id, filter, cancellationToken);
        var response = new ApiResponse<IReadOnlyList<ResourceSummaryDto>>(
            result.Items,
            new PagedMeta(result.Total, result.Page, result.PageSize));

        return Ok(response);
    }

    [HttpPost]
    public async Task<IActionResult> CreateResource(
        [FromBody] CreateResourceRequest request,
        CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var created = await resourceService.CreateResourceAsync(user.Id, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new ApiResponse<ResourceSummaryDto>(created));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetResourceById(
        [FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var resource = await resourceService.GetResourceByIdAsync(id, user.Id, cancellationToken);
        if (resource is null)
        {
            return NotFound(new ApiErrorResponse(new ApiError(ErrorCodes.NotFound, "Resource not found.")));
        }

        return Ok(new ApiResponse<ResourceDetailDto>(resource));
    }

    [HttpPut("{id:int}/vote")]
    public async Task<IActionResult> Vote(
        [FromRoute] int id,
        [FromBody] VoteRequest request,
        CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var result = await resourceService.VoteAsync(id, user.Id, request.Value, cancellationToken);
        if (result is null)
        {
            return NotFound(new ApiErrorResponse(new ApiError(ErrorCodes.NotFound, "Resource not found.")));
        }

        return Ok(new ApiResponse<VoteResultDto>(result));
    }

    [HttpDelete("{id:int}/vote")]
    public async Task<IActionResult> DeleteVote(
        [FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var result = await resourceService.DeleteVoteAsync(id, user.Id, cancellationToken);
        if (result is null)
        {
            return NotFound(new ApiErrorResponse(new ApiError(ErrorCodes.NotFound, "Resource not found.")));
        }

        return Ok(new ApiResponse<VoteResultDto>(result));
    }

    [HttpPost("{id:int}/bookmark")]
    public async Task<IActionResult> AddBookmark(
        [FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var success = await resourceService.SetBookmarkAsync(id, user.Id, true, cancellationToken);
        if (!success)
        {
            return NotFound(new ApiErrorResponse(new ApiError(ErrorCodes.NotFound, "Resource not found.")));
        }

        return NoContent();
    }

    [HttpDelete("{id:int}/bookmark")]
    public async Task<IActionResult> RemoveBookmark(
        [FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var success = await resourceService.SetBookmarkAsync(id, user.Id, false, cancellationToken);
        if (!success)
        {
            return NotFound(new ApiErrorResponse(new ApiError(ErrorCodes.NotFound, "Resource not found.")));
        }

        return NoContent();
    }

    [HttpPut("{id:int}/progress")]
    public async Task<IActionResult> UpdateProgress(
        [FromRoute] int id,
        [FromBody] UpdateReadingProgressRequest request,
        CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var success = await resourceService.UpdateProgressAsync(id, user.Id, request.PercentRead, cancellationToken);
        if (!success)
        {
            return NotFound(new ApiErrorResponse(new ApiError(ErrorCodes.NotFound, "Resource not found.")));
        }

        return NoContent();
    }

    [HttpGet("/api/v1/me/bookmarks")]
    public async Task<IActionResult> GetMyBookmarks(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var user = HttpContext.GetCurrentUser();
        var result = await resourceService.GetMyBookmarksAsync(user.Id, page, pageSize, cancellationToken);
        var response = new ApiResponse<IReadOnlyList<ResourceSummaryDto>>(
            result.Items,
            new PagedMeta(result.Total, result.Page, result.PageSize));

        return Ok(response);
    }
}
