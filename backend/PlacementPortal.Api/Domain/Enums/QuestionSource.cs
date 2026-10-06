namespace PlacementPortal.Api.Domain.Enums;

public static class QuestionSource
{
    public const string Admin = "admin";
    public const string Community = "community";

    public static readonly string[] All = [Admin, Community];
}
