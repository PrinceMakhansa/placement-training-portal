namespace PlacementPortal.Api.Dtos;

public record CodingTestCaseDto(
    string Input,
    string ExpectedOutput,
    bool IsSample
);

public record PublicQuestionDto(
    int Id,
    string Title,
    string Type,
    string Topic,
    string Difficulty,
    string Statement,
    IReadOnlyList<string>? Options,
    string? Language,
    string? StarterCode,
    IReadOnlyList<CodingTestCaseDto>? TestCases,
    IReadOnlyList<string>? ExpectedPoints,
    string Status,
    DateTime CreatedAt
);

public record QuestionQueryParameters(
    string? Topic = null,
    string? Difficulty = null,
    string? Type = null,
    string? Q = null,
    int Page = 1,
    int PageSize = 20
);

public record AdminQuestionDto(
    int Id,
    string Title,
    string Type,
    string Topic,
    string Difficulty,
    string Statement,
    IReadOnlyList<string>? Options,
    int? CorrectOptionIndex,
    string? Language,
    string? StarterCode,
    IReadOnlyList<CodingTestCaseDto>? TestCases,
    IReadOnlyList<string>? ExpectedPoints,
    string? Explanation,
    string Status,
    string Source,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record AdminQuestionQueryParameters(
    string? Status = null,
    string? Source = null,
    string? Topic = null,
    string? Difficulty = null,
    string? Type = null,
    string? Q = null,
    int Page = 1,
    int PageSize = 20
);

public record CreateQuestionRequest(
    string Title,
    string Type,
    string Topic,
    string Difficulty,
    string Statement,
    IReadOnlyList<string>? Options = null,
    int? CorrectOptionIndex = null,
    string? Language = null,
    string? StarterCode = null,
    IReadOnlyList<CodingTestCaseDto>? TestCases = null,
    IReadOnlyList<string>? ExpectedPoints = null,
    string? Explanation = null,
    string? Status = null,
    string? Source = null
);

public record UpdateQuestionRequest(
    string Title,
    string Type,
    string Topic,
    string Difficulty,
    string Statement,
    IReadOnlyList<string>? Options = null,
    int? CorrectOptionIndex = null,
    string? Language = null,
    string? StarterCode = null,
    IReadOnlyList<CodingTestCaseDto>? TestCases = null,
    IReadOnlyList<string>? ExpectedPoints = null,
    string? Explanation = null,
    string? Status = null,
    string? Source = null
);

public record BulkImportQuestionsRequest(
    IReadOnlyList<CreateQuestionRequest> Questions,
    bool DryRun = false
);

public record BulkImportFailedItem(
    int Index,
    string Reason
);

public record BulkImportResultDto(
    int Imported,
    IReadOnlyList<BulkImportFailedItem> Failed
);
