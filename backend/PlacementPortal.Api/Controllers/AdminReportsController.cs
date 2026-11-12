using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Controllers;

[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/v1/admin/reports")]
public class AdminReportsController(QuestionReportService reportService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetReports(
        [FromQuery] string? status,
        [FromQuery] string? reason,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var safePage = page < 1 ? 1 : page;
        var safePageSize = pageSize switch
        {
            < 1 => 20,
            > 100 => 100,
            _ => pageSize
        };

        var (items, total) = await reportService.GetAdminReportsAsync(
            status,
            reason,
            safePage,
            safePageSize,
            cancellationToken);

        return Ok(new ApiResponse<IReadOnlyList<AdminQuestionReportDto>>(
            items,
            new PagedMeta(total, safePage, safePageSize)));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateStatus(
        int id,
        [FromBody] UpdateQuestionReportRequest request,
        CancellationToken cancellationToken)
    {
        await reportService.UpdateStatusAsync(id, request, cancellationToken);
        return NoContent();
    }
}
