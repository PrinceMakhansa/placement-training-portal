namespace PlacementPortal.Api.Domain.Enums;

public static class ViolationType
{
    public const string TabSwitch = "tab-switch";
    public const string FullscreenExit = "fullscreen-exit";
    public const string CopyAttempt = "copy-attempt";
    public const string PasteAttempt = "paste-attempt";
    public const string ContextMenu = "context-menu";
    public const string Devtools = "devtools";
    public const string Other = "other";

    public static readonly string[] All =
    [
        TabSwitch,
        FullscreenExit,
        CopyAttempt,
        PasteAttempt,
        ContextMenu,
        Devtools,
        Other
    ];

    public static bool IsValid(string? value) =>
        !string.IsNullOrWhiteSpace(value) && All.Contains(value.Trim().ToLowerInvariant());
}
