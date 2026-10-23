namespace PlacementPortal.Api.Dtos;

public record SanitizedQuestionDto(
    int Id,
    string Title,
    string Type,
    string Topic,
    string Difficulty,
    string Statement,
    IReadOnlyList<string>? Options = null,
    string? Language = null,
    string? StarterCode = null,
    IReadOnlyList<CodingTestCaseDto>? SampleTestCases = null
);

public record StartAttemptResponse(
    int AttemptId,
    int TestId,
    string Status,
    DateTime ServerTime,
    DateTime ExpiresAt,
    int TimeLimitMinutes,
    string Mode,
    IReadOnlyList<SanitizedQuestionDto> Questions
);

public record UserAnswerProgressDto(
    int QuestionId,
    int? SelectedOptionIndex,
    string? Code,
    string? Language,
    DateTime AnsweredAt,
    DateTime UpdatedAt
);

public record AttemptProgressResponse(
    int AttemptId,
    int TestId,
    string Status,
    DateTime ServerTime,
    DateTime ExpiresAt,
    int RemainingSeconds,
    IReadOnlyList<SanitizedQuestionDto> Questions,
    IReadOnlyList<UserAnswerProgressDto> Answers,
    string Mode = "normal",
    int ViolationCount = 0,
    bool IsFlagged = false
);

public record SaveAnswerRequest(
    int? SelectedOptionIndex = null,
    string? Code = null,
    string? Language = null
);

public record SaveAnswerResponse(
    int QuestionId,
    DateTime AnsweredAt,
    DateTime UpdatedAt
);

public record RunSampleRequest(
    int QuestionId,
    string Code,
    string Language
);

public record SubmitAttemptRequest(
    bool? AutoSubmitted = false
);

public record SubmitAttemptResponse(
    int AttemptId,
    decimal Score,
    int MaxScore,
    bool IsAutoSubmitted,
    bool IsFlagged,
    DateTime SubmittedAt
);

public record FullUserAnswerDto(
    int QuestionId,
    int? SelectedOptionIndex,
    string? Code,
    string? Language,
    bool? IsCorrect,
    decimal? ScoreAwarded,
    IReadOnlyList<TestCaseExecutionDto>? ExecutionOutput,
    string? Explanation,
    int? CorrectOptionIndex
);

public record FullAttemptResultResponse(
    int AttemptId,
    int TestId,
    string Status,
    decimal? Score,
    int? MaxScore,
    bool IsAutoSubmitted,
    bool IsFlagged,
    int ViolationCount,
    DateTime StartedAt,
    DateTime ExpiresAt,
    DateTime? SubmittedAt,
    IReadOnlyList<FullUserAnswerDto> Answers
);

public record RecordViolationRequest(string Type);

public record RecordViolationResponse(
    int ViolationCount,
    bool IsFlagged
);
