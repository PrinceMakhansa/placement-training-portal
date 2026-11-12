namespace PlacementPortal.Api.Dtos;

public record TestCaseExecutionDto(
    int CaseIndex,
    string Input,
    string ExpectedOutput,
    string ActualOutput,
    bool Passed,
    string? Error,
    bool IsSample
);

public record QuestionScoreResult(
    int QuestionId,
    bool IsCorrect,
    decimal ScoreAwarded,
    IReadOnlyList<TestCaseExecutionDto>? ExecutionDetails,
    int MaxScore
);

public record AttemptScoreResult(
    decimal TotalScore,
    int MaxScore,
    IReadOnlyList<QuestionScoreResult> QuestionScores
);
