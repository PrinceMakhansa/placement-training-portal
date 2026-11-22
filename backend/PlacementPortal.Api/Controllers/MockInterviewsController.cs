using Microsoft.AspNetCore.Mvc;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Controllers;

[ApiController]
[Route("api/v1")]
public class MockInterviewsController(MockInterviewService mockInterviewService) : ControllerBase
{
    [HttpPost("mock-interviews")]
    public async Task<IActionResult> Create(
        [FromBody] CreateMockInterviewRequest request,
        CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var result = await mockInterviewService.CreateAsync(user.Id, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, new ApiResponse<MockInterviewCreatedDto>(result));
    }

    [HttpGet("mock-interviews/{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var result = await mockInterviewService.GetAsync(id, user.Id, cancellationToken);
        return Ok(new ApiResponse<MockInterviewDetailDto>(result));
    }

    [HttpPut("mock-interviews/{id:int}/answers/{questionId:int}")]
    public async Task<IActionResult> SaveAnswer(
        int id,
        int questionId,
        [FromBody] SaveMockInterviewAnswerRequest request,
        CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var result = await mockInterviewService.SaveAnswerAsync(id, questionId, user.Id, request, cancellationToken);
        return Ok(new ApiResponse<MockInterviewAnswerDto>(result));
    }

    [HttpPost("mock-interviews/{id:int}/complete")]
    public async Task<IActionResult> Complete(int id, CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var result = await mockInterviewService.CompleteAsync(id, user.Id, cancellationToken);
        return Ok(new ApiResponse<CompleteMockInterviewDto>(result));
    }

    [HttpGet("me/mock-interviews")]
    public async Task<IActionResult> GetHistory(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var user = HttpContext.GetCurrentUser();
        var safePage = page < 1 ? 1 : page;
        var safePageSize = pageSize switch
        {
            < 1 => 20,
            > 100 => 100,
            _ => pageSize
        };

        var (items, total) = await mockInterviewService.GetHistoryAsync(user.Id, safePage, safePageSize, cancellationToken);
        return Ok(new ApiResponse<IReadOnlyList<MockInterviewHistoryDto>>(
            items,
            new PagedMeta(total, safePage, safePageSize)));
    }
}
