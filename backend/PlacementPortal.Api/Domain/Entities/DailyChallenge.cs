namespace PlacementPortal.Api.Domain.Entities;

public class DailyChallenge
{
    public int Id { get; set; }
    public DateOnly ChallengeDate { get; set; }
    public int QuestionId { get; set; }
    public Question? Question { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<DailyChallengeAnswer> Answers { get; set; } = new List<DailyChallengeAnswer>();
}
