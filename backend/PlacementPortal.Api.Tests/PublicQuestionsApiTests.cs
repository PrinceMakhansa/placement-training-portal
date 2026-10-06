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

public class PublicQuestionsTestWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = "PublicQuestionsTestDb_" + Guid.NewGuid();

    static PublicQuestionsTestWebApplicationFactory()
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
                ["ConnectionStrings:Default"] = "Host=localhost;Database=test;Username=postgres;Password=postgres"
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

    public async Task<Guid> SeedUserAsync(string nickname = "teststudent")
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

        return user.SessionToken;
    }

    public async Task SeedQuestionsAsync(IEnumerable<Question> questions)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlacementPortalDbContext>();

        db.Questions.AddRange(questions);
        await db.SaveChangesAsync();
    }
}

public class PublicQuestionsApiTests : IAsyncLifetime
{
    private readonly PublicQuestionsTestWebApplicationFactory _factory = new();
    private HttpClient _client = null!;
    private Guid _sessionToken;

    public async Task InitializeAsync()
    {
        _client = _factory.CreateClient();
        _sessionToken = await _factory.SeedUserAsync("student1");

        // Seed diverse test questions
        var now = DateTime.UtcNow;
        var questions = new List<Question>
        {
            new()
            {
                Title = "Two Sum",
                Type = QuestionType.Coding,
                Topic = "dsa",
                Difficulty = Difficulty.Easy,
                Statement = "Find two indices that sum up to target.",
                Language = "csharp",
                StarterCode = "public int[] TwoSum() {}",
                TestCases = JsonSerializer.Serialize(new[]
                {
                    new { input = "[2,7,11,15], 9", expectedOutput = "[0,1]", isSample = true },
                    new { input = "[3,2,4], 6", expectedOutput = "[1,2]", isSample = false },
                    new { input = "[3,3], 6", expectedOutput = "[0,1]", isSample = false }
                }),
                ExpectedPoints = null,
                CorrectOptionIndex = null,
                Explanation = "Use a hash map for O(n) lookup.",
                Status = QuestionStatus.Approved,
                CreatedAt = now.AddMinutes(-30),
                UpdatedAt = now.AddMinutes(-30)
            },
            new()
            {
                Title = "Profit & Loss Discount",
                Type = QuestionType.Mcq,
                Topic = "quantitative",
                Difficulty = Difficulty.Easy,
                Statement = "What is the final price after 20% discount on 100?",
                Options = JsonSerializer.Serialize(new[] { "70", "80", "90", "100" }),
                CorrectOptionIndex = 1,
                Explanation = "100 * 0.8 = 80.",
                Status = QuestionStatus.Approved,
                CreatedAt = now.AddMinutes(-20),
                UpdatedAt = now.AddMinutes(-20)
            },
            new()
            {
                Title = "Explain Virtual DOM",
                Type = QuestionType.InterviewPrompt,
                Topic = "core-cs",
                Difficulty = Difficulty.Medium,
                Statement = "Explain how React's Virtual DOM works and its diffing algorithm.",
                ExpectedPoints = JsonSerializer.Serialize(new[] { "Reconciliation process", "Fiber architecture", "Batching" }),
                Explanation = "Key concept in front-end system design.",
                Status = QuestionStatus.Approved,
                CreatedAt = now.AddMinutes(-10),
                UpdatedAt = now.AddMinutes(-10)
            },
            new()
            {
                Title = "Pending DSA Question",
                Type = QuestionType.Coding,
                Topic = "dsa",
                Difficulty = Difficulty.Hard,
                Statement = "Should NOT appear in public API because pending.",
                Language = "csharp",
                Status = QuestionStatus.Pending,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Title = "Rejected MCQ Question",
                Type = QuestionType.Mcq,
                Topic = "quantitative",
                Difficulty = Difficulty.Hard,
                Statement = "Should NOT appear in public API because rejected.",
                Options = JsonSerializer.Serialize(new[] { "A", "B" }),
                CorrectOptionIndex = 0,
                Status = QuestionStatus.Rejected,
                CreatedAt = now,
                UpdatedAt = now
            }
        };

        await _factory.SeedQuestionsAsync(questions);
    }

    public Task DisposeAsync()
    {
        _factory.Dispose();
        _client.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task GetQuestions_WithoutSessionToken_Returns401Unauthorized()
    {
        var response = await _client.GetAsync("/api/v1/questions");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;
        Assert.True(root.TryGetProperty("error", out var errorProp));
        Assert.Equal("UNAUTHORIZED", errorProp.GetProperty("code").GetString());
    }

    [Fact]
    public async Task GetQuestions_WithInvalidSessionToken_Returns401Unauthorized()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/questions");
        request.Headers.Add("X-Session-Token", Guid.NewGuid().ToString());

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetQuestions_WithValidSessionToken_Returns200WithPaginatedResults()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/questions");
        request.Headers.Add("X-Session-Token", _sessionToken.ToString());

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;

        Assert.True(root.TryGetProperty("data", out var dataProp));
        Assert.True(root.TryGetProperty("meta", out var metaProp));

        Assert.Equal(JsonValueKind.Array, dataProp.ValueKind);
        Assert.Equal(3, dataProp.GetArrayLength()); // only 3 approved

        Assert.Equal(3, metaProp.GetProperty("total").GetInt32());
        Assert.Equal(1, metaProp.GetProperty("page").GetInt32());
        Assert.Equal(20, metaProp.GetProperty("pageSize").GetInt32());
    }

