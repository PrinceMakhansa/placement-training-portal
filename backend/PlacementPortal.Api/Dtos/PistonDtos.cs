using System.Text.Json.Serialization;

namespace PlacementPortal.Api.Dtos;

public enum ExecutionFailureKind
{
    None = 0,
    Compile = 1,
    Runtime = 2,
    Timeout = 3,
    Unsupported = 4,
    Infrastructure = 5
}

public record PistonExecuteRequestFile(string? Name, string Content);

public record PistonExecuteRequest(
    string Language,
    string Version,
    IReadOnlyList<PistonExecuteRequestFile> Files,
    string? Stdin,
    [property: JsonPropertyName("run_timeout")] int? RunTimeout = null
);

public record PistonCompileStage(
    string? Stdout,
    string? Stderr,
    string? Output,
    int? Code,
    string? Signal
);

public record PistonRunStage(
    string? Stdout,
    string? Stderr,
    string? Output,
    int? Code,
    string? Signal,
    string? Status = null
);

public record PistonExecuteResponse(
    string? Language,
    string? Version,
    PistonCompileStage? Compile,
    PistonRunStage? Run,
    string? Message
);

public record PistonExecutionResult(
    bool Success,
    int? ExitCode,
    string Stdout,
    string Stderr,
    string? CompileError,
    bool TimedOut,
    ExecutionFailureKind Failure = ExecutionFailureKind.None
);
