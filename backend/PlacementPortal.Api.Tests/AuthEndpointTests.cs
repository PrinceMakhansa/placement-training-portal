using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Dtos;

namespace PlacementPortal.Api.Tests;

[Authorize]
[ApiController]
[Route("api/v1/admin/test")]
public class TestAdminController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new ApiResponse<string>("admin-ok"));

    [Authorize(Roles = "Admin")]
    [HttpGet("role")]
    public IActionResult GetRole() => Ok(new ApiResponse<string>("admin-role-ok"));
}

public class AuthTestWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = "AuthTestDb_" + Guid.NewGuid();

    static AuthTestWebApplicationFactory()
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

            services.AddControllers().AddApplicationPart(typeof(TestAdminController).Assembly);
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

public class AuthEndpointTests : IAsyncLifetime
{
    private readonly AuthTestWebApplicationFactory _factory = new();
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        _client = _factory.CreateClient();
        await _factory.SeedAdminAsync("seededadmin", "CorrectPassword123!");
    }

    public Task DisposeAsync()
    {
        _factory.Dispose();
        _client.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Login_WithValidCredentials_Returns200WithTokenAndExpiresIn()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            username = "seededadmin",
            password = "CorrectPassword123!"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;

        Assert.True(root.TryGetProperty("data", out var dataProp));
        Assert.True(dataProp.TryGetProperty("token", out var tokenProp));
        Assert.True(dataProp.TryGetProperty("expiresIn", out var expiresInProp));

        Assert.False(string.IsNullOrWhiteSpace(tokenProp.GetString()));
        Assert.Equal(43200, expiresInProp.GetInt32()); // 12 hours * 3600
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401Unauthorized()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            username = "seededadmin",
            password = "WrongPassword!"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;

        Assert.True(root.TryGetProperty("error", out var errorProp));
        Assert.Equal(ErrorCodes.Unauthorized, errorProp.GetProperty("code").GetString());
        Assert.Equal("Invalid username or password.", errorProp.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Login_WithNonExistentUsername_Returns401Unauthorized()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            username = "nonexistent_user",
            password = "SomePassword123!"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;

        Assert.True(root.TryGetProperty("error", out var errorProp));
        Assert.Equal(ErrorCodes.Unauthorized, errorProp.GetProperty("code").GetString());
        Assert.Equal("Invalid username or password.", errorProp.GetProperty("message").GetString());
    }

    [Theory]
    [InlineData("", "password")]
    [InlineData("admin", "")]
    [InlineData("   ", "password")]
    [InlineData("admin", "   ")]
    public async Task Login_WithEmptyUsernameOrPassword_Returns400ValidationError(string username, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            username,
            password
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;

        Assert.True(root.TryGetProperty("error", out var errorProp));
        Assert.Equal(ErrorCodes.ValidationError, errorProp.GetProperty("code").GetString());
    }

    [Fact]
    public async Task AdminRoute_WithoutJwt_Returns401Unauthorized()
    {
        var response = await _client.GetAsync("/api/v1/admin/test");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;

        Assert.True(root.TryGetProperty("error", out var errorProp));
        Assert.Equal(ErrorCodes.Unauthorized, errorProp.GetProperty("code").GetString());
    }

    [Fact]
    public async Task AdminRoute_WithInvalidJwt_Returns401Unauthorized()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/test");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "invalid-jwt-token-value");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;

        Assert.True(root.TryGetProperty("error", out var errorProp));
        Assert.Equal(ErrorCodes.Unauthorized, errorProp.GetProperty("code").GetString());
    }

    [Fact]
    public async Task AdminRoute_WithValidJwt_Returns200Success()
    {
        // 1. Log in to get token
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            username = "seededadmin",
            password = "CorrectPassword123!"
        });
        loginResponse.EnsureSuccessStatusCode();

        var loginJson = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AdminLoginResponse>>();
        Assert.NotNull(loginJson?.Data?.Token);
        var token = loginJson.Data.Token;

        // 2. Call admin route with Bearer token
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/test");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);
        Assert.Equal("admin-ok", doc.RootElement.GetProperty("data").GetString());

        // 3. Call admin role route
        using var roleRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/test/role");
        roleRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var roleResponse = await _client.SendAsync(roleRequest);
        Assert.Equal(HttpStatusCode.OK, roleResponse.StatusCode);
    }

    [Fact]
    public async Task AdminRoute_WithValidJwt_DoesNotRequireSessionTokenHeader()
    {
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            username = "seededadmin",
            password = "CorrectPassword123!"
        });
        var loginJson = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AdminLoginResponse>>();
        var token = loginJson!.Data.Token;

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/test");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        // Explicitly ensure X-Session-Token is NOT present
        Assert.False(request.Headers.Contains("X-Session-Token"));

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task NonBypassedRoute_WithoutSessionToken_Returns401SessionTokenRequired()
    {
        var response = await _client.GetAsync("/api/v1/session/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);
        var root = doc.RootElement;
        Assert.Equal("A valid session token is required.", root.GetProperty("error").GetProperty("message").GetString());
    }

    [Fact]
    public void JwtTokenService_GenerateToken_ProducesExpectedClaimsAndExpiration()
    {
        var jwtOptions = new Microsoft.Extensions.Options.OptionsWrapper<PlacementPortal.Api.Options.JwtOptions>(
            new PlacementPortal.Api.Options.JwtOptions
            {
                SecretKey = "super_secret_test_key_that_is_at_least_32_bytes_long!",
                Issuer = "TestIssuer",
                Audience = "TestAudience",
                ExpirationHours = 6
            });

        var service = new PlacementPortal.Api.Services.JwtTokenService(jwtOptions);
        var admin = new AdminUser { Id = 77, Username = "admin_hero" };

        var (token, expiresIn) = service.GenerateToken(admin);

        Assert.Equal(6 * 3600, expiresIn);
        Assert.False(string.IsNullOrWhiteSpace(token));

        var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
        var validationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "TestIssuer",
            ValidateAudience = true,
            ValidAudience = "TestAudience",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
                System.Text.Encoding.UTF8.GetBytes("super_secret_test_key_that_is_at_least_32_bytes_long!")),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };

        var principal = handler.ValidateToken(token, validationParameters, out var validatedToken);
        var jwt = Assert.IsType<System.IdentityModel.Tokens.Jwt.JwtSecurityToken>(validatedToken);

        Assert.Equal("TestIssuer", jwt.Issuer);
        Assert.Contains("TestAudience", jwt.Audiences);
        Assert.Equal("77", principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value);
        Assert.Equal("admin_hero", principal.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value);
        Assert.Equal("Admin", principal.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value);
        Assert.NotNull(jwt.Claims.FirstOrDefault(c => c.Type == "jti" || c.Type == System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Jti)?.Value);
    }
}
