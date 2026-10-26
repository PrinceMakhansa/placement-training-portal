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
    public const string CsFundamentals = "cs-fundamentals";

    public const string Dbms = "dbms";
    public const string Os = "os";
    public const string Cn = "cn";
    public const string Aptitude = "aptitude";
    public const string Hr = "hr";

    public static readonly string[] All =
    [
        Quantitative,
        LogicalReasoning,
        Verbal,
        Dsa,
        Coding,
        InterviewPrep,
        SystemDesign,
        CsFundamentals
    ];

    public static readonly string[] ValidTopics = All;

    public static readonly string[] ResourceTopics =
    [
        Dsa,
        Dbms,
        Os,
        Cn,
        Aptitude,
        SystemDesign,
        Hr
    ];

    public static bool IsValid(string topic) =>
        topic != null && (All.Contains(topic) || ResourceTopics.Contains(topic));

    public static bool IsValidResourceTopic(string topic) =>
        !string.IsNullOrWhiteSpace(topic) && ResourceTopics.Contains(topic.Trim().ToLowerInvariant());
}
