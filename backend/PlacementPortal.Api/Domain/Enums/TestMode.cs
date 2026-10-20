namespace PlacementPortal.Api.Domain.Enums;

public static class TestMode
{
    public const string Normal = "normal";
    public const string Strict = "strict";

    public static readonly string[] All = [Normal, Strict];

    public static bool IsValid(string mode) =>
        All.Contains(mode, StringComparer.OrdinalIgnoreCase);
}
