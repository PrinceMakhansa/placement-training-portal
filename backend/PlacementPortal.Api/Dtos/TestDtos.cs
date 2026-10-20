namespace PlacementPortal.Api.Dtos;

public record CreateTestRequest(
    IReadOnlyList<string>? Topics,
    string? Type,
    string? Difficulty,
    int QuestionCount,
    int TimeLimitMinutes,
    string? Mode
);

public record TestSummaryDto(
    int Id,
    IReadOnlyList<string> Topics,
    string Type,
    string? Difficulty,
    int QuestionCount,
    int TimeLimitMinutes,
    string Mode,
    DateTime CreatedAt
);
