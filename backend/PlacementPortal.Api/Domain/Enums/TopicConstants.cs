namespace PlacementPortal.Api.Domain.Enums;

public static class TopicConstants
{
    public const string Quantitative = "quantitative";
    public const string LogicalReasoning = "logical-reasoning";
    public const string Verbal = "verbal";
    public const string Dsa = "dsa";
    public const string Coding = "coding";
    public const string InterviewPrep = "interview-prep";
    public const string SystemDesign = "system-design";

    public static readonly string[] All =
    [
        Quantitative,
        LogicalReasoning,
        Verbal,
        Dsa,
        Coding,
        InterviewPrep,
        SystemDesign
    ];

    public static readonly string[] ValidTopics = All;

    public static bool IsValid(string topic) => All.Contains(topic);
}
