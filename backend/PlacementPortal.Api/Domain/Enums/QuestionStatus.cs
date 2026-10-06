namespace PlacementPortal.Api.Domain.Enums;

public static class QuestionStatus
{
    public const string Approved = "approved";
    public const string Pending = "pending";
    public const string Rejected = "rejected";

    public static readonly string[] All = [Approved, Pending, Rejected];
}
