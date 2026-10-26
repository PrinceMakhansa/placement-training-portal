using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Dtos;

namespace PlacementPortal.Api.Middleware;

public sealed class SessionTokenMiddleware(RequestDelegate next, ILogger<SessionTokenMiddleware> logger)
{
    public const string HeaderName = "X-Session-Token";

    private const string ApiPrefix = "/api/v1";

    private static readonly (string Method, string Path)[] AnonymousRoutes =
    [
        ("POST", "/api/v1/session"),
        ("POST", "/api/v1/session/guest"),
        ("GET", "/api/v1/health")
    ];

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments(ApiPrefix, StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        if (IsAnonymous(context))
        {
            await next(context);
            return;
        }

        var headerValue = context.Request.Headers[HeaderName].ToString();
        if (!Guid.TryParse(headerValue, out var token))
        {
            await WriteUnauthorizedAsync(context);
            return;
        }

        var db = context.RequestServices.GetRequiredService<PlacementPortalDbContext>();
        var user = await db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.SessionToken == token, context.RequestAborted);

        if (user is null)
        {
            logger.LogWarning("A supplied session token did not match any user.");
            await WriteUnauthorizedAsync(context);
            return;
        }

        context.Items[CurrentUserExtensions.ItemKey] = user;
        await next(context);
    }

    private static bool IsAnonymous(HttpContext context)
    {
        var path = context.Request.Path;
        var pathValue = path.Value ?? string.Empty;

        // Upgrade requires a valid session token, so it is NOT anonymous
        if (string.Equals(context.Request.Method, "POST", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(pathValue, "/api/v1/auth/user/upgrade", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (path.StartsWithSegments("/api/v1/auth", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWithSegments("/api/v1/admin", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (var route in AnonymousRoutes)
        {
            if (string.Equals(context.Request.Method, route.Method, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(pathValue, route.Path, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static async Task WriteUnauthorizedAsync(HttpContext context)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await context.Response.WriteAsJsonAsync(
            new ApiErrorResponse(new ApiError(ErrorCodes.Unauthorized, "A valid session token is required.")),
            SerializerOptions,
            "application/json",
            context.RequestAborted);
    }
}
