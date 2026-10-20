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

namespace PlacementPortal.Api.Tests;

public class TestConfigTestWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = "TestConfigTestDb_" + Guid.NewGuid();

    static TestConfigTestWebApplicationFactory()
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

    public async Task<Question> SeedQuestionAsync(
        string topic = TopicConstants.Dsa,
        string type = QuestionType.Mcq,
        string difficulty = Difficulty.Easy,
        string status = QuestionStatus.Approved,
        string? title = null)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlacementPortalDbContext>();

        var question = new Question
        {
            Title = title ?? $"Question {Guid.NewGuid():N}",
            Type = type,
            Topic = topic,
            Difficulty = difficulty,
            Statement = "Sample statement",
            Options = type == QuestionType.Mcq ? "[\"A\",\"B\",\"C\",\"D\"]" : null,
            CorrectOptionIndex = type == QuestionType.Mcq ? 0 : null,
            Language = type == QuestionType.Coding ? "javascript" : null,
            TestCases = type == QuestionType.Coding
                ? "[{\"input\":\"1\",\"expectedOutput\":\"2\",\"isSample\":true}]"
                : null,
            Status = status,
            Source = QuestionSource.Admin,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.Questions.Add(question);
        await db.SaveChangesAsync();

        return question;
    }

    public async Task<List<TestQuestion>> GetTestQuestionsAsync(int testId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlacementPortalDbContext>();

        return await db.TestQuestions
            .Where(tq => tq.TestId == testId)
            .OrderBy(tq => tq.OrderIndex)
            .ToListAsync();
    }
}

