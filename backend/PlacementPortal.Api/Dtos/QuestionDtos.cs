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
