namespace PlacementPortal.Api.Domain.Enums;

public static class QuestionType
{
    public const string Mcq = "mcq";
    public const string Coding = "coding";
    public const string InterviewPrompt = "interview-prompt";

    public static readonly string[] All = [Mcq, Coding, InterviewPrompt];
}