public class TestConfigApiTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static HttpClient CreateClient(TestConfigTestWebApplicationFactory factory, Guid token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Session-Token", token.ToString());
        return client;
    }

    [Fact]
    public async Task CreateTest_Returns201_AndFreezesExactlyRequestedQuestions()
    {
        using var factory = new TestConfigTestWebApplicationFactory();
        var (_, token) = await factory.SeedUserAsync("student");
        for (var i = 0; i < 12; i++)
        {
            await factory.SeedQuestionAsync();
        }

        using var client = CreateClient(factory, token);
        var response = await client.PostAsJsonAsync("/api/v1/tests", new
        {
            topics = new[] { TopicConstants.Dsa },
            type = QuestionType.Mcq,
            difficulty = Difficulty.Easy,
            questionCount = 5,
            timeLimitMinutes = 30,
            mode = TestMode.Normal
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<TestSummaryDto>>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(5, body.Data.QuestionCount);
        Assert.Equal(30, body.Data.TimeLimitMinutes);
        Assert.Equal(TestMode.Normal, body.Data.Mode);

        var stored = await factory.GetTestQuestionsAsync(body.Data.Id);
        Assert.Equal(5, stored.Count);
        Assert.Equal([0, 1, 2, 3, 4], stored.Select(tq => tq.OrderIndex).ToArray());
    }

    [Fact]
    public async Task CreateTest_SelectsOnlyApprovedQuestionsMatchingEveryFilter()
    {
        using var factory = new TestConfigTestWebApplicationFactory();
        var (_, token) = await factory.SeedUserAsync("student");

        for (var i = 0; i < 5; i++)
        {
            await factory.SeedQuestionAsync();
        }

        await factory.SeedQuestionAsync(status: QuestionStatus.Pending);
        await factory.SeedQuestionAsync(topic: TopicConstants.Quantitative);
        await factory.SeedQuestionAsync(difficulty: Difficulty.Hard);
        await factory.SeedQuestionAsync(type: QuestionType.Coding);

        using var client = CreateClient(factory, token);
        var response = await client.PostAsJsonAsync("/api/v1/tests", new
        {
            topics = new[] { TopicConstants.Dsa },
            type = QuestionType.Mcq,
            difficulty = Difficulty.Easy,
            questionCount = 5,
            timeLimitMinutes = 20,
            mode = TestMode.Strict
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<TestSummaryDto>>(JsonOptions);
        var stored = await factory.GetTestQuestionsAsync(body!.Data.Id);
        Assert.Equal(5, stored.Count);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlacementPortalDbContext>();
        var selectedIds = stored.Select(tq => tq.QuestionId).ToList();
        var selected = await db.Questions.Where(q => selectedIds.Contains(q.Id)).ToListAsync();

        Assert.All(selected, q =>
        {
            Assert.Equal(QuestionStatus.Approved, q.Status);
            Assert.Equal(QuestionType.Mcq, q.Type);
            Assert.Equal(TopicConstants.Dsa, q.Topic);
            Assert.Equal(Difficulty.Easy, q.Difficulty);
        });
    }

    [Fact]
    public async Task CreateTest_NullDifficulty_AcceptsAnyDifficulty()
    {
        using var factory = new TestConfigTestWebApplicationFactory();
        var (_, token) = await factory.SeedUserAsync("student");
        await factory.SeedQuestionAsync(difficulty: Difficulty.Easy);
        await factory.SeedQuestionAsync(difficulty: Difficulty.Medium);
        await factory.SeedQuestionAsync(difficulty: Difficulty.Hard);
        await factory.SeedQuestionAsync(difficulty: Difficulty.Easy);
        await factory.SeedQuestionAsync(difficulty: Difficulty.Medium);

        using var client = CreateClient(factory, token);
        var response = await client.PostAsJsonAsync("/api/v1/tests", new
        {
            topics = new[] { TopicConstants.Dsa },
            type = QuestionType.Mcq,
            difficulty = (string?)null,
            questionCount = 5,
            timeLimitMinutes = 15,
            mode = TestMode.Normal
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<TestSummaryDto>>(JsonOptions);
        Assert.Null(body!.Data.Difficulty);
    }

    [Fact]
    public async Task CreateTest_SameConfigTwice_ProducesDifferentQuestionSets()
    {
        using var factory = new TestConfigTestWebApplicationFactory();
        var (_, token) = await factory.SeedUserAsync("student");
        for (var i = 0; i < 20; i++)
        {
            await factory.SeedQuestionAsync();
        }

        using var client = CreateClient(factory, token);
        var payload = new
        {
            topics = new[] { TopicConstants.Dsa },
            type = QuestionType.Mcq,
            difficulty = Difficulty.Easy,
            questionCount = 5,
            timeLimitMinutes = 30,
            mode = TestMode.Normal
        };

        var first = await client.PostAsJsonAsync("/api/v1/tests", payload);
        var second = await client.PostAsJsonAsync("/api/v1/tests", payload);

        var firstBody = await first.Content.ReadFromJsonAsync<ApiResponse<TestSummaryDto>>(JsonOptions);
        var secondBody = await second.Content.ReadFromJsonAsync<ApiResponse<TestSummaryDto>>(JsonOptions);

        var firstIds = (await factory.GetTestQuestionsAsync(firstBody!.Data.Id))
            .Select(tq => tq.QuestionId).OrderBy(id => id).ToArray();
        var secondIds = (await factory.GetTestQuestionsAsync(secondBody!.Data.Id))
            .Select(tq => tq.QuestionId).OrderBy(id => id).ToArray();

        Assert.NotEqual(firstIds, secondIds);
    }

    [Fact]
    public async Task CreateTest_InsufficientPool_Returns400WithAvailableCount()
    {
        using var factory = new TestConfigTestWebApplicationFactory();
        var (_, token) = await factory.SeedUserAsync("student");
        await factory.SeedQuestionAsync();
        await factory.SeedQuestionAsync();
        await factory.SeedQuestionAsync();

        using var client = CreateClient(factory, token);
        var response = await client.PostAsJsonAsync("/api/v1/tests", new
        {
            topics = new[] { TopicConstants.Dsa },
            type = QuestionType.Mcq,
            difficulty = Difficulty.Easy,
            questionCount = 5,
            timeLimitMinutes = 30,
            mode = TestMode.Normal
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.Equal(ErrorCodes.InsufficientQuestions, body.Error.Code);
        Assert.Contains("3", body.Error.Message);
    }

    [Theory]
    [InlineData(2, 30, "dsa", "mcq", "normal")]
    [InlineData(60, 30, "dsa", "mcq", "normal")]
    [InlineData(5, 200, "dsa", "mcq", "normal")]
    [InlineData(5, 2, "dsa", "mcq", "normal")]
    [InlineData(5, 30, "not-a-topic", "mcq", "normal")]
    [InlineData(5, 30, "dsa", "interview-prompt", "normal")]
    [InlineData(5, 30, "dsa", "mcq", "turbo")]
    public async Task CreateTest_InvalidConfig_Returns400ValidationError(
        int questionCount,
        int timeLimitMinutes,
        string topic,
        string type,
        string mode)
    {
        using var factory = new TestConfigTestWebApplicationFactory();
        var (_, token) = await factory.SeedUserAsync("student");

        using var client = CreateClient(factory, token);
        var response = await client.PostAsJsonAsync("/api/v1/tests", new
        {
            topics = new[] { topic },
            type,
            difficulty = Difficulty.Easy,
            questionCount,
            timeLimitMinutes,
            mode
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);
        Assert.Equal(ErrorCodes.ValidationError, body!.Error.Code);
    }

    [Fact]
    public async Task CreateTest_EmptyTopics_Returns400ValidationError()
    {
        using var factory = new TestConfigTestWebApplicationFactory();
        var (_, token) = await factory.SeedUserAsync("student");

        using var client = CreateClient(factory, token);
        var response = await client.PostAsJsonAsync("/api/v1/tests", new
        {
            topics = Array.Empty<string>(),
            type = QuestionType.Mcq,
            difficulty = Difficulty.Easy,
            questionCount = 5,
            timeLimitMinutes = 30,
            mode = TestMode.Normal
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);
        Assert.Equal(ErrorCodes.ValidationError, body!.Error.Code);
    }

    [Fact]
    public async Task GetTest_ByOwner_ReturnsConfigSummary()
    {
        using var factory = new TestConfigTestWebApplicationFactory();
        var (_, token) = await factory.SeedUserAsync("owner");
        for (var i = 0; i < 5; i++)
        {
            await factory.SeedQuestionAsync();
        }

        using var client = CreateClient(factory, token);
        var created = await client.PostAsJsonAsync("/api/v1/tests", new
        {
            topics = new[] { TopicConstants.Dsa, TopicConstants.Coding },
            type = QuestionType.Mcq,
            difficulty = (string?)null,
            questionCount = 5,
            timeLimitMinutes = 45,
            mode = TestMode.Strict
        });
        var createdBody = await created.Content.ReadFromJsonAsync<ApiResponse<TestSummaryDto>>(JsonOptions);

        var response = await client.GetAsync($"/api/v1/tests/{createdBody!.Data.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<TestSummaryDto>>(JsonOptions);
        Assert.Equal(createdBody.Data.Id, body!.Data.Id);
        Assert.Equal([TopicConstants.Dsa, TopicConstants.Coding], body.Data.Topics.ToArray());
        Assert.Equal(QuestionType.Mcq, body.Data.Type);
        Assert.Equal(5, body.Data.QuestionCount);
        Assert.Equal(45, body.Data.TimeLimitMinutes);
        Assert.Equal(TestMode.Strict, body.Data.Mode);
    }

    [Fact]
    public async Task GetTest_ByNonOwner_Returns404()
    {
        using var factory = new TestConfigTestWebApplicationFactory();
        var (_, ownerToken) = await factory.SeedUserAsync("owner");
        var (_, otherToken) = await factory.SeedUserAsync("other");
        for (var i = 0; i < 5; i++)
        {
            await factory.SeedQuestionAsync();
        }

        using var ownerClient = CreateClient(factory, ownerToken);
        var created = await ownerClient.PostAsJsonAsync("/api/v1/tests", new
        {
            topics = new[] { TopicConstants.Dsa },
            type = QuestionType.Mcq,
            difficulty = Difficulty.Easy,
            questionCount = 5,
            timeLimitMinutes = 30,
            mode = TestMode.Normal
        });
        var createdBody = await created.Content.ReadFromJsonAsync<ApiResponse<TestSummaryDto>>(JsonOptions);

        using var otherClient = CreateClient(factory, otherToken);
        var response = await otherClient.GetAsync($"/api/v1/tests/{createdBody!.Data.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);
        Assert.Equal(ErrorCodes.NotFound, body!.Error.Code);
    }

    [Fact]
    public async Task CreateTest_WithoutSessionToken_Returns401()
    {
        using var factory = new TestConfigTestWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/tests", new
        {
            topics = new[] { TopicConstants.Dsa },
            type = QuestionType.Mcq,
            difficulty = Difficulty.Easy,
            questionCount = 5,
            timeLimitMinutes = 30,
            mode = TestMode.Normal
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
