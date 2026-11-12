using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Controllers;

[ApiController]
[Route("api/v1/attempts")]
public class AttemptsController(TestAttemptService attemptService) : ControllerBase
{
    [HttpGet("{id:int}/progress")]
    public async Task<IActionResult> GetProgress(int id, CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var result = await attemptService.GetAttemptProgressAsync(id, user.Id, cancellationToken);
        return Ok(new ApiResponse<AttemptProgressResponse>(result));
    }

    [HttpPut("{id:int}/answers/{questionId:int}")]
    public async Task<IActionResult> SaveAnswer(
        int id,
        int questionId,
        [FromBody] SaveAnswerRequest request,
        CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var result = await attemptService.SaveAnswerAsync(id, questionId, user.Id, request, cancellationToken);
        return Ok(new ApiResponse<SaveAnswerResponse>(result));
    }

    [HttpPost("{id:int}/run-sample")]
    [EnableRateLimiting("code-execution")]
    public async Task<IActionResult> RunSample(
        int id,
        [FromBody] RunSampleRequest request,
        CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var result = await attemptService.RunSampleCasesAsync(id, user.Id, request, cancellationToken);
        return Ok(new ApiResponse<IReadOnlyList<TestCaseExecutionDto>>(result));
    }

    [HttpPost("{id:int}/violations")]
    public async Task<IActionResult> RecordViolation(
        int id,
        [FromBody] RecordViolationRequest request,
        CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var result = await attemptService.RecordViolationAsync(id, user.Id, request, cancellationToken);
        return Ok(new ApiResponse<RecordViolationResponse>(result));
    }

    [HttpPost("{id:int}/submit")]
    [EnableRateLimiting("code-execution")]
    public async Task<IActionResult> Submit(
        int id,
        [FromBody] SubmitAttemptRequest? request,
        CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var result = await attemptService.SubmitAttemptAsync(id, user.Id, request ?? new SubmitAttemptRequest(), cancellationToken);
        return Ok(new ApiResponse<SubmitAttemptResponse>(result));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetResults(int id, CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var result = await attemptService.GetAttemptResultsAsync(id, user.Id, cancellationToken);
        return Ok(new ApiResponse<FullAttemptResultResponse>(result));
    }
}
