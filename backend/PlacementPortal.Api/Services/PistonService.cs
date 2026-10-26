using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Options;

namespace PlacementPortal.Api.Services;

public class PistonService : IPistonService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private static readonly object ConcurrencyGateLock = new();
    private static SemaphoreSlim? _concurrencyGate;

    private readonly HttpClient _httpClient;
    private readonly ILogger<PistonService> _logger;
    private readonly IOptions<CodeExecutionOptions>? _options;

    public PistonService(
        HttpClient httpClient,
        ILogger<PistonService> logger,
        IOptions<CodeExecutionOptions>? options = null)
    {
        _httpClient = httpClient;
        _logger = logger;
        _options = options;
    }

    public async Task<PistonExecutionResult> ExecuteCodeAsync(
        string language,
        string code,
        string stdin,
        CancellationToken cancellationToken = default)
    {
        var (targetLang, version) = NormalizeLanguage(language);
        var requestTimeoutSeconds = Math.Max(1, _options?.Value.RequestTimeoutSeconds ?? 20);
        var runTimeoutMs = Math.Max(1, _options?.Value.RunTimeoutMs ?? 5000);
        var maxConcurrentRuns = Math.Max(1, _options?.Value.MaxConcurrentRuns ?? 2);

        var request = new PistonExecuteRequest(
            Language: targetLang,
            Version: version,
            Files: new[] { new PistonExecuteRequestFile(ProgramFileName(targetLang), code) },
            Stdin: stdin,
            RunTimeout: runTimeoutMs
        );

        var gate = GetConcurrencyGate(maxConcurrentRuns);
        var gateAcquired = false;
        CancellationTokenSource? timeoutCts = null;

        try
        {
            try
            {
                await gate.WaitAsync(cancellationToken);
                gateAcquired = true;
            }
            catch (OperationCanceledException ex) when (cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Execution was canceled while waiting for a sandbox slot.");
                return new PistonExecutionResult(
                    Success: false,
                    ExitCode: null,
                    Stdout: string.Empty,
                    Stderr: "Execution was canceled before reaching the sandbox",
                    CompileError: null,
                    TimedOut: false,
                    Failure: ExecutionFailureKind.Infrastructure
                );
            }

            timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(requestTimeoutSeconds));
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

            using var response = await SendWithRateLimitRetryAsync(request, linkedCts.Token);

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                _logger.LogError("Piston API did not recognize the requested runtime (HTTP 400).");
                return new PistonExecutionResult(
                    Success: false,
                    ExitCode: null,
                    Stdout: string.Empty,
                    Stderr: "Unsupported language or runtime",
                    CompileError: null,
                    TimedOut: false,
                    Failure: ExecutionFailureKind.Unsupported
                );
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Piston API returned HTTP {StatusCode}", response.StatusCode);
                return InfrastructureFailure();
            }

            var executeResponse = await response.Content.ReadFromJsonAsync<PistonExecuteResponse>(JsonOptions, linkedCts.Token);
            if (executeResponse == null)
            {
                return InfrastructureFailure();
            }

            if (executeResponse.Compile != null &&
                ((executeResponse.Compile.Code.HasValue && executeResponse.Compile.Code.Value != 0) ||
                 !string.IsNullOrWhiteSpace(executeResponse.Compile.Stderr)))
            {
                var compileError = !string.IsNullOrWhiteSpace(executeResponse.Compile.Stderr)
                    ? executeResponse.Compile.Stderr
                    : (executeResponse.Compile.Output ?? "Compilation failed");

                return new PistonExecutionResult(
                    Success: false,
                    ExitCode: executeResponse.Compile.Code,
                    Stdout: executeResponse.Compile.Stdout ?? string.Empty,
                    Stderr: executeResponse.Compile.Stderr ?? string.Empty,
                    CompileError: compileError,
                    TimedOut: false,
                    Failure: ExecutionFailureKind.Compile
                );
            }

            if (executeResponse.Run != null)
            {
                var run = executeResponse.Run;
                var status = run.Status?.Trim().ToUpperInvariant();

                if (string.Equals(status, "TO", StringComparison.Ordinal) || run.Code == 124)
                {
                    return new PistonExecutionResult(
                        Success: false,
                        ExitCode: run.Code,
                        Stdout: run.Stdout ?? string.Empty,
                        Stderr: run.Stderr ?? string.Empty,
                        CompileError: null,
                        TimedOut: true,
                        Failure: ExecutionFailureKind.Timeout
                    );
                }

                var runtimeStatus = status is "RE" or "SG" or "OL";
                var success = run.Code == 0 && !runtimeStatus;

                return new PistonExecutionResult(
                    Success: success,
                    ExitCode: run.Code,
                    Stdout: run.Stdout ?? string.Empty,
                    Stderr: run.Stderr ?? string.Empty,
                    CompileError: null,
                    TimedOut: false,
                    Failure: success ? ExecutionFailureKind.None : ExecutionFailureKind.Runtime
                );
            }

            return new PistonExecutionResult(
                Success: false,
                ExitCode: null,
                Stdout: string.Empty,
                Stderr: executeResponse.Message ?? "Execution produced no output",
                CompileError: null,
                TimedOut: false,
                Failure: ExecutionFailureKind.Runtime
            );
        }
        catch (OperationCanceledException ex) when ((timeoutCts?.IsCancellationRequested ?? false) || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Execution timed out while calling Piston API.");
            return TimeoutFailure(requestTimeoutSeconds);
        }
        catch (TimeoutException ex)
        {
            _logger.LogWarning(ex, "Execution timed out while calling Piston API.");
            return TimeoutFailure(requestTimeoutSeconds);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Failed to communicate with execution sandbox.");
            return InfrastructureFailure();
        }
        finally
        {
            timeoutCts?.Dispose();

            if (gateAcquired)
            {
                gate.Release();
            }
        }
    }

    private static PistonExecutionResult InfrastructureFailure() =>
        new(
            Success: false,
            ExitCode: null,
            Stdout: string.Empty,
            Stderr: "Failed to communicate with execution sandbox",
            CompileError: null,
            TimedOut: false,
            Failure: ExecutionFailureKind.Infrastructure
        );

    private static PistonExecutionResult TimeoutFailure(int requestTimeoutSeconds) =>
        new(
            Success: false,
            ExitCode: null,
            Stdout: string.Empty,
            Stderr: $"Execution timed out ({requestTimeoutSeconds}s limit)",
            CompileError: null,
            TimedOut: true,
            Failure: ExecutionFailureKind.Infrastructure
        );

    private static SemaphoreSlim GetConcurrencyGate(int maxConcurrentRuns)
    {
        var gate = Volatile.Read(ref _concurrencyGate);
        if (gate != null)
        {
            return gate;
        }

        lock (ConcurrencyGateLock)
        {
            gate = _concurrencyGate;
            if (gate == null)
            {
                gate = new SemaphoreSlim(maxConcurrentRuns, maxConcurrentRuns);
                Volatile.Write(ref _concurrencyGate, gate);
            }

            return gate;
        }
    }

    private async Task<HttpResponseMessage> SendWithRateLimitRetryAsync(
        PistonExecuteRequest payload,
        CancellationToken cancellationToken)
    {
        using var firstRequest = CreateHttpRequest(payload);
        var response = await _httpClient.SendAsync(firstRequest, cancellationToken);

        if (response.StatusCode != HttpStatusCode.TooManyRequests)
        {
            return response;
        }

        var delay = ResolveRetryDelay(response);
        response.Dispose();

        _logger.LogWarning("Piston API rate limited the request; retrying once after {Delay}.", delay);
        await Task.Delay(delay, cancellationToken);

        using var retryRequest = CreateHttpRequest(payload);
        return await _httpClient.SendAsync(retryRequest, cancellationToken);
    }

    private HttpRequestMessage CreateHttpRequest(PistonExecuteRequest payload)
    {
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "execute")
        {
            Content = JsonContent.Create(payload, options: JsonOptions)
        };

        var apiKey = _options?.Value.PistonApiKey;
        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            httpRequest.Headers.TryAddWithoutValidation("Authorization", apiKey);
        }

        return httpRequest;
    }

    private static TimeSpan ResolveRetryDelay(HttpResponseMessage response)
    {
        var retryAfter = response.Headers.RetryAfter;

        TimeSpan delay;
        if (retryAfter?.Delta is { } delta && delta > TimeSpan.Zero)
        {
            delay = delta;
        }
        else if (retryAfter?.Date is { } date)
        {
            delay = date - DateTimeOffset.UtcNow;
        }
        else
        {
            delay = TimeSpan.FromSeconds(1);
        }

        if (delay < TimeSpan.Zero)
        {
            delay = TimeSpan.Zero;
        }

        var maxDelay = TimeSpan.FromSeconds(5);
        return delay > maxDelay ? maxDelay : delay;
    }

    private static string ProgramFileName(string language)
    {
        return language switch
        {
            "python" => "main.py",
            "javascript" => "main.js",
            "c++" => "main.cpp",
            "java" => "Main.java",
            _ => "main.txt"
        };
    }

    private static (string Language, string Version) NormalizeLanguage(string language)
    {
        var trimmed = (language ?? string.Empty).Trim();
        var lower = trimmed.ToLowerInvariant();

        return lower switch
        {
            "python" or "py" => ("python", "*"),
            "javascript" or "js" => ("javascript", "*"),
            "cpp" or "c++" => ("c++", "*"),
            "java" => ("java", "*"),
            _ => (string.IsNullOrWhiteSpace(lower) ? trimmed : lower, "*")
        };
    }
}
