namespace PlacementPortal.Api.Domain.Entities;

public class TestViolation
{
    public int Id { get; set; }
    public int AttemptId { get; set; }
    public TestAttempt Attempt { get; set; } = null!;
    public string Type { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
}
