using Microsoft.AspNetCore.Mvc;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Controllers;

[ApiController]
[Route("api/v1/tests")]
public class TestsController(TestService testService) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> CreateTest(
        CreateTestRequest request,
        CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var test = await testService.CreateTestAsync(user.Id, request, cancellationToken);

        return StatusCode(
            StatusCodes.Status201Created,
            new ApiResponse<TestSummaryDto>(test));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetTest(int id, CancellationToken cancellationToken)
    {
        var user = HttpContext.GetCurrentUser();
        var test = await testService.GetTestAsync(id, user.Id, cancellationToken);

        return Ok(new ApiResponse<TestSummaryDto>(test));
    }
}
