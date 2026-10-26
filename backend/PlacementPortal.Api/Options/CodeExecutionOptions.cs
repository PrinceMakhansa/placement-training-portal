namespace PlacementPortal.Api.Options;

public class CodeExecutionOptions
{
    public const string SectionName = "CodeExecution";

    public string Provider { get; set; } = "auto";

    public string FallbackProvider { get; set; } = "wandbox";

    public string? PistonApiKey { get; set; }

    public int MaxConcurrentRuns { get; set; } = 2;

    public int RequestTimeoutSeconds { get; set; } = 20;

    public int RunTimeoutMs { get; set; } = 5000;

    public bool FallbackToWandbox { get; set; } = true;
}
