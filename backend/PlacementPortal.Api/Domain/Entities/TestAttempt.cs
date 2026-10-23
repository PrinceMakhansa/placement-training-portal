using PlacementPortal.Api.Domain.Enums;

namespace PlacementPortal.Api.Domain.Entities;

public class TestAttempt
{
    public int Id { get; set; }
    public int TestId { get; set; }
    public Test? Test { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public string Status { get; set; } = AttemptStatus.InProgress;
    public decimal? Score { get; set; }
    public int? MaxScore { get; set; }
    public bool IsAutoSubmitted { get; set; } = false;
    public bool IsFlagged { get; set; } = false;
    public int ViolationCount { get; set; } = 0;
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public DateTime? SubmittedAt { get; set; }

    public ICollection<UserAnswer> Answers { get; set; } = new List<UserAnswer>();
    public ICollection<TestViolation> Violations { get; set; } = new List<TestViolation>();
}
