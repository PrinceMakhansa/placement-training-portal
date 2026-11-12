using System.Net;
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
using PlacementPortal.Api.Services;
using Xunit;

namespace PlacementPortal.Api.Tests;

public class FakePistonService : IPistonService
{
    public Func<string, string, string, PistonExecutionResult>? OnExecute { get; set; }

    public Task<PistonExecutionResult> ExecuteCodeAsync(
        string language,
        string code,
        string stdin,
        CancellationToken cancellationToken = default)
    {
        if (OnExecute != null)
        {
            return Task.FromResult(OnExecute(language, code, stdin));
        }

        return Task.FromResult(new PistonExecutionResult(
            Success: true,
            ExitCode: 0,
            Stdout: "output\n",
            Stderr: string.Empty,
            CompileError: null,
            TimedOut: false
        ));
    }
}

public class TestRunnerTestWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = "TestRunnerTestDb_" + Guid.NewGuid();
    public FakePistonService PistonService { get; } = new();

    static TestRunnerTestWebApplicationFactory()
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
                options.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning));
            });

            var pistonDescriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IPistonService));
            if (pistonDescriptor != null)
            {
                services.Remove(pistonDescriptor);
            }
            services.AddSingleton<IPistonService>(PistonService);
        });
    }

    public async Task<(User User, Guid SessionToken)> SeedUserAsync(string nickname)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlacementPortalDbContext>();

        var user = new User
        {
            Nickname = nickname,
            SessionToken = Guid.NewGuid(),
            CurrentStreak = 0,
            CreatedAt = DateTime.UtcNow
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();

        return (user, user.SessionToken);
    }

    public async Task<(Test Test, Question McqQuestion, Question CodingQuestion)> SeedTestWithQuestionsAsync(int userId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlacementPortalDbContext>();

        var mcq = new Question
        {
            Title = "MCQ 1",
            Type = QuestionType.Mcq,
            Topic = TopicConstants.Dsa,
            Difficulty = Difficulty.Easy,
            Statement = "What is the time complexity of binary search?",
            Options = JsonSerializer.Serialize(new[] { "O(1)", "O(n)", "O(log n)", "O(n^2)" }),
            CorrectOptionIndex = 2,
            Explanation = "Binary search divides the search space in half each step.",
            Status = QuestionStatus.Approved,
            Source = QuestionSource.Admin,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var coding = new Question
        {
            Title = "Coding 1",
            Type = QuestionType.Coding,
            Topic = TopicConstants.Coding,
            Difficulty = Difficulty.Medium,
            Statement = "Double the input number.",
            Language = "javascript",
            StarterCode = "function solution(x) { return x; }",
            TestCases = JsonSerializer.Serialize(new[]
            {
                new { input = "2", expectedOutput = "4", isSample = true },
                new { input = "5", expectedOutput = "10", isSample = false }
            }),
            Explanation = "Multiply x by 2.",
            Status = QuestionStatus.Approved,
            Source = QuestionSource.Admin,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.Questions.AddRange(mcq, coding);
        await db.SaveChangesAsync();

        var test = new Test
        {
            CreatedById = userId,
            Topics = JsonSerializer.Serialize(new[] { TopicConstants.Dsa, TopicConstants.Coding }),
            Type = "mixed",
            Difficulty = Difficulty.Medium,
            QuestionCount = 2,
            TimeLimitMinutes = 30,
            Mode = TestMode.Normal,
            CreatedAt = DateTime.UtcNow
        };

        db.Tests.Add(test);
        await db.SaveChangesAsync();

        db.TestQuestions.AddRange(
            new TestQuestion { TestId = test.Id, QuestionId = mcq.Id, OrderIndex = 0 },
            new TestQuestion { TestId = test.Id, QuestionId = coding.Id, OrderIndex = 1 }
        );
        await db.SaveChangesAsync();

        return (test, mcq, coding);
    }
}

public class TestRunnerApiTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static HttpClient CreateClient(TestRunnerTestWebApplicationFactory factory, Guid? token = null)
    {
        var client = factory.CreateClient();
        if (token.HasValue)
        {
            client.DefaultRequestHeaders.Add("X-Session-Token", token.Value.ToString());
        }
        return client;
    }

    [Fact]
    public async Task StartAttempt_WithoutSessionToken_Returns401Unauthorized()
    {
        using var factory = new TestRunnerTestWebApplicationFactory();
        var (user, _) = await factory.SeedUserAsync("student");
        var (test, _, _) = await factory.SeedTestWithQuestionsAsync(user.Id);

        using var client = CreateClient(factory, token: null);
        var response = await client.PostAsync($"/api/v1/tests/{test.Id}/attempts", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task StartAttempt_ValidSession_Returns201WithSanitizedQuestions()
    {
        using var factory = new TestRunnerTestWebApplicationFactory();
        var (user, token) = await factory.SeedUserAsync("student");
        var (test, mcq, coding) = await factory.SeedTestWithQuestionsAsync(user.Id);

        using var client = CreateClient(factory, token);
        var response = await client.PostAsync($"/api/v1/tests/{test.Id}/attempts", null);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<StartAttemptResponse>>(JsonOptions);
        Assert.NotNull(body);
        Assert.NotNull(body.Data);
        Assert.Equal(test.Id, body.Data.TestId);
        Assert.Equal(AttemptStatus.InProgress, body.Data.Status);
        Assert.Equal(2, body.Data.Questions.Count);

        // Verify MCQ is sanitized (options are returned, but NO correct option or explanation exist on SanitizedQuestionDto)
        var mcqDto = body.Data.Questions.First(q => q.Id == mcq.Id);
        Assert.NotNull(mcqDto.Options);
        Assert.Equal(4, mcqDto.Options.Count);

        // Verify Coding question has only sample test cases
        var codingDto = body.Data.Questions.First(q => q.Id == coding.Id);
        Assert.NotNull(codingDto.SampleTestCases);
        Assert.Single(codingDto.SampleTestCases);
        Assert.True(codingDto.SampleTestCases[0].IsSample);
        Assert.Equal("2", codingDto.SampleTestCases[0].Input);
        Assert.Equal("4", codingDto.SampleTestCases[0].ExpectedOutput);
    }

    [Fact]
    public async Task StartAttempt_WhenAttemptAlreadyInProgress_Returns409Conflict()
    {
        using var factory = new TestRunnerTestWebApplicationFactory();
        var (user, token) = await factory.SeedUserAsync("student");
        var (test, _, _) = await factory.SeedTestWithQuestionsAsync(user.Id);

        using var client = CreateClient(factory, token);
        var firstResponse = await client.PostAsync($"/api/v1/tests/{test.Id}/attempts", null);
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        // Second attempt on same test while first is in progress
        var secondResponse = await client.PostAsync($"/api/v1/tests/{test.Id}/attempts", null);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);

        var errorBody = await secondResponse.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);
        Assert.NotNull(errorBody);
        Assert.Equal(ErrorCodes.AttemptInProgress, errorBody.Error.Code);
    }

    [Fact]
    public async Task GetProgress_ReturnsRemainingSecondsAndSavedAnswers()
    {
        using var factory = new TestRunnerTestWebApplicationFactory();
        var (user, token) = await factory.SeedUserAsync("student");
        var (test, mcq, _) = await factory.SeedTestWithQuestionsAsync(user.Id);

        using var client = CreateClient(factory, token);
        var startResponse = await client.PostAsync($"/api/v1/tests/{test.Id}/attempts", null);
        var startBody = await startResponse.Content.ReadFromJsonAsync<ApiResponse<StartAttemptResponse>>(JsonOptions);
        var attemptId = startBody!.Data.AttemptId;

        // Save an answer first
        var saveResponse = await client.PutAsJsonAsync($"/api/v1/attempts/{attemptId}/answers/{mcq.Id}", new SaveAnswerRequest(
            SelectedOptionIndex: 2
        ));
        Assert.Equal(HttpStatusCode.OK, saveResponse.StatusCode);

        // Fetch progress
        var progressResponse = await client.GetAsync($"/api/v1/attempts/{attemptId}/progress");
        Assert.Equal(HttpStatusCode.OK, progressResponse.StatusCode);

        var progressBody = await progressResponse.Content.ReadFromJsonAsync<ApiResponse<AttemptProgressResponse>>(JsonOptions);
        Assert.NotNull(progressBody);
        Assert.Equal(attemptId, progressBody.Data.AttemptId);
        Assert.True(progressBody.Data.RemainingSeconds > 0);
        Assert.Equal(AttemptStatus.InProgress, progressBody.Data.Status);
        Assert.Single(progressBody.Data.Answers);
        Assert.Equal(mcq.Id, progressBody.Data.Answers[0].QuestionId);
        Assert.Equal(2, progressBody.Data.Answers[0].SelectedOptionIndex);
    }

    [Fact]
    public async Task GetProgress_DifferentUser_Returns403Forbidden()
    {
        using var factory = new TestRunnerTestWebApplicationFactory();
        var (owner, ownerToken) = await factory.SeedUserAsync("owner");
        var (other, otherToken) = await factory.SeedUserAsync("other");
        var (test, _, _) = await factory.SeedTestWithQuestionsAsync(owner.Id);

        using var ownerClient = CreateClient(factory, ownerToken);
        var startResponse = await ownerClient.PostAsync($"/api/v1/tests/{test.Id}/attempts", null);
        var startBody = await startResponse.Content.ReadFromJsonAsync<ApiResponse<StartAttemptResponse>>(JsonOptions);
        var attemptId = startBody!.Data.AttemptId;

        // Other user attempts to get progress
        using var otherClient = CreateClient(factory, otherToken);
        var progressResponse = await otherClient.GetAsync($"/api/v1/attempts/{attemptId}/progress");
        Assert.Equal(HttpStatusCode.Forbidden, progressResponse.StatusCode);

        var errorBody = await progressResponse.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);
        Assert.NotNull(errorBody);
        Assert.Equal(ErrorCodes.Forbidden, errorBody.Error.Code);
    }

    [Fact]
    public async Task SaveAnswer_UpdatesUserAnswer_Returns200OK()
    {
        using var factory = new TestRunnerTestWebApplicationFactory();
        var (user, token) = await factory.SeedUserAsync("student");
        var (test, mcq, _) = await factory.SeedTestWithQuestionsAsync(user.Id);

        using var client = CreateClient(factory, token);
        var startResponse = await client.PostAsync($"/api/v1/tests/{test.Id}/attempts", null);
        var startBody = await startResponse.Content.ReadFromJsonAsync<ApiResponse<StartAttemptResponse>>(JsonOptions);
        var attemptId = startBody!.Data.AttemptId;

        // Save answer initial
        var response1 = await client.PutAsJsonAsync($"/api/v1/attempts/{attemptId}/answers/{mcq.Id}", new SaveAnswerRequest(
            SelectedOptionIndex: 1
        ));
        Assert.Equal(HttpStatusCode.OK, response1.StatusCode);
        var body1 = await response1.Content.ReadFromJsonAsync<ApiResponse<SaveAnswerResponse>>(JsonOptions);
        Assert.NotNull(body1);
        Assert.Equal(mcq.Id, body1.Data.QuestionId);

        // Update answer
        var response2 = await client.PutAsJsonAsync($"/api/v1/attempts/{attemptId}/answers/{mcq.Id}", new SaveAnswerRequest(
            SelectedOptionIndex: 2
        ));
        Assert.Equal(HttpStatusCode.OK, response2.StatusCode);

        // Verify in progress
        var progressResponse = await client.GetAsync($"/api/v1/attempts/{attemptId}/progress");
        var progressBody = await progressResponse.Content.ReadFromJsonAsync<ApiResponse<AttemptProgressResponse>>(JsonOptions);
        Assert.Equal(2, progressBody!.Data.Answers[0].SelectedOptionIndex);
    }

    [Fact]
    public async Task RunSample_ReturnsSampleTestCaseExecution()
    {
        using var factory = new TestRunnerTestWebApplicationFactory();
        factory.PistonService.OnExecute = (lang, code, stdin) =>
        {
            return new PistonExecutionResult(
                Success: true,
                ExitCode: 0,
                Stdout: "4\n",
                Stderr: string.Empty,
                CompileError: null,
                TimedOut: false
            );
        };

        var (user, token) = await factory.SeedUserAsync("student");
        var (test, _, coding) = await factory.SeedTestWithQuestionsAsync(user.Id);

        using var client = CreateClient(factory, token);
        var startResponse = await client.PostAsync($"/api/v1/tests/{test.Id}/attempts", null);
        var startBody = await startResponse.Content.ReadFromJsonAsync<ApiResponse<StartAttemptResponse>>(JsonOptions);
        var attemptId = startBody!.Data.AttemptId;

        var runResponse = await client.PostAsJsonAsync($"/api/v1/attempts/{attemptId}/run-sample", new RunSampleRequest(
            QuestionId: coding.Id,
            Code: "console.log(4);",
            Language: "javascript"
        ));

        Assert.Equal(HttpStatusCode.OK, runResponse.StatusCode);
        var runBody = await runResponse.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<TestCaseExecutionDto>>>(JsonOptions);
        Assert.NotNull(runBody);
        Assert.Single(runBody.Data);
        Assert.True(runBody.Data[0].Passed);
        Assert.Equal("4\n", runBody.Data[0].ActualOutput);
    }

    [Fact]
    public async Task SubmitAttempt_ReturnsScore_AndIsIdempotent()
    {
        using var factory = new TestRunnerTestWebApplicationFactory();
        var (user, token) = await factory.SeedUserAsync("student");
        var (test, mcq, _) = await factory.SeedTestWithQuestionsAsync(user.Id);

        using var client = CreateClient(factory, token);
        var startResponse = await client.PostAsync($"/api/v1/tests/{test.Id}/attempts", null);
        var startBody = await startResponse.Content.ReadFromJsonAsync<ApiResponse<StartAttemptResponse>>(JsonOptions);
        var attemptId = startBody!.Data.AttemptId;

        // Answer MCQ correctly (index 2)
        await client.PutAsJsonAsync($"/api/v1/attempts/{attemptId}/answers/{mcq.Id}", new SaveAnswerRequest(
            SelectedOptionIndex: 2
        ));

        // Submit attempt
        var submitResponse = await client.PostAsJsonAsync($"/api/v1/attempts/{attemptId}/submit", new SubmitAttemptRequest());
        Assert.Equal(HttpStatusCode.OK, submitResponse.StatusCode);

        var submitBody = await submitResponse.Content.ReadFromJsonAsync<ApiResponse<SubmitAttemptResponse>>(JsonOptions);
        Assert.NotNull(submitBody);
        Assert.Equal(attemptId, submitBody.Data.AttemptId);
        Assert.Equal(10m, submitBody.Data.Score);
        Assert.Equal(50, submitBody.Data.MaxScore);
        var firstSubmittedAt = submitBody.Data.SubmittedAt;

        // Repeated submit should be idempotent and return existing score
        var repeatedResponse = await client.PostAsJsonAsync($"/api/v1/attempts/{attemptId}/submit", new SubmitAttemptRequest());
        Assert.Equal(HttpStatusCode.OK, repeatedResponse.StatusCode);

        var repeatedBody = await repeatedResponse.Content.ReadFromJsonAsync<ApiResponse<SubmitAttemptResponse>>(JsonOptions);
        Assert.NotNull(repeatedBody);
        Assert.Equal(10m, repeatedBody.Data.Score);
        Assert.Equal(firstSubmittedAt, repeatedBody.Data.SubmittedAt);
    }

    [Fact]
    public async Task GetResults_ReturnsFullUnsanitizedDetailsForOwner()
    {
        using var factory = new TestRunnerTestWebApplicationFactory();
        var (user, token) = await factory.SeedUserAsync("student");
        var (test, mcq, _) = await factory.SeedTestWithQuestionsAsync(user.Id);

        using var client = CreateClient(factory, token);
        var startResponse = await client.PostAsync($"/api/v1/tests/{test.Id}/attempts", null);
        var startBody = await startResponse.Content.ReadFromJsonAsync<ApiResponse<StartAttemptResponse>>(JsonOptions);
        var attemptId = startBody!.Data.AttemptId;

        await client.PutAsJsonAsync($"/api/v1/attempts/{attemptId}/answers/{mcq.Id}", new SaveAnswerRequest(
            SelectedOptionIndex: 2
        ));

        await client.PostAsJsonAsync($"/api/v1/attempts/{attemptId}/submit", new SubmitAttemptRequest());

        // Get results
        var resultResponse = await client.GetAsync($"/api/v1/attempts/{attemptId}");
        Assert.Equal(HttpStatusCode.OK, resultResponse.StatusCode);

        var resultBody = await resultResponse.Content.ReadFromJsonAsync<ApiResponse<FullAttemptResultResponse>>(JsonOptions);
        Assert.NotNull(resultBody);
        Assert.Equal(attemptId, resultBody.Data.AttemptId);
        Assert.Equal(AttemptStatus.Submitted, resultBody.Data.Status);
        Assert.Equal(10m, resultBody.Data.Score);

        var mcqAnswer = resultBody.Data.Answers.First(a => a.QuestionId == mcq.Id);
        Assert.True(mcqAnswer.IsCorrect);
        Assert.Equal(10m, mcqAnswer.ScoreAwarded);
        Assert.Equal(2, mcqAnswer.CorrectOptionIndex);
        Assert.Equal(mcq.Explanation, mcqAnswer.Explanation);
    }
    [Fact]
    public async Task RecordViolation_IncrementsCount_And_FlagsAt3rdViolation()
    {
        using var factory = new TestRunnerTestWebApplicationFactory();
        var (user, token) = await factory.SeedUserAsync("strict-student");
        var (test, _, _) = await factory.SeedTestWithQuestionsAsync(user.Id);

        using var client = CreateClient(factory, token);
        var startResponse = await client.PostAsync($"/api/v1/tests/{test.Id}/attempts", null);
        var startBody = await startResponse.Content.ReadFromJsonAsync<ApiResponse<StartAttemptResponse>>(JsonOptions);
        var attemptId = startBody!.Data.AttemptId;

        // 1st violation: tab-switch
        var v1Res = await client.PostAsJsonAsync($"/api/v1/attempts/{attemptId}/violations", new RecordViolationRequest("tab-switch"));
        Assert.Equal(HttpStatusCode.OK, v1Res.StatusCode);
        var v1Body = await v1Res.Content.ReadFromJsonAsync<ApiResponse<RecordViolationResponse>>(JsonOptions);
        Assert.Equal(1, v1Body!.Data.ViolationCount);
        Assert.False(v1Body.Data.IsFlagged);

        // 2nd violation: fullscreen-exit
        var v2Res = await client.PostAsJsonAsync($"/api/v1/attempts/{attemptId}/violations", new RecordViolationRequest("fullscreen-exit"));
        var v2Body = await v2Res.Content.ReadFromJsonAsync<ApiResponse<RecordViolationResponse>>(JsonOptions);
        Assert.Equal(2, v2Body!.Data.ViolationCount);
        Assert.False(v2Body.Data.IsFlagged);

        // 3rd violation: copy-attempt -> should flag attempt!
        var v3Res = await client.PostAsJsonAsync($"/api/v1/attempts/{attemptId}/violations", new RecordViolationRequest("copy-attempt"));
        var v3Body = await v3Res.Content.ReadFromJsonAsync<ApiResponse<RecordViolationResponse>>(JsonOptions);
        Assert.Equal(3, v3Body!.Data.ViolationCount);
        Assert.True(v3Body.Data.IsFlagged);

        // 4th violation: still logs and stays flagged
        var v4Res = await client.PostAsJsonAsync($"/api/v1/attempts/{attemptId}/violations", new RecordViolationRequest("paste-attempt"));
        var v4Body = await v4Res.Content.ReadFromJsonAsync<ApiResponse<RecordViolationResponse>>(JsonOptions);
        Assert.Equal(4, v4Body!.Data.ViolationCount);
        Assert.True(v4Body.Data.IsFlagged);
    }

    [Fact]
    public async Task RecordViolation_DifferentUser_Returns403Forbidden()
    {
        using var factory = new TestRunnerTestWebApplicationFactory();
        var (owner, ownerToken) = await factory.SeedUserAsync("owner");
        var (other, otherToken) = await factory.SeedUserAsync("other");
        var (test, _, _) = await factory.SeedTestWithQuestionsAsync(owner.Id);

        using var ownerClient = CreateClient(factory, ownerToken);
        var startResponse = await ownerClient.PostAsync($"/api/v1/tests/{test.Id}/attempts", null);
        var startBody = await startResponse.Content.ReadFromJsonAsync<ApiResponse<StartAttemptResponse>>(JsonOptions);
        var attemptId = startBody!.Data.AttemptId;

        using var otherClient = CreateClient(factory, otherToken);
        var vRes = await otherClient.PostAsJsonAsync($"/api/v1/attempts/{attemptId}/violations", new RecordViolationRequest("tab-switch"));
        Assert.Equal(HttpStatusCode.Forbidden, vRes.StatusCode);
    }


    [Fact]
    public async Task PublicQuestionPayloads_RawJson_NeverLeaksAnswersExplanationsOrHiddenTestCases()
    {
        using var factory = new TestRunnerTestWebApplicationFactory();
        var (user, token) = await factory.SeedUserAsync("student");
        var (test, _, _) = await factory.SeedTestWithQuestionsAsync(user.Id);

        using var client = CreateClient(factory, token);
        var startResponse = await client.PostAsync($"/api/v1/tests/{test.Id}/attempts", null);
        Assert.Equal(HttpStatusCode.Created, startResponse.StatusCode);
        var startJson = await startResponse.Content.ReadAsStringAsync();
        AssertPublicQuestionPayloadIsSanitized(startJson);

        var startBody = await startResponse.Content.ReadFromJsonAsync<ApiResponse<StartAttemptResponse>>(JsonOptions);
        var attemptId = startBody!.Data.AttemptId;

        var progressResponse = await client.GetAsync($"/api/v1/attempts/{attemptId}/progress");
        Assert.Equal(HttpStatusCode.OK, progressResponse.StatusCode);
        var progressJson = await progressResponse.Content.ReadAsStringAsync();
        AssertPublicQuestionPayloadIsSanitized(progressJson);

        var dailyResponse = await client.GetAsync("/api/v1/daily");
        Assert.Equal(HttpStatusCode.OK, dailyResponse.StatusCode);
        var dailyJson = await dailyResponse.Content.ReadAsStringAsync();
        AssertPublicQuestionPayloadIsSanitized(dailyJson);
    }

    private static void AssertPublicQuestionPayloadIsSanitized(string content)
    {
        Assert.DoesNotContain("correctOptionIndex", content, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("correct_option_index", content, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("explanation", content, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hidden_input", content, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hidden_output", content, StringComparison.OrdinalIgnoreCase);
    }

}