    [Fact]
    public async Task GetQuestions_CriticalSanitization_NeverLeaksAnswersOrExplanationsOrHiddenTestCases()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/questions");
        request.Headers.Add("X-Session-Token", _sessionToken.ToString());

        var response = await _client.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();

        // 1. Raw string inspection for sensitive key names in JSON
        Assert.DoesNotContain("correctOptionIndex", content);
        Assert.DoesNotContain("correct_option_index", content);
        Assert.DoesNotContain("explanation", content);

        // 2. Parsed JSON object inspection
        using var doc = JsonDocument.Parse(content);
        var items = doc.RootElement.GetProperty("data").EnumerateArray().ToList();

        foreach (var item in items)
        {
            Assert.False(item.TryGetProperty("correctOptionIndex", out _));
            Assert.False(item.TryGetProperty("explanation", out _));

            var type = item.GetProperty("type").GetString();
            if (type == "coding")
            {
                Assert.True(item.TryGetProperty("testCases", out var testCasesProp));
                if (testCasesProp.ValueKind == JsonValueKind.Array)
                {
                    Assert.Single(testCasesProp.EnumerateArray()); // exactly 1 sample case
                    var sampleCase = testCasesProp.EnumerateArray().First();
                    Assert.True(sampleCase.GetProperty("isSample").GetBoolean());
                    Assert.Equal("[2,7,11,15], 9", sampleCase.GetProperty("input").GetString());
                }
            }
            else if (type == "interview-prompt")
            {
                Assert.True(item.TryGetProperty("expectedPoints", out var pointsProp));
                Assert.Equal(JsonValueKind.Array, pointsProp.ValueKind);
                Assert.Equal(3, pointsProp.GetArrayLength());
            }
            else if (type == "mcq")
            {
                Assert.True(item.TryGetProperty("options", out var optionsProp));
                Assert.Equal(JsonValueKind.Array, optionsProp.ValueKind);
                Assert.Equal(4, optionsProp.GetArrayLength());
            }
        }
    }

    [Fact]
    public async Task GetQuestions_ExcludesNonApprovedQuestions()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/questions");
        request.Headers.Add("X-Session-Token", _sessionToken.ToString());

        var response = await _client.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);
        var items = doc.RootElement.GetProperty("data").EnumerateArray().ToList();

        Assert.DoesNotContain(items, i => i.GetProperty("title").GetString() == "Pending DSA Question");
        Assert.DoesNotContain(items, i => i.GetProperty("title").GetString() == "Rejected MCQ Question");
        Assert.All(items, i => Assert.Equal("approved", i.GetProperty("status").GetString()));
    }

    [Theory]
    [InlineData("dsa", 1)]
    [InlineData("DSA", 1)]
    [InlineData("quantitative", 1)]
    [InlineData("core-cs", 1)]
    [InlineData("unknown", 0)]
    public async Task GetQuestions_FilterByTopic_ReturnsMatchingQuestions(string topic, int expectedCount)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/questions?topic={topic}");
        request.Headers.Add("X-Session-Token", _sessionToken.ToString());

        var response = await _client.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);

        var data = doc.RootElement.GetProperty("data");
        Assert.Equal(expectedCount, data.GetArrayLength());
    }

    [Theory]
    [InlineData("easy", 2)]
    [InlineData("EASY", 2)]
    [InlineData("medium", 1)]
    [InlineData("hard", 0)]
    public async Task GetQuestions_FilterByDifficulty_ReturnsMatchingQuestions(string difficulty, int expectedCount)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/questions?difficulty={difficulty}");
        request.Headers.Add("X-Session-Token", _sessionToken.ToString());

        var response = await _client.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);

        var data = doc.RootElement.GetProperty("data");
        Assert.Equal(expectedCount, data.GetArrayLength());
    }

    [Theory]
    [InlineData("coding", 1)]
    [InlineData("mcq", 1)]
    [InlineData("interview-prompt", 1)]
    [InlineData("unknown", 0)]
    public async Task GetQuestions_FilterByType_ReturnsMatchingQuestions(string type, int expectedCount)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/questions?type={type}");
        request.Headers.Add("X-Session-Token", _sessionToken.ToString());

        var response = await _client.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);

        var data = doc.RootElement.GetProperty("data");
        Assert.Equal(expectedCount, data.GetArrayLength());
    }

    [Theory]
    [InlineData("Sum", 1)]
    [InlineData("sum", 1)]
    [InlineData("indices", 1)] // in statement
    [InlineData("discount", 1)]
    [InlineData("nonexistent", 0)]
    public async Task GetQuestions_FilterBySearchQuery_MatchesTitleOrStatement(string query, int expectedCount)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/questions?q={query}");
        request.Headers.Add("X-Session-Token", _sessionToken.ToString());

        var response = await _client.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);

        var data = doc.RootElement.GetProperty("data");
        Assert.Equal(expectedCount, data.GetArrayLength());
    }

    [Fact]
    public async Task GetQuestions_PaginationParameters_PaginatesProperly()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/questions?page=2&pageSize=2");
        request.Headers.Add("X-Session-Token", _sessionToken.ToString());

        var response = await _client.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);

        var data = doc.RootElement.GetProperty("data");
        var meta = doc.RootElement.GetProperty("meta");

        Assert.Equal(1, data.GetArrayLength()); // 3 total, page 2 with size 2 has 1 item
        Assert.Equal(3, meta.GetProperty("total").GetInt32());
        Assert.Equal(2, meta.GetProperty("page").GetInt32());
        Assert.Equal(2, meta.GetProperty("pageSize").GetInt32());
    }
}
