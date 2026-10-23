using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using PlacementPortal.Api.Dtos;

namespace PlacementPortal.Api.Services;

public class PistonService : IPistonService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _httpClient;
    private readonly ILogger<PistonService> _logger;

    public PistonService(HttpClient httpClient, ILogger<PistonService> logger)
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
        var (targetLang, version) = NormalizeLanguage(language);
        var request = new PistonExecuteRequest(
            Language: targetLang,
            Version: version,
            Files: new[] { new PistonExecuteRequestFile(null, code) },
            Stdin: stdin
        );

        using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

        try
        {
            var response = await _httpClient.PostAsJsonAsync("execute", request, JsonOptions, linkedCts.Token);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Piston API returned HTTP {StatusCode}", response.StatusCode);
                return new PistonExecutionResult(
                    Success: false,
                    ExitCode: null,
                    Stdout: string.Empty,
                    Stderr: "Failed to communicate with execution sandbox",
                    CompileError: null,
                    TimedOut: false
                );
            }

            var executeResponse = await response.Content.ReadFromJsonAsync<PistonExecuteResponse>(JsonOptions, linkedCts.Token);
            if (executeResponse == null)
            {
                return new PistonExecutionResult(
                    Success: false,
                    ExitCode: null,
                    Stdout: string.Empty,
                    Stderr: "Failed to communicate with execution sandbox",
                    CompileError: null,
                    TimedOut: false
                );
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
                    TimedOut: false
                );
            }

            if (executeResponse.Run != null)
            {
                var run = executeResponse.Run;
                var success = run.Code == 0;

                return new PistonExecutionResult(
                    Success: success,
                    ExitCode: run.Code,
                    Stdout: run.Stdout ?? string.Empty,
                    Stderr: run.Stderr ?? string.Empty,
                    CompileError: null,
                    TimedOut: false
                );
            }

            return new PistonExecutionResult(
                Success: false,
                ExitCode: null,
                Stdout: string.Empty,
                Stderr: executeResponse.Message ?? "Execution produced no output",
                CompileError: null,
                TimedOut: false
            );
        }
        catch (OperationCanceledException ex) when (timeoutCts.IsCancellationRequested || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Execution timed out while calling Piston API.");
            return new PistonExecutionResult(
                Success: false,
                ExitCode: null,
                Stdout: string.Empty,
                Stderr: "Execution timed out (5s limit)",
                CompileError: null,
                TimedOut: true
            );
        }
        catch (TimeoutException ex)
        {
            _logger.LogWarning(ex, "Execution timed out while calling Piston API.");
            return new PistonExecutionResult(
                Success: false,
                ExitCode: null,
                Stdout: string.Empty,
                Stderr: "Execution timed out (5s limit)",
                CompileError: null,
                TimedOut: true
            );
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Failed to communicate with execution sandbox.");
            return new PistonExecutionResult(
                Success: false,
                ExitCode: null,
                Stdout: string.Empty,
                Stderr: "Failed to communicate with execution sandbox",
                CompileError: null,
                TimedOut: false
            );
        }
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
