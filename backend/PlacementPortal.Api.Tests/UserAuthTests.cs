using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Dtos.Auth;
using PlacementPortal.Api.Dtos.Session;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Tests;

[ApiController]
[Route("api/v1/test/guarded")]
public class TestGuardedController : ControllerBase
{
    [HttpGet]
    [RequireRegisteredUser]
    public IActionResult MemberOnly() => Ok(new ApiResponse<string>("members-only-content"));
}

public class UserAuthTestWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = "UserAuthTestDb_" + Guid.NewGuid();

    static UserAuthTestWebApplicationFactory()
    {
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", "Host=localhost;Database=test;Username=postgres;Password=postgres");
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((context, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = "Host=localhost;Database=test;Username=postgres;Password=postgres",
                ["Admin:Username"] = "testadmin",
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

            services.AddControllers().AddApplicationPart(typeof(TestGuardedController).Assembly);
        });
    }
}

public class UserAuthTests : IClassFixture<UserAuthTestWebApplicationFactory>
{
    private readonly UserAuthTestWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public UserAuthTests(UserAuthTestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private static PlacementPortalDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<PlacementPortalDbContext>()
            .UseInMemoryDatabase("UserAuthUnit_" + Guid.NewGuid())
            .Options;

        return new PlacementPortalDbContext(options);
    }

    [Fact]
    public void RandomNicknameGenerator_GeneratesValidFormat()
    {
        var nickname = RandomNicknameGenerator.Generate();

        Assert.NotNull(nickname);
        Assert.Matches(@"^[A-Za-z]+_[0-9]{2}\z", nickname);
        Assert.True(NicknameValidator.IsValid(nickname));
    }

    [Fact]
    public async Task RegisterAsync_CreatesPermanentUserWithHashedPassword()
    {
        using var db = CreateInMemoryDbContext();
        var service = new UserAuthService(db, NullLogger<UserAuthService>.Instance);

        var response = await service.RegisterAsync(new UserRegisterRequest("student_john", "SecurePass123", "john@example.com"), CancellationToken.None);

        Assert.Equal("student_john", response.Nickname);
        Assert.False(response.IsGuest);

        var saved = await db.Users.FirstOrDefaultAsync(u => u.Id == response.Id);
        Assert.NotNull(saved);
        Assert.False(saved.IsGuest);
        Assert.NotNull(saved.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("SecurePass123", saved.PasswordHash));
        Assert.Equal("john@example.com", saved.Email);
    }

    [Fact]
    public async Task RegisterAsync_ThrowsConflict_WhenUsernameTaken()
    {
        using var db = CreateInMemoryDbContext();
        var service = new UserAuthService(db, NullLogger<UserAuthService>.Instance);

        await service.RegisterAsync(new UserRegisterRequest("alice_dev", "Secret123"), CancellationToken.None);

        var exception = await Assert.ThrowsAsync<ApiException>(() =>
            service.RegisterAsync(new UserRegisterRequest("ALICE_DEV", "AnotherPass1"), CancellationToken.None));

        Assert.Equal(ErrorCodes.UsernameTaken, exception.Code);
        Assert.Equal(StatusCodes.Status409Conflict, exception.StatusCode);
    }

    [Fact]
    public async Task LoginAsync_SucceedsWithValidCredentials()
    {
        using var db = CreateInMemoryDbContext();
        var service = new UserAuthService(db, NullLogger<UserAuthService>.Instance);

        await service.RegisterAsync(new UserRegisterRequest("bob_coder", "MyPassword1"), CancellationToken.None);

        var response = await service.LoginAsync(new UserLoginRequest("BOB_CODER", "MyPassword1"), CancellationToken.None);

        Assert.Equal("bob_coder", response.Nickname);
        Assert.False(response.IsGuest);
    }

    [Fact]
    public async Task LoginAsync_FailsWithInvalidPassword()
    {
        using var db = CreateInMemoryDbContext();
        var service = new UserAuthService(db, NullLogger<UserAuthService>.Instance);

        await service.RegisterAsync(new UserRegisterRequest("charlie_test", "ValidPass1"), CancellationToken.None);

        var exception = await Assert.ThrowsAsync<ApiException>(() =>
            service.LoginAsync(new UserLoginRequest("charlie_test", "WrongPass"), CancellationToken.None));

        Assert.Equal(ErrorCodes.Unauthorized, exception.Code);
        Assert.Equal(StatusCodes.Status401Unauthorized, exception.StatusCode);
    }

    [Fact]
    public async Task UpgradeAsync_UpgradesGuestInPlacePreservingId()
    {
        using var db = CreateInMemoryDbContext();
        var service = new UserAuthService(db, NullLogger<UserAuthService>.Instance);

        var guest = new User
        {
            Nickname = "SpeedyFalcon_12",
            SessionToken = Guid.NewGuid(),
            IsGuest = true,
            CreatedAt = DateTime.UtcNow
        };
        db.Users.Add(guest);
        await db.SaveChangesAsync();

        var upgraded = await service.UpgradeAsync(guest, new UserUpgradeRequest("falcon_permanent", "NewSecret1", "falcon@test.com"), CancellationToken.None);

        Assert.Equal(guest.Id, upgraded.Id);
        Assert.Equal("falcon_permanent", upgraded.Nickname);
        Assert.False(upgraded.IsGuest);

        var inDb = await db.Users.FindAsync(guest.Id);
        Assert.NotNull(inDb);
        Assert.False(inDb.IsGuest);
        Assert.Equal("falcon_permanent", inDb.Nickname);
        Assert.True(BCrypt.Net.BCrypt.Verify("NewSecret1", inDb.PasswordHash));
        Assert.Equal("falcon@test.com", inDb.Email);
    }

