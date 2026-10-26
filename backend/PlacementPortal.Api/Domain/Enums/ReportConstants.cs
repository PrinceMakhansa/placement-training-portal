namespace PlacementPortal.Api.Domain.Enums;

public static class ReportReason
{
    public const string WrongAnswer = "wrong-answer";
    public const string Typo = "typo";
    public const string Ambiguous = "ambiguous";
    public const string Duplicate = "duplicate";
    public const string Other = "other";

    public static readonly string[] All = [WrongAnswer, Typo, Ambiguous, Duplicate, Other];

    public static bool IsValid(string? reason) =>
        !string.IsNullOrWhiteSpace(reason) && All.Contains(reason.Trim().ToLowerInvariant());
}

public static class ReportStatus
{
    public const string Open = "open";
    public const string Resolved = "resolved";
    public const string Dismissed = "dismissed";

    public static readonly string[] All = [Open, Resolved, Dismissed];

    public static readonly string[] Reviewable = [Resolved, Dismissed];

    public static bool IsValid(string? status) =>
        !string.IsNullOrWhiteSpace(status) && All.Contains(status.Trim().ToLowerInvariant());
}
