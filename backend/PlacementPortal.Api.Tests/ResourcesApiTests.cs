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

public class ResourcesTestWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = "ResourcesTestDb_" + Guid.NewGuid();

    static ResourcesTestWebApplicationFactory()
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

    public async Task<(User User, Guid SessionToken)> SeedUserAsync(string nickname = "teststudent")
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

    public async Task<Resource> SeedResourceAsync(
        int createdById,
        string title,
        string topic = TopicConstants.Dsa,
        ResourceFormat format = ResourceFormat.Markdown,
        string? content = "# Sample Content\nThis is a valid test resource markdown content.",
        string? url = null,
        int upvoteCount = 0,
        DateTime? createdAt = null)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlacementPortalDbContext>();

        var resource = new Resource
        {
            Title = title,
            Topic = topic,
            Format = format,
            Content = content,
            Url = url,
            CreatedById = createdById,
            UpvoteCount = upvoteCount,
            CreatedAt = createdAt ?? DateTime.UtcNow,
            UpdatedAt = createdAt ?? DateTime.UtcNow
        };

        db.Resources.Add(resource);
        await db.SaveChangesAsync();

        return resource;
    }
}

public class ResourcesApiTests : IAsyncLifetime
{
    private readonly ResourcesTestWebApplicationFactory _factory = new();
    private HttpClient _client = null!;
    private User _user = null!;
    private Guid _sessionToken;
    private string _adminToken = null!;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task InitializeAsync()
    {
        _client = _factory.CreateClient();

        var (user, sessionToken) = await _factory.SeedUserAsync("alice_student");
        _user = user;
        _sessionToken = sessionToken;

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

    private HttpRequestMessage CreateSessionRequest(HttpMethod method, string uri, object? body = null, Guid? token = null)
    {
        var request = new HttpRequestMessage(method, uri);
        var currentToken = token ?? _sessionToken;
        if (currentToken != Guid.Empty)
        {
            request.Headers.Add("X-Session-Token", currentToken.ToString());
        }

        if (body != null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }

    private HttpRequestMessage CreateAdminRequest(HttpMethod method, string uri, object? body = null, string? jwt = null)
    {
        var request = new HttpRequestMessage(method, uri);
        var token = jwt ?? _adminToken;
        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        if (body != null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }

    [Fact]
    public async Task SessionToken_MissingToken_Returns401Unauthorized()
    {
        // 1. GET /api/v1/resources without header
        var getReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/resources");
        var getRes = await _client.SendAsync(getReq);
        Assert.Equal(HttpStatusCode.Unauthorized, getRes.StatusCode);
        var getErr = await getRes.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);
        Assert.Equal(ErrorCodes.Unauthorized, getErr!.Error.Code);

        // 2. POST /api/v1/resources without header
        var postReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/resources")
        {
            Content = JsonContent.Create(new CreateResourceRequest("Title", TopicConstants.Dsa, "markdown", "Sample content line."))
        };
        var postRes = await _client.SendAsync(postReq);
        Assert.Equal(HttpStatusCode.Unauthorized, postRes.StatusCode);

        // 3. GET /api/v1/me/bookmarks without header
        var bookmarksReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me/bookmarks");
        var bookmarksRes = await _client.SendAsync(bookmarksReq);
        Assert.Equal(HttpStatusCode.Unauthorized, bookmarksRes.StatusCode);
    }

    [Fact]
    public async Task GetResources_WithFiltersSortingSearchAndPagination()
    {
        var now = DateTime.UtcNow;

        var r1 = await _factory.SeedResourceAsync(_user.Id, "Advanced Graph Algorithms", TopicConstants.Dsa, ResourceFormat.Markdown, "# Graph Algorithms", null, 25, now.AddHours(-3));
        var r2 = await _factory.SeedResourceAsync(_user.Id, "Database Indexing Deep Dive", TopicConstants.Dbms, ResourceFormat.Link, null, "https://example.com/db-index", 15, now.AddHours(-2));
        var r3 = await _factory.SeedResourceAsync(_user.Id, "Operating System Concurrency Guide", TopicConstants.Os, ResourceFormat.Markdown, "# OS Concurrency", null, 5, now.AddHours(-1));
        var r4 = await _factory.SeedResourceAsync(_user.Id, "DSA Binary Trees Basics", TopicConstants.Dsa, ResourceFormat.Markdown, "# Binary Trees", null, 0, now);

        // 1. Default listing -> sorted by upvotes desc (r1: 25, r2: 15, r3: 5, r4: 0)
        var defaultReq = CreateSessionRequest(HttpMethod.Get, "/api/v1/resources");
        var defaultRes = await _client.SendAsync(defaultReq);
        Assert.Equal(HttpStatusCode.OK, defaultRes.StatusCode);
        var defaultData = await defaultRes.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<ResourceSummaryDto>>>(JsonOptions);
        Assert.NotNull(defaultData);
        Assert.Equal(4, defaultData.Meta!.Total);
        Assert.Equal(r1.Id, defaultData.Data[0].Id);
        Assert.Equal(r2.Id, defaultData.Data[1].Id);
        Assert.Equal(r3.Id, defaultData.Data[2].Id);
        Assert.Equal(r4.Id, defaultData.Data[3].Id);

        // 2. Filter by topic=dsa
        var topicReq = CreateSessionRequest(HttpMethod.Get, $"/api/v1/resources?topic={TopicConstants.Dsa}");
        var topicRes = await _client.SendAsync(topicReq);
        Assert.Equal(HttpStatusCode.OK, topicRes.StatusCode);
        var topicData = await topicRes.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<ResourceSummaryDto>>>(JsonOptions);
        Assert.NotNull(topicData);
        Assert.Equal(2, topicData.Meta!.Total);
        Assert.All(topicData.Data, item => Assert.Equal(TopicConstants.Dsa, item.Topic));

        // 3. Filter by format=link
        var formatReq = CreateSessionRequest(HttpMethod.Get, "/api/v1/resources?format=link");
        var formatRes = await _client.SendAsync(formatReq);
        Assert.Equal(HttpStatusCode.OK, formatRes.StatusCode);
        var formatData = await formatRes.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<ResourceSummaryDto>>>(JsonOptions);
        Assert.NotNull(formatData);
        Assert.Single(formatData.Data);
        Assert.Equal("link", formatData.Data[0].Format);
        Assert.Equal(r2.Id, formatData.Data[0].Id);

        // 4. Search q=concurrency
        var searchReq = CreateSessionRequest(HttpMethod.Get, "/api/v1/resources?q=concurrency");
        var searchRes = await _client.SendAsync(searchReq);
        Assert.Equal(HttpStatusCode.OK, searchRes.StatusCode);
        var searchData = await searchRes.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<ResourceSummaryDto>>>(JsonOptions);
        Assert.NotNull(searchData);
        Assert.Single(searchData.Data);
        Assert.Equal(r3.Id, searchData.Data[0].Id);

        // 5. Sort sort=newest
        var newestReq = CreateSessionRequest(HttpMethod.Get, "/api/v1/resources?sort=newest");
        var newestRes = await _client.SendAsync(newestReq);
        Assert.Equal(HttpStatusCode.OK, newestRes.StatusCode);
        var newestData = await newestRes.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<ResourceSummaryDto>>>(JsonOptions);
        Assert.NotNull(newestData);
        Assert.Equal(r4.Id, newestData.Data[0].Id);
        Assert.Equal(r3.Id, newestData.Data[1].Id);

        // 6. Pagination page=2, pageSize=2
        var pagedReq = CreateSessionRequest(HttpMethod.Get, "/api/v1/resources?page=2&pageSize=2");
        var pagedRes = await _client.SendAsync(pagedReq);
        Assert.Equal(HttpStatusCode.OK, pagedRes.StatusCode);
        var pagedData = await pagedRes.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<ResourceSummaryDto>>>(JsonOptions);
        Assert.NotNull(pagedData);
        Assert.Equal(4, pagedData.Meta!.Total);
        Assert.Equal(2, pagedData.Meta.Page);
        Assert.Equal(2, pagedData.Meta.PageSize);
        Assert.Equal(2, pagedData.Data.Count);
        Assert.Equal(r3.Id, pagedData.Data[0].Id);
        Assert.Equal(r4.Id, pagedData.Data[1].Id);
    }

    [Fact]
    public async Task CreateResource_MarkdownAndLink_Returns201Created()
    {
        // 1. Create markdown resource
        var markdownRequest = new CreateResourceRequest(
            Title: "Dynamic Programming Cheat Sheet",
            Topic: TopicConstants.Dsa,
            Format: "markdown",
            Content: "# Dynamic Programming\n1. Subproblems\n2. Memoization table\n3. Optimal substructure."
        );
        var mdReq = CreateSessionRequest(HttpMethod.Post, "/api/v1/resources", markdownRequest);
        var mdRes = await _client.SendAsync(mdReq);
        Assert.Equal(HttpStatusCode.Created, mdRes.StatusCode);

        var mdResult = await mdRes.Content.ReadFromJsonAsync<ApiResponse<ResourceSummaryDto>>(JsonOptions);
        Assert.NotNull(mdResult);
        Assert.True(mdResult.Data.Id > 0);
        Assert.Equal("Dynamic Programming Cheat Sheet", mdResult.Data.Title);
        Assert.Equal(TopicConstants.Dsa, mdResult.Data.Topic);
        Assert.Equal("markdown", mdResult.Data.Format);
        Assert.Equal(_user.Nickname, mdResult.Data.AuthorNickname);
        Assert.Equal(0, mdResult.Data.UpvoteCount);

        // 2. Create link resource
        var linkRequest = new CreateResourceRequest(
            Title: "System Design Primer",
            Topic: TopicConstants.SystemDesign,
            Format: "link",
            Url: "https://github.com/donnemartin/system-design-primer"
        );
        var linkReq = CreateSessionRequest(HttpMethod.Post, "/api/v1/resources", linkRequest);
        var linkRes = await _client.SendAsync(linkReq);
        Assert.Equal(HttpStatusCode.Created, linkRes.StatusCode);

        var linkResult = await linkRes.Content.ReadFromJsonAsync<ApiResponse<ResourceSummaryDto>>(JsonOptions);
        Assert.NotNull(linkResult);
        Assert.True(linkResult.Data.Id > 0);
        Assert.Equal("System Design Primer", linkResult.Data.Title);
        Assert.Equal("link", linkResult.Data.Format);
        Assert.Equal("https://github.com/donnemartin/system-design-primer", linkResult.Data.Url);
    }

    [Fact]
    public async Task CreateResource_ValidationFailures_Returns400BadRequest()
    {
        // Missing title
        var req1 = CreateSessionRequest(HttpMethod.Post, "/api/v1/resources", new CreateResourceRequest("", TopicConstants.Dsa, "markdown", "# Content test here"));
        var res1 = await _client.SendAsync(req1);
        Assert.Equal(HttpStatusCode.BadRequest, res1.StatusCode);

        // Invalid topic
        var req2 = CreateSessionRequest(HttpMethod.Post, "/api/v1/resources", new CreateResourceRequest("Valid Title", "invalid_topic", "markdown", "# Content test here"));
        var res2 = await _client.SendAsync(req2);
        Assert.Equal(HttpStatusCode.BadRequest, res2.StatusCode);

        // Invalid format
        var req3 = CreateSessionRequest(HttpMethod.Post, "/api/v1/resources", new CreateResourceRequest("Valid Title", TopicConstants.Dsa, "video", "# Content test here"));
        var res3 = await _client.SendAsync(req3);
        Assert.Equal(HttpStatusCode.BadRequest, res3.StatusCode);

        // Markdown with short content (< 10 chars)
        var req4 = CreateSessionRequest(HttpMethod.Post, "/api/v1/resources", new CreateResourceRequest("Valid Title", TopicConstants.Dsa, "markdown", "short"));
        var res4 = await _client.SendAsync(req4);
        Assert.Equal(HttpStatusCode.BadRequest, res4.StatusCode);

        // Link with empty url
        var req5 = CreateSessionRequest(HttpMethod.Post, "/api/v1/resources", new CreateResourceRequest("Valid Title", TopicConstants.Dsa, "link", Url: ""));
        var res5 = await _client.SendAsync(req5);
        Assert.Equal(HttpStatusCode.BadRequest, res5.StatusCode);

        // Link with malformed url
        var req6 = CreateSessionRequest(HttpMethod.Post, "/api/v1/resources", new CreateResourceRequest("Valid Title", TopicConstants.Dsa, "link", Url: "not_a_valid_url"));
        var res6 = await _client.SendAsync(req6);
        Assert.Equal(HttpStatusCode.BadRequest, res6.StatusCode);
    }

    [Fact]
    public async Task GetResourceById_ExistingAndMissing_Returns200And404()
    {
        var resource = await _factory.SeedResourceAsync(
            _user.Id,
            "Computer Networks Cheatsheet",
            TopicConstants.Cn,
            ResourceFormat.Markdown,
            "# OSI & TCP/IP\nPhysical, Data Link, Network, Transport..."
        );

        // 1. Existing resource
        var getReq = CreateSessionRequest(HttpMethod.Get, $"/api/v1/resources/{resource.Id}");
        var getRes = await _client.SendAsync(getReq);
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);

        var result = await getRes.Content.ReadFromJsonAsync<ApiResponse<ResourceDetailDto>>(JsonOptions);
        Assert.NotNull(result);
        Assert.Equal(resource.Id, result.Data.Id);
        Assert.Equal("Computer Networks Cheatsheet", result.Data.Title);
        Assert.Equal(TopicConstants.Cn, result.Data.Topic);
        Assert.Equal("markdown", result.Data.Format);
        Assert.Contains("OSI & TCP/IP", result.Data.Content!);
        Assert.Equal(_user.Nickname, result.Data.AuthorNickname);
        Assert.False(result.Data.IsBookmarked);
        Assert.Null(result.Data.MyVote);
        Assert.Null(result.Data.MyPercentRead);

        // 2. Non-existent resource
        var notFoundReq = CreateSessionRequest(HttpMethod.Get, "/api/v1/resources/99999");
        var notFoundRes = await _client.SendAsync(notFoundReq);
        Assert.Equal(HttpStatusCode.NotFound, notFoundRes.StatusCode);
        var err = await notFoundRes.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);
        Assert.Equal(ErrorCodes.NotFound, err!.Error.Code);
    }

