namespace PlacementPortal.Api.Dtos;

public record PistonExecuteRequestFile(string? Name, string Content);

public record PistonExecuteRequest(
    string Language,
    string Version,
    IReadOnlyList<PistonExecuteRequestFile> Files,
    string? Stdin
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
    string? Signal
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
    bool TimedOut
);
