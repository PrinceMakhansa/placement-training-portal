using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Controllers;

[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/v1/admin/questions")]
public class AdminQuestionsController(QuestionService questionService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetQuestions(
        [FromQuery] AdminQuestionQueryParameters query,
        CancellationToken cancellationToken)
    {
        var (items, total) = await questionService.GetAdminQuestionsAsync(query, cancellationToken);
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize switch
        {
            < 1 => 20,
            > 100 => 100,
            _ => query.PageSize
        };

        var response = new ApiResponse<IReadOnlyList<AdminQuestionDto>>(
            items,
            new PagedMeta(total, page, pageSize));

        return Ok(response);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetQuestionById(
        [FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var question = await questionService.GetAdminQuestionByIdAsync(id, cancellationToken);
        if (question is null)
        {
            return NotFound(new ApiErrorResponse(new ApiError(ErrorCodes.NotFound, "Question not found.")));
        }

        return Ok(new ApiResponse<AdminQuestionDto>(question));
    }

    [HttpPost]
    public async Task<IActionResult> CreateQuestion(
        [FromBody] CreateQuestionRequest request,
        CancellationToken cancellationToken)
    {
        var created = await questionService.CreateQuestionAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new ApiResponse<AdminQuestionDto>(created));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateQuestion(
        [FromRoute] int id,
        [FromBody] UpdateQuestionRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await questionService.UpdateQuestionAsync(id, request, cancellationToken);
        return Ok(new ApiResponse<AdminQuestionDto>(updated));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteQuestion(
        [FromRoute] int id,
        CancellationToken cancellationToken)
    {
        await questionService.DeleteQuestionAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("bulk")]
    public async Task<IActionResult> BulkImport(
        [FromBody] BulkImportQuestionsRequest request,
        CancellationToken cancellationToken)
    {
        var result = await questionService.BulkImportQuestionsAsync(request, cancellationToken);
        return Ok(new ApiResponse<BulkImportResultDto>(result));
    }
}