    [Fact]
    public async Task Vote_FullCycle_ToggleAndRecalculation()
    {
        var (user2, user2Token) = await _factory.SeedUserAsync("bob_student");
        var resource = await _factory.SeedResourceAsync(_user.Id, "Voting Target Resource");

        // 1. User1 upvotes (+1)
        var upvoteReq = CreateSessionRequest(HttpMethod.Put, $"/api/v1/resources/{resource.Id}/vote", new VoteRequest(1));
        var upvoteRes = await _client.SendAsync(upvoteReq);
        Assert.Equal(HttpStatusCode.OK, upvoteRes.StatusCode);
        var upvoteResult = await upvoteRes.Content.ReadFromJsonAsync<ApiResponse<VoteResultDto>>(JsonOptions);
        Assert.NotNull(upvoteResult);
        Assert.Equal(1, upvoteResult.Data.UpvoteCount);
        Assert.Equal((short)1, upvoteResult.Data.MyVote);

        // 2. User1 upvotes (+1) again -> toggles off!
        var toggleReq = CreateSessionRequest(HttpMethod.Put, $"/api/v1/resources/{resource.Id}/vote", new VoteRequest(1));
        var toggleRes = await _client.SendAsync(toggleReq);
        Assert.Equal(HttpStatusCode.OK, toggleRes.StatusCode);
        var toggleResult = await toggleRes.Content.ReadFromJsonAsync<ApiResponse<VoteResultDto>>(JsonOptions);
        Assert.NotNull(toggleResult);
        Assert.Equal(0, toggleResult.Data.UpvoteCount);
        Assert.Null(toggleResult.Data.MyVote);

        // 3. User1 downvotes (-1)
        var downvoteReq = CreateSessionRequest(HttpMethod.Put, $"/api/v1/resources/{resource.Id}/vote", new VoteRequest(-1));
        var downvoteRes = await _client.SendAsync(downvoteReq);
        Assert.Equal(HttpStatusCode.OK, downvoteRes.StatusCode);
        var downvoteResult = await downvoteRes.Content.ReadFromJsonAsync<ApiResponse<VoteResultDto>>(JsonOptions);
        Assert.NotNull(downvoteResult);
        Assert.Equal(-1, downvoteResult.Data.UpvoteCount);
        Assert.Equal((short)-1, downvoteResult.Data.MyVote);

        // 4. User2 upvotes (+1) -> sum becomes 0 (-1 from User1 + 1 from User2)
        var user2UpvoteReq = CreateSessionRequest(HttpMethod.Put, $"/api/v1/resources/{resource.Id}/vote", new VoteRequest(1), user2Token);
        var user2UpvoteRes = await _client.SendAsync(user2UpvoteReq);
        Assert.Equal(HttpStatusCode.OK, user2UpvoteRes.StatusCode);
        var user2Result = await user2UpvoteRes.Content.ReadFromJsonAsync<ApiResponse<VoteResultDto>>(JsonOptions);
        Assert.NotNull(user2Result);
        Assert.Equal(0, user2Result.Data.UpvoteCount);
        Assert.Equal((short)1, user2Result.Data.MyVote);

        // 5. User2 deletes vote explicitly -> sum returns to -1
        var user2DeleteVoteReq = CreateSessionRequest(HttpMethod.Delete, $"/api/v1/resources/{resource.Id}/vote", null, user2Token);
        var user2DeleteVoteRes = await _client.SendAsync(user2DeleteVoteReq);
        Assert.Equal(HttpStatusCode.OK, user2DeleteVoteRes.StatusCode);
        var user2DeleteResult = await user2DeleteVoteRes.Content.ReadFromJsonAsync<ApiResponse<VoteResultDto>>(JsonOptions);
        Assert.NotNull(user2DeleteResult);
        Assert.Equal(-1, user2DeleteResult.Data.UpvoteCount);
        Assert.Null(user2DeleteResult.Data.MyVote);

        // 6. Invalid vote value (0) -> 400
        var invalidVoteReq = CreateSessionRequest(HttpMethod.Put, $"/api/v1/resources/{resource.Id}/vote", new VoteRequest(0));
        var invalidVoteRes = await _client.SendAsync(invalidVoteReq);
        Assert.Equal(HttpStatusCode.BadRequest, invalidVoteRes.StatusCode);

        // 7. Vote on missing resource -> 404
        var missingVoteReq = CreateSessionRequest(HttpMethod.Put, "/api/v1/resources/99999/vote", new VoteRequest(1));
        var missingVoteRes = await _client.SendAsync(missingVoteReq);
        Assert.Equal(HttpStatusCode.NotFound, missingVoteRes.StatusCode);

        // 8. Delete vote on missing resource -> 404
        var missingDeleteVoteReq = CreateSessionRequest(HttpMethod.Delete, "/api/v1/resources/99999/vote");
        var missingDeleteVoteRes = await _client.SendAsync(missingDeleteVoteReq);
        Assert.Equal(HttpStatusCode.NotFound, missingDeleteVoteRes.StatusCode);
    }

