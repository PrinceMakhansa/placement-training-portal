using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using PlacementPortal.Api.Dtos;

namespace PlacementPortal.Api.Tests;

public class AdminReportsApiTests : IAsyncLifetime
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

    [Fact]
    public async Task GetReports_WithoutAdminToken_Returns401()
    {
        var response = await _client.GetAsync("/api/v1/admin/reports");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetReports_WithAdminToken_ReturnsPagedEnvelope()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/reports");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _adminToken);

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<ApiResponse<List<AdminQuestionReportDto>>>(JsonOptions);
        Assert.NotNull(body);
        Assert.Empty(body.Data);
        Assert.NotNull(body.Meta);
        Assert.Equal(0, body.Meta!.Total);
        Assert.Equal(1, body.Meta.Page);
    }

    [Fact]
    public async Task UpdateReportStatus_WithoutAdminToken_Returns401()
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/v1/admin/reports/1")
        {
            Content = JsonContent.Create(new { status = "resolved" })
        };

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
