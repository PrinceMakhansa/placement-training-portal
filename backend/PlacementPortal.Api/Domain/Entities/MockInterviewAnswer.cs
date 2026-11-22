namespace PlacementPortal.Api.Domain.Entities;

public class MockInterviewAnswer
{
    public int Id { get; set; }
    public int SessionId { get; set; }
    public MockInterviewSession? Session { get; set; }
    public int QuestionId { get; set; }
    public Question? Question { get; set; }
    public string? ResponseNotes { get; set; }
    public string? ChecklistSelfScores { get; set; }
    public int? SelfRating { get; set; }
    public int? DurationSeconds { get; set; }
    public DateTime UpdatedAt { get; set; }
}