    [Fact]
    public async Task Bookmark_FullCycleAndGetMyBookmarks()
    {
        var resource1 = await _factory.SeedResourceAsync(_user.Id, "Bookmark Target Resource 1");
        var resource2 = await _factory.SeedResourceAsync(_user.Id, "Bookmark Target Resource 2");

        // 1. Initial bookmarks list is empty
        var initialListReq = CreateSessionRequest(HttpMethod.Get, "/api/v1/me/bookmarks");
        var initialListRes = await _client.SendAsync(initialListReq);
        Assert.Equal(HttpStatusCode.OK, initialListRes.StatusCode);
        var initialListData = await initialListRes.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<ResourceSummaryDto>>>(JsonOptions);
        Assert.NotNull(initialListData);
        Assert.Equal(0, initialListData.Meta!.Total);
        Assert.Empty(initialListData.Data);

        // 2. Add bookmark for resource 1 -> 204
        var addBookmarkReq = CreateSessionRequest(HttpMethod.Post, $"/api/v1/resources/{resource1.Id}/bookmark");
        var addBookmarkRes = await _client.SendAsync(addBookmarkReq);
        Assert.Equal(HttpStatusCode.NoContent, addBookmarkRes.StatusCode);

        // 3. Repeat bookmark (idempotent) -> 204
        var repeatBookmarkReq = CreateSessionRequest(HttpMethod.Post, $"/api/v1/resources/{resource1.Id}/bookmark");
        var repeatBookmarkRes = await _client.SendAsync(repeatBookmarkReq);
        Assert.Equal(HttpStatusCode.NoContent, repeatBookmarkRes.StatusCode);

        // 4. Verify detail endpoint shows isBookmarked == true
        var detailReq = CreateSessionRequest(HttpMethod.Get, $"/api/v1/resources/{resource1.Id}");
        var detailRes = await _client.SendAsync(detailReq);
        Assert.Equal(HttpStatusCode.OK, detailRes.StatusCode);
        var detailData = await detailRes.Content.ReadFromJsonAsync<ApiResponse<ResourceDetailDto>>(JsonOptions);
        Assert.True(detailData!.Data.IsBookmarked);

        // 5. Verify bookmarks list contains resource 1
        var listReq = CreateSessionRequest(HttpMethod.Get, "/api/v1/me/bookmarks");
        var listRes = await _client.SendAsync(listReq);
        Assert.Equal(HttpStatusCode.OK, listRes.StatusCode);
        var listData = await listRes.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<ResourceSummaryDto>>>(JsonOptions);
        Assert.NotNull(listData);
        Assert.Equal(1, listData.Meta!.Total);
        Assert.Single(listData.Data);
        Assert.Equal(resource1.Id, listData.Data[0].Id);
        Assert.True(listData.Data[0].IsBookmarked);

        // 6. Delete bookmark -> 204
        var delBookmarkReq = CreateSessionRequest(HttpMethod.Delete, $"/api/v1/resources/{resource1.Id}/bookmark");
        var delBookmarkRes = await _client.SendAsync(delBookmarkReq);
        Assert.Equal(HttpStatusCode.NoContent, delBookmarkRes.StatusCode);

        // 7. Repeat delete bookmark (idempotent) -> 204
        var repeatDelReq = CreateSessionRequest(HttpMethod.Delete, $"/api/v1/resources/{resource1.Id}/bookmark");
        var repeatDelRes = await _client.SendAsync(repeatDelReq);
        Assert.Equal(HttpStatusCode.NoContent, repeatDelRes.StatusCode);

        // 8. Bookmarks list is now empty again
        var emptyListReq = CreateSessionRequest(HttpMethod.Get, "/api/v1/me/bookmarks");
        var emptyListRes = await _client.SendAsync(emptyListReq);
        Assert.Equal(HttpStatusCode.OK, emptyListRes.StatusCode);
        var emptyListData = await emptyListRes.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<ResourceSummaryDto>>>(JsonOptions);
        Assert.NotNull(emptyListData);
        Assert.Equal(0, emptyListData.Meta!.Total);
        Assert.Empty(emptyListData.Data);

        // 9. Bookmark non-existent resource -> 404
        var missingPostBookmarkReq = CreateSessionRequest(HttpMethod.Post, "/api/v1/resources/99999/bookmark");
        var missingPostBookmarkRes = await _client.SendAsync(missingPostBookmarkReq);
        Assert.Equal(HttpStatusCode.NotFound, missingPostBookmarkRes.StatusCode);

        // 10. Delete bookmark non-existent resource -> 404
        var missingDelBookmarkReq = CreateSessionRequest(HttpMethod.Delete, "/api/v1/resources/99999/bookmark");
        var missingDelBookmarkRes = await _client.SendAsync(missingDelBookmarkReq);
        Assert.Equal(HttpStatusCode.NotFound, missingDelBookmarkRes.StatusCode);
    }

