namespace PlacementPortal.Api.Domain.Enums;

public static class AttemptStatus
{
    public const string InProgress = "in-progress";
    public const string Submitted = "submitted";
    public const string Abandoned = "abandoned";

    public static readonly string[] All = [InProgress, Submitted, Abandoned];

    public static bool IsValid(string status) =>
        All.Contains(status, StringComparer.OrdinalIgnoreCase);
}
