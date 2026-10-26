using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EFCore.NamingConventions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Hubs;
using PlacementPortal.Api.Middleware;
using PlacementPortal.Api.Options;
using PlacementPortal.Api.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Connection string 'ConnectionStrings:Default' is not configured. Set the ConnectionStrings__Default environment variable or provide it in appsettings.");
}

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var message = context.ModelState
            .SelectMany(entry => entry.Value?.Errors ?? new ModelErrorCollection())
            .Select(error => error.ErrorMessage)
            .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text))
            ?? "The request body is invalid.";

        return new BadRequestObjectResult(
            new ApiErrorResponse(new ApiError(ErrorCodes.ValidationError, message)));
    };
});

builder.Services.AddDbContext<PlacementPortalDbContext>(options =>
    options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention());

builder.Services.AddOptions<AdminOptions>()
    .Bind(builder.Configuration.GetSection(AdminOptions.SectionName));

builder.Services.AddOptions<CorsOptions>()
    .Bind(builder.Configuration.GetSection(CorsOptions.SectionName));

builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName));

builder.Services.AddScoped<AdminSeeder>();
builder.Services.AddScoped<QuestionSeeder>();
builder.Services.AddScoped<ResourceSeeder>();
builder.Services.AddScoped<SessionService>();
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<QuestionService>();
builder.Services.AddScoped<TestService>();
builder.Services.AddScoped<IResourceService, ResourceService>();
builder.Services.AddScoped<IScoringService, ScoringService>();
builder.Services.AddScoped<TestAttemptService>();
builder.Services.AddScoped<StatsService>();
builder.Services.AddScoped<LeaderboardService>();
builder.Services.AddScoped<ILeaderboardNotifier, LeaderboardNotifier>();
builder.Services.AddScoped<DailyChallengeService>();
builder.Services.AddScoped<QuestionReportService>();
builder.Services.AddSignalR();
builder.Services.AddHttpClient<IPistonService, PistonService>((sp, client) =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var baseUrl = config["Piston:BaseUrl"] ?? "https://emkc.org/api/v2/piston";
    if (!baseUrl.EndsWith('/')) baseUrl += "/";
    client.BaseAddress = new Uri(baseUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
});

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

var jwtJsonSerializerOptions = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
};

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };

        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(
                    new ApiErrorResponse(new ApiError(ErrorCodes.Unauthorized, "A valid admin token is required.")),
                    jwtJsonSerializerOptions,
                    context.HttpContext.RequestAborted);
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(
                    new ApiErrorResponse(new ApiError(ErrorCodes.Forbidden, "You do not have permission to access this resource.")),
                    jwtJsonSerializerOptions,
                    context.HttpContext.RequestAborted);
            }
        };
    });

builder.Services.AddAuthorization();

var corsOptions = builder.Configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>() ?? new CorsOptions();

builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsOptions.PolicyName, policy =>
    {
        policy.WithOrigins([.. corsOptions.AllowedOrigins])
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

var statusCodeErrorJsonOptions = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
};

app.UseStatusCodePages(async statusCodeContext =>
{
    var context = statusCodeContext.HttpContext;

    if (!context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
    {
        return;
    }

    if (context.Response.HasStarted || context.Response.ContentLength.HasValue)
    {
        return;
    }

    if (context.Response.StatusCode == StatusCodes.Status404NotFound)
    {
        await context.Response.WriteAsJsonAsync(
            new ApiErrorResponse(new ApiError(ErrorCodes.NotFound, "The requested resource was not found.")),
            statusCodeErrorJsonOptions,
            "application/json",
            context.RequestAborted);
        return;
    }

    if (context.Response.StatusCode == StatusCodes.Status405MethodNotAllowed)
    {
        await context.Response.WriteAsJsonAsync(
            new ApiErrorResponse(new ApiError(ErrorCodes.MethodNotAllowed, "The HTTP method is not allowed for this resource.")),
            statusCodeErrorJsonOptions,
            "application/json",
            context.RequestAborted);
    }
});

app.UseCors(CorsOptions.PolicyName);

app.UseAuthentication();
app.UseAuthorization();

app.UseMiddleware<SessionTokenMiddleware>();

app.MapControllers();
app.MapHub<LeaderboardHub>("/hubs/leaderboard");

if (!app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<AdminSeeder>();
    await seeder.SeedAsync();

    var questionSeeder = scope.ServiceProvider.GetRequiredService<QuestionSeeder>();
    await questionSeeder.SeedAsync();

    var resourceSeeder = scope.ServiceProvider.GetRequiredService<ResourceSeeder>();
    await resourceSeeder.SeedAsync();
}

app.Run();

public partial class Program { }
