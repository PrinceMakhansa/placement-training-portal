using Microsoft.Extensions.Options;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Options;

namespace PlacementPortal.Api.Services;

public class CodeExecutionService(
    PistonService piston,
    WandboxService wandbox,
    IOptions<CodeExecutionOptions> options,
    ILogger<CodeExecutionService> logger) : IPistonService
{
    private readonly object _gate = new();
    private string? _resolvedTransport;

    public async Task<PistonExecutionResult> ExecuteCodeAsync(
        string language,
        string code,
        string stdin,
        CancellationToken cancellationToken = default)
    {
        var provider = NormalizeProvider(options.Value.Provider);

        if (provider == "wandbox")
        {
            return await wandbox.ExecuteCodeAsync(language, code, stdin, cancellationToken);
        }

        if (provider == "piston")
        {
            return await piston.ExecuteCodeAsync(language, code, stdin, cancellationToken);
        }

        if (ResolveTransport() == "wandbox")
        {
            return await wandbox.ExecuteCodeAsync(language, code, stdin, cancellationToken);
        }

        var primary = await piston.ExecuteCodeAsync(language, code, stdin, cancellationToken);
        if (!ShouldFallback(primary.Failure))
        {
            return primary;
        }

        var fallback = NormalizeFallbackProvider(options.Value.FallbackProvider);
        if (fallback != "wandbox" || !options.Value.FallbackToWandbox)
        {
            return primary;
        }

        logger.LogWarning(
            "Primary execution transport failed with {Failure}; falling back to Wandbox.",
            primary.Failure);

        lock (_gate)
        {
            _resolvedTransport = "wandbox";
        }

        return await wandbox.ExecuteCodeAsync(language, code, stdin, cancellationToken);
    }

    private string ResolveTransport()
    {
        lock (_gate)
        {
            return _resolvedTransport ?? "piston";
        }
    }

    private static bool ShouldFallback(ExecutionFailureKind failure) =>
        failure is ExecutionFailureKind.Infrastructure or ExecutionFailureKind.Unsupported;

    private static string NormalizeProvider(string? provider)
    {
        var normalized = (provider ?? string.Empty).Trim().ToLowerInvariant();

        return normalized switch
        {
            "wandbox" => "wandbox",
            "piston" or "onlinecompiler" => "piston",
            _ => "auto"
        };
    }

    private static string NormalizeFallbackProvider(string? provider)
    {
        var normalized = (provider ?? string.Empty).Trim().ToLowerInvariant();

        return normalized switch
        {
            "wandbox" => "wandbox",
            "piston" or "onlinecompiler" => "piston",
            _ => "none"
        };
    }
}
