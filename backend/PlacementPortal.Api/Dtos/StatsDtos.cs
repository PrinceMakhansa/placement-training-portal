namespace PlacementPortal.Api.Dtos;

public record AttemptHistoryItemDto(
    int Id,
    int TestId,
    IReadOnlyList<string> TestTopics,
    string Type,
    string Mode,
    decimal? Score,
    int? MaxScore,
    string Status,
    bool Flagged,
    DateTime? SubmittedAt,
    int? TimeTakenMinutes
);

public record TopicStatDto(
    string Topic,
    int Attempted,
    int Correct,
    double AccuracyPercent
);

public record MeStatsResponse(
    int AttemptsTotal,
    int QuestionsAnswered,
    int CorrectCount,
    double AvgScorePercent,
    double BestScorePercent,
    IReadOnlyList<TopicStatDto> PerTopic,
    IReadOnlyList<AttemptHistoryItemDto> RecentAttempts
);