    [Fact]
    public async Task Progress_UpdateAndValidation()
    {
        var resource = await _factory.SeedResourceAsync(_user.Id, "Progress Target Resource");

        // 1. Valid update to 45% -> 204 NoContent
        var req1 = CreateSessionRequest(HttpMethod.Put, $"/api/v1/resources/{resource.Id}/progress", new UpdateReadingProgressRequest(45));
        var res1 = await _client.SendAsync(req1);
        Assert.Equal(HttpStatusCode.NoContent, res1.StatusCode);

        // Verify detail shows 45%
        var detailReq1 = CreateSessionRequest(HttpMethod.Get, $"/api/v1/resources/{resource.Id}");
        var detailRes1 = await _client.SendAsync(detailReq1);
        var detailData1 = await detailRes1.Content.ReadFromJsonAsync<ApiResponse<ResourceDetailDto>>(JsonOptions);
        Assert.Equal(45, detailData1!.Data.MyPercentRead);

        // 2. Valid update to 100% -> 204 NoContent
        var req2 = CreateSessionRequest(HttpMethod.Put, $"/api/v1/resources/{resource.Id}/progress", new UpdateReadingProgressRequest(100));
        var res2 = await _client.SendAsync(req2);
        Assert.Equal(HttpStatusCode.NoContent, res2.StatusCode);

        var detailReq2 = CreateSessionRequest(HttpMethod.Get, $"/api/v1/resources/{resource.Id}");
        var detailRes2 = await _client.SendAsync(detailReq2);
        var detailData2 = await detailRes2.Content.ReadFromJsonAsync<ApiResponse<ResourceDetailDto>>(JsonOptions);
        Assert.Equal(100, detailData2!.Data.MyPercentRead);

        // 3. Invalid negative percentRead -> 400 BadRequest
        var invalidReqNeg = CreateSessionRequest(HttpMethod.Put, $"/api/v1/resources/{resource.Id}/progress", new UpdateReadingProgressRequest(-1));
        var invalidResNeg = await _client.SendAsync(invalidReqNeg);
        Assert.Equal(HttpStatusCode.BadRequest, invalidResNeg.StatusCode);

        // 4. Invalid > 100 percentRead -> 400 BadRequest
        var invalidReqOver = CreateSessionRequest(HttpMethod.Put, $"/api/v1/resources/{resource.Id}/progress", new UpdateReadingProgressRequest(101));
        var invalidResOver = await _client.SendAsync(invalidReqOver);
        Assert.Equal(HttpStatusCode.BadRequest, invalidResOver.StatusCode);

        // 5. Update on non-existent resource -> 404 NotFound
        var missingReq = CreateSessionRequest(HttpMethod.Put, "/api/v1/resources/99999/progress", new UpdateReadingProgressRequest(50));
        var missingRes = await _client.SendAsync(missingReq);
        Assert.Equal(HttpStatusCode.NotFound, missingRes.StatusCode);
    }

