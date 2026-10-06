using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Dtos;

namespace PlacementPortal.Api.Tests;

public class AdminQuestionsTestWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = "AdminQuestionsTestDb_" + Guid.NewGuid();

    static AdminQuestionsTestWebApplicationFactory()
    {
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", "Host=localhost;Database=test;Username=postgres;Password=postgres");
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = "Host=localhost;Database=test;Username=postgres;Password=postgres",
                ["Admin:Username"] = "adminuser",
                ["Admin:Password"] = "AdminPass123!"
            });
        });

        builder.ConfigureServices(services =>
        {
            var descriptors = services.Where(d =>
                d.ServiceType == typeof(DbContextOptions<PlacementPortalDbContext>) ||
                d.ServiceType == typeof(DbContextOptions) ||
                d.ServiceType == typeof(PlacementPortalDbContext)).ToList();

            foreach (var descriptor in descriptors)
            {
                services.Remove(descriptor);
            }

            var inMemoryProvider = new ServiceCollection()
                .AddEntityFrameworkInMemoryDatabase()
                .BuildServiceProvider();

            services.AddDbContext<PlacementPortalDbContext>(options =>
            {
                options.UseInMemoryDatabase(_dbName);
                options.UseInternalServiceProvider(inMemoryProvider);
            });
        });
    }

    public async Task SeedAdminAsync(string username, string password)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlacementPortalDbContext>();

        var passwordHash = BCrypt.Net.BCrypt.HashPassword(password);
        db.AdminUsers.Add(new AdminUser
        {
            Username = username,
            PasswordHash = passwordHash,
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
    }
}

