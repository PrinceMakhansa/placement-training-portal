using PlacementPortal.Api.Domain.Enums;

namespace PlacementPortal.Api.Domain.Entities;

public class QuestionReport
{
    public int Id { get; set; }
    public int QuestionId { get; set; }
    public Question? Question { get; set; }
    public int ReportedById { get; set; }
    public User? ReportedBy { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Details { get; set; }
    public string Status { get; set; } = ReportStatus.Open;
    public DateTime? ResolvedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