    [Fact]
    public async Task AdminDelete_AuthenticationAuthorizationAndCascade()
    {
        var resource = await _factory.SeedResourceAsync(_user.Id, "Resource to be deleted by admin");

        // 1. DELETE without Auth header -> 401 Unauthorized
        var unauthReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/admin/resources/{resource.Id}");
        var unauthRes = await _client.SendAsync(unauthReq);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthRes.StatusCode);

        // 2. DELETE with invalid Bearer token -> 401 Unauthorized
        var invalidJwtReq = CreateAdminRequest(HttpMethod.Delete, $"/api/v1/admin/resources/{resource.Id}", null, "invalid.jwt.token");
        var invalidJwtRes = await _client.SendAsync(invalidJwtReq);
        Assert.Equal(HttpStatusCode.Unauthorized, invalidJwtRes.StatusCode);

        // 3. DELETE with valid Admin JWT -> 204 NoContent
        var deleteReq = CreateAdminRequest(HttpMethod.Delete, $"/api/v1/admin/resources/{resource.Id}");
        var deleteRes = await _client.SendAsync(deleteReq);
        Assert.Equal(HttpStatusCode.NoContent, deleteRes.StatusCode);

        // 4. Verify resource is gone from student endpoint -> 404
        var getReq = CreateSessionRequest(HttpMethod.Get, $"/api/v1/resources/{resource.Id}");
        var getRes = await _client.SendAsync(getReq);
        Assert.Equal(HttpStatusCode.NotFound, getRes.StatusCode);

        // 5. Deleting already deleted resource -> 404
        var deleteAgainReq = CreateAdminRequest(HttpMethod.Delete, $"/api/v1/admin/resources/{resource.Id}");
        var deleteAgainRes = await _client.SendAsync(deleteAgainReq);
        Assert.Equal(HttpStatusCode.NotFound, deleteAgainRes.StatusCode);
    }
}
