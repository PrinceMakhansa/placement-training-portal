namespace PlacementPortal.Api.Domain.Entities;

public class User
{
    public int Id { get; set; }
    public string Nickname { get; set; } = string.Empty;
    public Guid SessionToken { get; set; }
    public bool IsGuest { get; set; } = true;
    public string? PasswordHash { get; set; }
    public string? Email { get; set; }
    public int CurrentStreak { get; set; }
    public DateOnly? LastStreakDate { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<TestAttempt> TestAttempts { get; set; } = new List<TestAttempt>();
}
