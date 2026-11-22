using PlacementPortal.Api.Domain.Enums;

namespace PlacementPortal.Api.Domain.Entities;

public class Contribution
{
    public int Id { get; set; }
    public int QuestionId { get; set; }
    public Question? Question { get; set; }
    public int SubmittedById { get; set; }
    public User? SubmittedBy { get; set; }
    public string Status { get; set; } = ContributionStatus.Pending;
    public string? ReviewerNote { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
