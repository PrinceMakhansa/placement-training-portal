namespace PlacementPortal.Api.Domain.Enums;

public enum ResourceFormat
{
    Markdown,
    Link
}

public static class ResourceFormats
{
    public const string Markdown = "markdown";
    public const string Link = "link";

    public static readonly string[] All = [Markdown, Link];

    public static bool IsValid(string format) =>
        All.Contains(format, StringComparer.OrdinalIgnoreCase);
}
