namespace PlacementPortal.Api.Domain.Entities;

public class UserAnswer
{
    public int Id { get; set; }
    public int AttemptId { get; set; }
    public TestAttempt? Attempt { get; set; }
    public int QuestionId { get; set; }
    public Question? Question { get; set; }
    public int? SelectedOptionIndex { get; set; }
    public string? Code { get; set; }
    public string? Language { get; set; }
    public bool? IsCorrect { get; set; }
    public decimal? ScoreAwarded { get; set; }
    public string? ExecutionOutput { get; set; }
    public DateTime AnsweredAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
