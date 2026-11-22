namespace PlacementPortal.Api.Domain.Entities;

public class MockInterviewSession
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public string Topics { get; set; } = string.Empty;
    public int QuestionCount { get; set; }
    public string QuestionIds { get; set; } = string.Empty;
    public decimal? TotalSelfScore { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public ICollection<MockInterviewAnswer> Answers { get; set; } = new List<MockInterviewAnswer>();
}
