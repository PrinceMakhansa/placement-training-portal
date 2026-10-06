using System.Text.Json;
using System.Text.Json.Serialization;
using EFCore.NamingConventions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Dtos;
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

builder.Services.AddScoped<AdminSeeder>();
builder.Services.AddScoped<QuestionSeeder>();
builder.Services.AddScoped<SessionService>();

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

app.UseMiddleware<SessionTokenMiddleware>();

app.MapControllers();

if (!app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<AdminSeeder>();
    await seeder.SeedAsync();

    var questionSeeder = scope.ServiceProvider.GetRequiredService<QuestionSeeder>();
    await questionSeeder.SeedAsync();
}

app.Run();
