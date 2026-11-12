namespace PlacementPortal.Api.Dtos;

public record CreateQuestionReportRequest(string? Reason, string? Details);

public record QuestionReportCreatedDto(int Id, string Status);

public record MyQuestionReportDto(int QuestionId, string Reason, string Status);

public record AdminQuestionReportDto(
    int Id,
    int QuestionId,
    string QuestionTitle,
    string QuestionTopic,
    string QuestionStatus,
    string Reason,
    string? Details,
    string Status,
    string ReporterNickname,
    DateTime CreatedAt,
    DateTime? ResolvedAt,
    string? QuestionStatement = null,
    int OpenReportsOnQuestion = 0
);

public record UpdateQuestionReportRequest(string? Status);
