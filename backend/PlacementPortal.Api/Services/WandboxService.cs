using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using PlacementPortal.Api.Dtos;

namespace PlacementPortal.Api.Services;

public class WandboxService : IPistonService
{
    private const int MaxAttempts = 4;
    private static readonly SemaphoreSlim Throttle = new(2, 2);

    private static readonly Dictionary<string, string> Compilers = new(StringComparer.OrdinalIgnoreCase)
    {
        ["python"] = "cpython-3.14.0",
        ["javascript"] = "nodejs-20.17.0",
        ["cpp"] = "gcc-13.2.0",
        ["java"] = "openjdk-jdk-22+36"
    };

    private readonly HttpClient _httpClient;
    private readonly ILogger<WandboxService> _logger;

    public WandboxService(HttpClient httpClient, ILogger<WandboxService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<PistonExecutionResult> ExecuteCodeAsync(
        string language,
        string code,
        string stdin,
        CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeLanguage(language);
        if (!Compilers.TryGetValue(normalized, out var compiler))
        {
            return Failure(
                $"Language '{language}' is not supported by the execution sandbox.",
                ExecutionFailureKind.Unsupported);
        }

        using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            HttpResponseMessage? response = null;

            try
            {
                await Throttle.WaitAsync(linkedCts.Token);
                try
                {
                    response = await _httpClient.PostAsJsonAsync(
                        "compile.json",
                        new WandboxRequest(compiler, code, stdin),
                        linkedCts.Token);
                }
                finally
                {
                    Throttle.Release();
                }

                if (IsRetryable(response.StatusCode) && attempt < MaxAttempts)
                {
                    var delay = GetRetryDelay(response, attempt);
                    _logger.LogWarning(
                        "Wandbox API returned HTTP {StatusCode}; retrying in {DelayMs}ms (attempt {Attempt}/{MaxAttempts}).",
                        response.StatusCode,
                        (int)delay.TotalMilliseconds,
                        attempt,
                        MaxAttempts);
                    response.Dispose();
                    await Task.Delay(delay, linkedCts.Token);
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("Wandbox API returned HTTP {StatusCode}", response.StatusCode);
                    return Failure("Failed to communicate with execution sandbox");
                }

                var payload = await response.Content.ReadFromJsonAsync<WandboxResponse>(linkedCts.Token);
                if (payload is null)
                {
                    return Failure("Failed to communicate with execution sandbox");
                }

                return MapResponse(payload);
            }
            catch (HttpRequestException ex) when (attempt < MaxAttempts)
            {
                _logger.LogWarning(
                    ex,
                    "Failed to communicate with execution sandbox; retrying (attempt {Attempt}/{MaxAttempts}).",
                    attempt,
                    MaxAttempts);
                await Task.Delay(TimeSpan.FromMilliseconds(750 * attempt), linkedCts.Token);
            }
            catch (OperationCanceledException ex) when (timeoutCts.IsCancellationRequested || !cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Execution timed out while calling Wandbox API.");
                return new PistonExecutionResult(
                    Success: false,
                    ExitCode: null,
                    Stdout: string.Empty,
                    Stderr: "Execution timed out (45s limit)",
                    CompileError: null,
                    TimedOut: true,
                    Failure: ExecutionFailureKind.Timeout);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Failed to communicate with execution sandbox.");
                return Failure("Failed to communicate with execution sandbox");
            }
            finally
            {
                response?.Dispose();
            }
        }

        return Failure("Failed to communicate with execution sandbox");
    }

    private static PistonExecutionResult MapResponse(WandboxResponse payload)
    {
        var status = payload.Status ?? string.Empty;
        var exitCode = int.TryParse(status, out var parsed) ? parsed : (int?)null;
        var programOutput = payload.ProgramOutput ?? string.Empty;
        var programError = payload.ProgramError ?? string.Empty;
        var compilerError = payload.CompilerError ?? string.Empty;
        var compilerOutput = payload.CompilerOutput ?? string.Empty;

        string? compileError = null;
        if (!string.IsNullOrWhiteSpace(compilerError))
        {
            compileError = compilerError;
        }
        else if (status != "0" && string.IsNullOrWhiteSpace(programOutput) && !string.IsNullOrWhiteSpace(compilerOutput))
        {
            compileError = compilerOutput;
        }

        var success = status == "0" && string.IsNullOrWhiteSpace(payload.Signal);
        var timedOut = status == "124" ||
            (programError.Contains("timeout", StringComparison.OrdinalIgnoreCase) &&
             string.IsNullOrWhiteSpace(programOutput));

        var failure = success
            ? ExecutionFailureKind.None
            : timedOut
                ? ExecutionFailureKind.Timeout
                : compileError is not null
                    ? ExecutionFailureKind.Compile
                    : ExecutionFailureKind.Runtime;

        return new PistonExecutionResult(
            Success: success,
            ExitCode: exitCode,
            Stdout: programOutput,
            Stderr: programError,
            CompileError: compileError,
            TimedOut: timedOut,
            Failure: failure);
    }

    private static bool IsRetryable(HttpStatusCode statusCode)
    {
        return statusCode == HttpStatusCode.TooManyRequests || (int)statusCode >= 500;
    }

    private static TimeSpan GetRetryDelay(HttpResponseMessage response, int attempt)
    {
        if (response.Headers.RetryAfter?.Delta is { } delta && delta > TimeSpan.Zero)
        {
            return delta;
        }

        return TimeSpan.FromMilliseconds(1000 * attempt);
    }

    private static PistonExecutionResult Failure(
        string message,
        ExecutionFailureKind failure = ExecutionFailureKind.Infrastructure)
    {
        return new PistonExecutionResult(
            Success: false,
            ExitCode: null,
            Stdout: string.Empty,
            Stderr: message,
            CompileError: null,
            TimedOut: false,
            Failure: failure);
    }

    private static string NormalizeLanguage(string language)
    {
        var lower = (language ?? string.Empty).Trim().ToLowerInvariant();

        return lower switch
        {
            "py" => "python",
            "js" => "javascript",
            "c++" => "cpp",
            _ => lower
        };
    }

    private sealed record WandboxRequest(string Compiler, string Code, string Stdin);

    private sealed record WandboxResponse(
        [property: JsonPropertyName("status")] string? Status,
        [property: JsonPropertyName("signal")] string? Signal,
        [property: JsonPropertyName("compiler_output")] string? CompilerOutput,
        [property: JsonPropertyName("compiler_error")] string? CompilerError,
        [property: JsonPropertyName("compiler_message")] string? CompilerMessage,
        [property: JsonPropertyName("program_output")] string? ProgramOutput,
        [property: JsonPropertyName("program_error")] string? ProgramError,
        [property: JsonPropertyName("program_message")] string? ProgramMessage);
}
