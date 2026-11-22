namespace PlacementPortal.Api.Domain.Enums;

public static class MockInterviewConstants
{
    public static readonly string[] Topics =
    [
        TopicConstants.InterviewPrep,
        TopicConstants.SystemDesign,
        TopicConstants.Dsa
    ];

    public const int MinQuestions = 3;
    public const int MaxQuestions = 10;
}
