namespace PlacementPortal.Api.Domain.Entities;

public class DailyChallengeAnswer
{
    public int Id { get; set; }
    public int ChallengeId { get; set; }
    public DailyChallenge? Challenge { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int SelectedOptionIndex { get; set; }
    public bool IsCorrect { get; set; }
    public DateTime AnsweredAt { get; set; }
}
