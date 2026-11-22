namespace PlacementPortal.Api.Dtos;

public record CreateMockInterviewRequest(IReadOnlyList<string>? Topics, int? QuestionCount);

public record MockInterviewCreatedDto(
    int Id,
    int QuestionCount,
    IReadOnlyList<string> Topics,
    DateTime StartedAt
);

public record ChecklistSelfScoreDto(string Point, int Score);

public record MockInterviewPromptDto(
    int QuestionId,
    int OrderIndex,
    string Title,
    string Topic,
    string Difficulty,
    string Statement,
    IReadOnlyList<string> ExpectedPoints
);

public record MockInterviewAnswerDto(
    int QuestionId,
    string? ResponseNotes,
    IReadOnlyList<ChecklistSelfScoreDto>? ChecklistSelfScores,
    int? SelfRating,
    int? DurationSeconds
);

public record MockInterviewDetailDto(
    int Id,
    IReadOnlyList<string> Topics,
    int QuestionCount,
    IReadOnlyList<MockInterviewPromptDto> Questions,
    IReadOnlyList<MockInterviewAnswerDto> Answers,
    decimal? TotalSelfScore,
    DateTime StartedAt,
    DateTime? CompletedAt
);

public record SaveMockInterviewAnswerRequest(
    string? ResponseNotes,
    IReadOnlyList<ChecklistSelfScoreDto>? ChecklistSelfScores,
    int? SelfRating,
    int? DurationSeconds
);

public record CompleteMockInterviewDto(decimal? TotalSelfScore, int RatedCount);

public record MockInterviewHistoryDto(
    int Id,
    IReadOnlyList<string> Topics,
    int QuestionCount,
    decimal? TotalSelfScore,
    DateTime StartedAt,
    DateTime? CompletedAt
);