public class AdminQuestionsApiTests : IAsyncLifetime
{
    private readonly AdminQuestionsTestWebApplicationFactory _factory = new();
    private HttpClient _client = null!;
    private string _adminToken = null!;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task InitializeAsync()
    {
        _client = _factory.CreateClient();
        await _factory.SeedAdminAsync("adminuser", "AdminPass123!");

        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            username = "adminuser",
            password = "AdminPass123!"
        });
        loginResponse.EnsureSuccessStatusCode();

        var loginResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AdminLoginResponse>>(JsonOptions);
        _adminToken = loginResult!.Data.Token;
    }

    public Task DisposeAsync()
    {
        _factory.Dispose();
        _client.Dispose();
        return Task.CompletedTask;
    }

    private HttpRequestMessage CreateAuthenticatedRequest(HttpMethod method, string uri, object? body = null)
    {
        var request = new HttpRequestMessage(method, uri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _adminToken);
        if (body != null)
        {
            request.Content = JsonContent.Create(body);
        }
        return request;
    }

    // =========================================================================
    // 1. Auth enforcement (401 when unauthenticated)
    // =========================================================================

    [Fact]
    public async Task GetQuestions_WithoutAuth_Returns401()
    {
        var response = await _client.GetAsync("/api/v1/admin/questions");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetQuestionById_WithoutAuth_Returns401()
    {
        var response = await _client.GetAsync("/api/v1/admin/questions/1");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateQuestion_WithoutAuth_Returns401()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/admin/questions", new { });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UpdateQuestion_WithoutAuth_Returns401()
    {
        var response = await _client.PutAsJsonAsync("/api/v1/admin/questions/1", new { });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DeleteQuestion_WithoutAuth_Returns401()
    {
        var response = await _client.DeleteAsync("/api/v1/admin/questions/1");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task BulkImport_WithoutAuth_Returns401()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/admin/questions/bulk", new { questions = new object[] { } });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // =========================================================================
    // 2. Successful creation of MCQ, Coding, and Interview Prompt
    // =========================================================================

    [Fact]
    public async Task CreateQuestion_Mcq_Returns201WithFullEntity()
    {
        var req = new CreateQuestionRequest(
            Title: "MCQ Test Question",
            Type: "mcq",
            Topic: "quantitative",
            Difficulty: "easy",
            Statement: "What is 2 + 2?",
            Options: ["1", "2", "3", "4"],
            CorrectOptionIndex: 3,
            Explanation: "Basic math: 2+2=4."
        );

        using var request = CreateAuthenticatedRequest(HttpMethod.Post, "/api/v1/admin/questions", req);
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<AdminQuestionDto>>(JsonOptions);
        Assert.NotNull(result?.Data);
        Assert.True(result.Data.Id > 0);
        Assert.Equal("MCQ Test Question", result.Data.Title);
        Assert.Equal(QuestionType.Mcq, result.Data.Type);
        Assert.Equal("quantitative", result.Data.Topic);
        Assert.Equal(Difficulty.Easy, result.Data.Difficulty);
        Assert.Equal(4, result.Data.Options?.Count);
        Assert.Equal(3, result.Data.CorrectOptionIndex);
        Assert.Equal("Basic math: 2+2=4.", result.Data.Explanation);
        Assert.Equal(QuestionStatus.Approved, result.Data.Status);
        Assert.Equal(QuestionSource.Admin, result.Data.Source);
    }

    [Fact]
    public async Task CreateQuestion_Coding_Returns201WithFullEntity()
    {
        var req = new CreateQuestionRequest(
            Title: "Coding Test Question",
            Type: "coding",
            Topic: "dsa",
            Difficulty: "medium",
            Statement: "Reverse an array.",
            Language: "python",
            StarterCode: "def solve(): pass",
            TestCases:
            [
                new CodingTestCaseDto("1 2 3", "3 2 1", true),
                new CodingTestCaseDto("4 5 6", "6 5 4", false)
            ],
            Explanation: "Two pointer approach."
        );

        using var request = CreateAuthenticatedRequest(HttpMethod.Post, "/api/v1/admin/questions", req);
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<AdminQuestionDto>>(JsonOptions);
        Assert.NotNull(result?.Data);
        Assert.Equal("python", result.Data.Language);
        Assert.Equal("def solve(): pass", result.Data.StarterCode);
        Assert.Equal(2, result.Data.TestCases?.Count);
        Assert.True(result.Data.TestCases?[0].IsSample);
        Assert.False(result.Data.TestCases?[1].IsSample);
    }

    [Fact]
    public async Task CreateQuestion_InterviewPrompt_Returns201WithFullEntity()
    {
        var req = new CreateQuestionRequest(
            Title: "System Design Question",
            Type: "interview-prompt",
            Topic: "system-design",
            Difficulty: "hard",
            Statement: "Design a URL shortener.",
            ExpectedPoints:
            [
                "Hashing strategy",
                "Database choice",
                "Cache invalidation"
            ]
        );

        using var request = CreateAuthenticatedRequest(HttpMethod.Post, "/api/v1/admin/questions", req);
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<AdminQuestionDto>>(JsonOptions);
        Assert.NotNull(result?.Data);
        Assert.Equal(3, result.Data.ExpectedPoints?.Count);
        Assert.Equal("Hashing strategy", result.Data.ExpectedPoints?[0]);
    }

    // =========================================================================
    // 3. Validation rejection (400 VALIDATION_ERROR)
    // =========================================================================

    [Fact]
    public async Task CreateQuestion_McqMissingOptions_Returns400()
    {
        var req = new CreateQuestionRequest(
            Title: "Bad MCQ",
            Type: "mcq",
            Topic: "verbal",
            Difficulty: "easy",
            Statement: "Statement",
            Options: null,
            CorrectOptionIndex: 0
        );

        using var request = CreateAuthenticatedRequest(HttpMethod.Post, "/api/v1/admin/questions", req);
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var err = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);
        Assert.Equal(ErrorCodes.ValidationError, err?.Error.Code);
    }

    [Fact]
    public async Task CreateQuestion_McqInvalidCorrectOptionIndex_Returns400()
    {
        var req = new CreateQuestionRequest(
            Title: "Bad MCQ Index",
            Type: "mcq",
            Topic: "verbal",
            Difficulty: "easy",
            Statement: "Statement",
            Options: ["A", "B"],
            CorrectOptionIndex: 5
        );

        using var request = CreateAuthenticatedRequest(HttpMethod.Post, "/api/v1/admin/questions", req);
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var err = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);
        Assert.Equal(ErrorCodes.ValidationError, err?.Error.Code);
    }

    [Fact]
    public async Task CreateQuestion_CodingMissingSampleTestCase_Returns400()
    {
        var req = new CreateQuestionRequest(
            Title: "Bad Coding No Sample",
            Type: "coding",
            Topic: "coding",
            Difficulty: "easy",
            Statement: "Code statement",
            Language: "csharp",
            TestCases:
            [
                new CodingTestCaseDto("1", "1", false)
            ]
        );

        using var request = CreateAuthenticatedRequest(HttpMethod.Post, "/api/v1/admin/questions", req);
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var err = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);
        Assert.Equal(ErrorCodes.ValidationError, err?.Error.Code);
    }

    [Fact]
    public async Task CreateQuestion_CodingMissingLanguage_Returns400()
    {
        var req = new CreateQuestionRequest(
            Title: "Bad Coding No Language",
            Type: "coding",
            Topic: "coding",
            Difficulty: "easy",
            Statement: "Code statement",
            Language: null,
            TestCases:
            [
                new CodingTestCaseDto("1", "1", true)
            ]
        );

        using var request = CreateAuthenticatedRequest(HttpMethod.Post, "/api/v1/admin/questions", req);
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var err = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);
        Assert.Equal(ErrorCodes.ValidationError, err?.Error.Code);
    }

    [Fact]
    public async Task CreateQuestion_InterviewPromptMissingExpectedPoints_Returns400()
    {
        var req = new CreateQuestionRequest(
            Title: "Bad Prompt No Points",
            Type: "interview-prompt",
            Topic: "interview-prep",
            Difficulty: "medium",
            Statement: "Explain recursion",
            ExpectedPoints: []
        );

        using var request = CreateAuthenticatedRequest(HttpMethod.Post, "/api/v1/admin/questions", req);
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var err = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);
        Assert.Equal(ErrorCodes.ValidationError, err?.Error.Code);
    }

    [Fact]
    public async Task CreateQuestion_InvalidTopic_Returns400()
    {
        var req = new CreateQuestionRequest(
            Title: "Bad Topic",
            Type: "mcq",
            Topic: "invalid-topic-xyz",
            Difficulty: "easy",
            Statement: "Statement",
            Options: ["A", "B"],
            CorrectOptionIndex: 0
        );

        using var request = CreateAuthenticatedRequest(HttpMethod.Post, "/api/v1/admin/questions", req);
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var err = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);
        Assert.Equal(ErrorCodes.ValidationError, err?.Error.Code);
    }

    // =========================================================================
    // 4. GET /api/v1/admin/questions returns unsanitized data
    // =========================================================================

    [Fact]
    public async Task GetAdminQuestions_ReturnsFullUnsanitizedFields()
    {
        // 1. Create a coding question with sample and hidden test cases
        var codingReq = new CreateQuestionRequest(
            Title: "Unsanitized Coding Test",
            Type: "coding",
            Topic: "dsa",
            Difficulty: "hard",
            Statement: "Solve tree path.",
            Language: "python",
            TestCases:
            [
                new CodingTestCaseDto("sample", "sample", true),
                new CodingTestCaseDto("hidden", "hidden", false)
            ],
            Explanation: "DFS traversal"
        );
        using var createCoding = CreateAuthenticatedRequest(HttpMethod.Post, "/api/v1/admin/questions", codingReq);
        var createCodingRes = await _client.SendAsync(createCoding);
        Assert.Equal(HttpStatusCode.Created, createCodingRes.StatusCode);

        // 2. Query admin list
        using var listReq = CreateAuthenticatedRequest(HttpMethod.Get, "/api/v1/admin/questions?q=Unsanitized Coding Test");
        var listRes = await _client.SendAsync(listReq);
        Assert.Equal(HttpStatusCode.OK, listRes.StatusCode);

        var listBody = await listRes.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<AdminQuestionDto>>>(JsonOptions);
        Assert.NotNull(listBody?.Data);
        var item = Assert.Single(listBody.Data);

        // Verify full unsanitized data:
        // Has both test cases (hidden is NOT stripped!)
        Assert.Equal(2, item.TestCases?.Count);
        Assert.Contains(item.TestCases!, tc => !tc.IsSample);
        // Has explanation
        Assert.Equal("DFS traversal", item.Explanation);
    }

    [Fact]
    public async Task GetAdminQuestionById_ReturnsFullEntity()
    {
        var req = new CreateQuestionRequest(
            Title: "Specific ID Question",
            Type: "mcq",
            Topic: "verbal",
            Difficulty: "medium",
            Statement: "Statement",
            Options: ["Option 1", "Option 2"],
            CorrectOptionIndex: 1,
            Explanation: "Explanation here"
        );
        using var createReq = CreateAuthenticatedRequest(HttpMethod.Post, "/api/v1/admin/questions", req);
        var createRes = await _client.SendAsync(createReq);
        var created = (await createRes.Content.ReadFromJsonAsync<ApiResponse<AdminQuestionDto>>(JsonOptions))!.Data;

        using var getReq = CreateAuthenticatedRequest(HttpMethod.Get, $"/api/v1/admin/questions/{created.Id}");
        var getRes = await _client.SendAsync(getReq);
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);

        var retrieved = (await getRes.Content.ReadFromJsonAsync<ApiResponse<AdminQuestionDto>>(JsonOptions))!.Data;
        Assert.Equal(created.Id, retrieved.Id);
        Assert.Equal(1, retrieved.CorrectOptionIndex);
        Assert.Equal("Explanation here", retrieved.Explanation);
    }

    [Fact]
    public async Task GetAdminQuestionById_WhenNotFound_Returns404()
    {
        using var getReq = CreateAuthenticatedRequest(HttpMethod.Get, "/api/v1/admin/questions/999999");
        var getRes = await _client.SendAsync(getReq);
        Assert.Equal(HttpStatusCode.NotFound, getRes.StatusCode);
    }

    // =========================================================================
    // 5. PUT /api/v1/admin/questions/{id}
    // =========================================================================

    [Fact]
    public async Task UpdateQuestion_ValidUpdate_UpdatesAndReturnsEntity()
    {
        var initial = new CreateQuestionRequest(
            Title: "Initial Title",
            Type: "mcq",
            Topic: "verbal",
            Difficulty: "easy",
            Statement: "Initial Statement",
            Options: ["A", "B"],
            CorrectOptionIndex: 0
        );
        using var createReq = CreateAuthenticatedRequest(HttpMethod.Post, "/api/v1/admin/questions", initial);
        var createRes = await _client.SendAsync(createReq);
        var created = (await createRes.Content.ReadFromJsonAsync<ApiResponse<AdminQuestionDto>>(JsonOptions))!.Data;

        var updateReqBody = new UpdateQuestionRequest(
            Title: "Updated Title",
            Type: "mcq",
            Topic: "verbal",
            Difficulty: "hard",
            Statement: "Updated Statement",
            Options: ["A", "B", "C"],
            CorrectOptionIndex: 2,
            Explanation: "Updated explanation",
            Status: "rejected"
        );

        using var updateReq = CreateAuthenticatedRequest(HttpMethod.Put, $"/api/v1/admin/questions/{created.Id}", updateReqBody);
        var updateRes = await _client.SendAsync(updateReq);
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);

        var updated = (await updateRes.Content.ReadFromJsonAsync<ApiResponse<AdminQuestionDto>>(JsonOptions))!.Data;
        Assert.Equal("Updated Title", updated.Title);
        Assert.Equal("hard", updated.Difficulty);
        Assert.Equal(3, updated.Options?.Count);
        Assert.Equal(2, updated.CorrectOptionIndex);
        Assert.Equal("rejected", updated.Status);
    }

    [Fact]
    public async Task UpdateQuestion_WhenNotFound_Returns404()
    {
        var updateReqBody = new UpdateQuestionRequest(
            Title: "Nonexistent",
            Type: "mcq",
            Topic: "verbal",
            Difficulty: "easy",
            Statement: "Statement",
            Options: ["A", "B"],
            CorrectOptionIndex: 0
        );

        using var updateReq = CreateAuthenticatedRequest(HttpMethod.Put, "/api/v1/admin/questions/999999", updateReqBody);
        var updateRes = await _client.SendAsync(updateReq);
        Assert.Equal(HttpStatusCode.NotFound, updateRes.StatusCode);
    }

    // =========================================================================
    // 6. DELETE /api/v1/admin/questions/{id}
    // =========================================================================

    [Fact]
    public async Task DeleteQuestion_ExistingQuestion_Returns204AndDeletes()
    {
        var createReqBody = new CreateQuestionRequest(
            Title: "To Be Deleted",
            Type: "mcq",
            Topic: "verbal",
            Difficulty: "easy",
            Statement: "Statement",
            Options: ["A", "B"],
            CorrectOptionIndex: 0
        );
        using var createReq = CreateAuthenticatedRequest(HttpMethod.Post, "/api/v1/admin/questions", createReqBody);
        var createRes = await _client.SendAsync(createReq);
        var created = (await createRes.Content.ReadFromJsonAsync<ApiResponse<AdminQuestionDto>>(JsonOptions))!.Data;

        using var deleteReq = CreateAuthenticatedRequest(HttpMethod.Delete, $"/api/v1/admin/questions/{created.Id}");
        var deleteRes = await _client.SendAsync(deleteReq);
        Assert.Equal(HttpStatusCode.NoContent, deleteRes.StatusCode);

        // Verify gone
        using var verifyReq = CreateAuthenticatedRequest(HttpMethod.Get, $"/api/v1/admin/questions/{created.Id}");
        var verifyRes = await _client.SendAsync(verifyReq);
        Assert.Equal(HttpStatusCode.NotFound, verifyRes.StatusCode);
    }

    [Fact]
    public async Task DeleteQuestion_WhenNotFound_Returns404()
    {
        using var deleteReq = CreateAuthenticatedRequest(HttpMethod.Delete, "/api/v1/admin/questions/999999");
        var deleteRes = await _client.SendAsync(deleteReq);
        Assert.Equal(HttpStatusCode.NotFound, deleteRes.StatusCode);
    }

    // =========================================================================
    // 7. POST /api/v1/admin/questions/bulk
    // =========================================================================

    [Fact]
    public async Task BulkImport_WithMixedValidAndInvalid_ImportsValidAndReportsErrors()
    {
        var bulkReq = new BulkImportQuestionsRequest(
        [
            // Index 0: Valid MCQ
            new CreateQuestionRequest(
                Title: "Bulk Valid 1",
                Type: "mcq",
                Topic: "quantitative",
                Difficulty: "easy",
                Statement: "Statement 1",
                Options: ["A", "B"],
                CorrectOptionIndex: 0
            ),
            // Index 1: Invalid MCQ (options missing)
            new CreateQuestionRequest(
                Title: "Bulk Invalid 1",
                Type: "mcq",
                Topic: "quantitative",
                Difficulty: "easy",
                Statement: "Statement 2",
                Options: null,
                CorrectOptionIndex: 0
            ),
            // Index 2: Valid Coding
            new CreateQuestionRequest(
                Title: "Bulk Valid 2",
                Type: "coding",
                Topic: "coding",
                Difficulty: "medium",
                Statement: "Statement 3",
                Language: "python",
                TestCases:
                [
                    new CodingTestCaseDto("in", "out", true)
                ]
            ),
            // Index 3: Invalid Coding (no sample test case)
            new CreateQuestionRequest(
                Title: "Bulk Invalid 2",
                Type: "coding",
                Topic: "coding",
                Difficulty: "medium",
                Statement: "Statement 4",
                Language: "python",
                TestCases:
                [
                    new CodingTestCaseDto("in", "out", false)
                ]
            )
        ]);

        using var request = CreateAuthenticatedRequest(HttpMethod.Post, "/api/v1/admin/questions/bulk", bulkReq);
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ApiResponse<BulkImportResultDto>>(JsonOptions);
        Assert.NotNull(result?.Data);
        Assert.Equal(2, result.Data.Imported);
        Assert.Equal(2, result.Data.Failed.Count);

        var failedIndexes = result.Data.Failed.Select(f => f.Index).ToList();
        Assert.Contains(1, failedIndexes);
        Assert.Contains(3, failedIndexes);

        Assert.All(result.Data.Failed, f => Assert.False(string.IsNullOrWhiteSpace(f.Reason)));
    }
}
