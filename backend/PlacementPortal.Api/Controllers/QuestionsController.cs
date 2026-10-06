using Microsoft.AspNetCore.Mvc;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Controllers;

[ApiController]
[Route("api/v1/questions")]
public class QuestionsController(QuestionService questionService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetQuestions(
        [FromQuery] QuestionQueryParameters query,
        CancellationToken cancellationToken)
    {
        var (items, total) = await questionService.GetPublicQuestionsAsync(query, cancellationToken);
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize switch
        {
            < 1 => 20,
            > 100 => 100,
            _ => query.PageSize
        };

        var response = new ApiResponse<IReadOnlyList<PublicQuestionDto>>(
            items,
            new PagedMeta(total, page, pageSize));

        return Ok(response);
    }
}
