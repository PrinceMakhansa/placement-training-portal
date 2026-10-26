using Microsoft.AspNetCore.Mvc;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Controllers;

[ApiController]
[Route("api/v1")]
public class QuestionReportsController(QuestionReportService reportService) : ControllerBase
{
    [HttpPost("questions/{questionId:int}/reports")]
    public async Task<IActionResult> Create(
        int questionId,
        [FromBody] CreateQuestionReportRequest request,
        CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var result = await reportService.CreateAsync(questionId, user.Id, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new ApiResponse<QuestionReportCreatedDto>(result));
    }

    [HttpGet("me/reports")]
    public async Task<IActionResult> GetMine(CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var reports = await reportService.GetMineAsync(user.Id, cancellationToken);
        var pageSize = reports.Count == 0 ? 20 : reports.Count;
        return Ok(new ApiResponse<IReadOnlyList<MyQuestionReportDto>>(
            reports,
            new PagedMeta(reports.Count, 1, pageSize)));
    }
}