    [Fact]
    public async Task SessionService_CreateGuestAsync_GeneratesRandomNicknameWhenEmpty()
    {
        using var db = CreateInMemoryDbContext();
        var service = new SessionService(db, NullLogger<SessionService>.Instance);

        var guest = await service.CreateGuestAsync(null, CancellationToken.None);

        Assert.True(guest.IsGuest);
        Assert.NotEmpty(guest.Nickname);
        Assert.True(NicknameValidator.IsValid(guest.Nickname));
    }

    [Fact]
    public async Task Api_GuestEndpoint_GeneratesGuestSession()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/session/guest", new { });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var content = await response.Content.ReadFromJsonAsync<ApiResponse<SessionUserResponse>>(JsonOptions);
        Assert.NotNull(content?.Data);
        Assert.True(content.Data.IsGuest);
        Assert.NotEmpty(content.Data.Nickname);
        Assert.NotEqual(Guid.Empty, content.Data.Token);
    }

    [Fact]
    public async Task Api_RegisterLoginAndMe_WorksEndToEnd()
    {
        var username = "reg_test_" + Guid.NewGuid().ToString("N")[..8];
        var regResponse = await _client.PostAsJsonAsync("/api/v1/auth/user/register", new UserRegisterRequest(username, "Password123!"));

        Assert.Equal(HttpStatusCode.Created, regResponse.StatusCode);
        var regData = await regResponse.Content.ReadFromJsonAsync<ApiResponse<SessionUserResponse>>(JsonOptions);
        Assert.NotNull(regData?.Data);
        Assert.False(regData.Data.IsGuest);

        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/user/login", new UserLoginRequest(username, "Password123!"));
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var loginData = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<SessionUserResponse>>(JsonOptions);
        Assert.NotNull(loginData?.Data);
        Assert.False(loginData.Data.IsGuest);

        var req = new HttpRequestMessage(HttpMethod.Get, "/api/v1/session/me");
        req.Headers.Add("X-Session-Token", loginData.Data.Token.ToString());
        var meResponse = await _client.SendAsync(req);

        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var meData = await meResponse.Content.ReadFromJsonAsync<ApiResponse<SessionMeResponse>>(JsonOptions);
        Assert.NotNull(meData?.Data);
        Assert.False(meData.Data.IsGuest);
        Assert.Equal(username, meData.Data.Nickname);
    }

    [Fact]
    public async Task Api_UpgradeGuest_PreservesUserIdAndGrantsAccess()
    {
        // 1. Create a guest session
        var guestRes = await _client.PostAsJsonAsync("/api/v1/session/guest", new { });
        var guestData = (await guestRes.Content.ReadFromJsonAsync<ApiResponse<SessionUserResponse>>(JsonOptions))!.Data;

        // 2. Guest calls guarded endpoint -> 403 Forbidden with GUEST_ACCESS_RESTRICTED
        var guardReq1 = new HttpRequestMessage(HttpMethod.Get, "/api/v1/test/guarded");
        guardReq1.Headers.Add("X-Session-Token", guestData.Token.ToString());
        var guardRes1 = await _client.SendAsync(guardReq1);
        Assert.Equal(HttpStatusCode.Forbidden, guardRes1.StatusCode);
        var err1 = await guardRes1.Content.ReadFromJsonAsync<ApiErrorResponse>(JsonOptions);
        Assert.Equal(ErrorCodes.GuestAccessRestricted, err1?.Error.Code);

        // 3. Upgrade guest
        var upgradeUsername = "upg_" + Guid.NewGuid().ToString("N")[..8];
        var upgReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/user/upgrade")
        {
            Content = JsonContent.Create(new UserUpgradeRequest(upgradeUsername, "UpgradePass1!"))
        };
        upgReq.Headers.Add("X-Session-Token", guestData.Token.ToString());
        var upgRes = await _client.SendAsync(upgReq);
        Assert.Equal(HttpStatusCode.OK, upgRes.StatusCode);
        var upgData = (await upgRes.Content.ReadFromJsonAsync<ApiResponse<SessionUserResponse>>(JsonOptions))!.Data;

        Assert.Equal(guestData.Id, upgData.Id);
        Assert.False(upgData.IsGuest);
        Assert.Equal(upgradeUsername, upgData.Nickname);

        // 4. Guarded endpoint now succeeds with same token
        var guardReq2 = new HttpRequestMessage(HttpMethod.Get, "/api/v1/test/guarded");
        guardReq2.Headers.Add("X-Session-Token", guestData.Token.ToString());
        var guardRes2 = await _client.SendAsync(guardReq2);
        Assert.Equal(HttpStatusCode.OK, guardRes2.StatusCode);
    }
}
