namespace PlacementPortal.Api.Dtos;

public record ContributionCreatedDto(int Id, int QuestionId, string Status);

public record MyContributionDto(
    int Id,
    int QuestionId,
    string Title,
    string Topic,
    string Type,
    string Status,
    string? ReviewerNote,
    DateTime CreatedAt,
    DateTime? ReviewedAt
);

public record AdminContributionDto(
    int Id,
    int QuestionId,
    string SubmitterNickname,
    string Status,
    string? ReviewerNote,
    DateTime CreatedAt,
    DateTime? ReviewedAt,
    AdminQuestionDto Question
);

public record ReviewContributionRequest(string? Action, string? Note);
