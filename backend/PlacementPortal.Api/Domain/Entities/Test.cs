using PlacementPortal.Api.Domain.Enums;

namespace PlacementPortal.Api.Domain.Entities;

public class Test
{
    public int Id { get; set; }
    public int CreatedById { get; set; }
    public User? CreatedBy { get; set; }
    public string Topics { get; set; } = "[]";
    public string Type { get; set; } = string.Empty;
    public string? Difficulty { get; set; }
    public int QuestionCount { get; set; }
    public int TimeLimitMinutes { get; set; }
    public string Mode { get; set; } = TestMode.Normal;
    public DateTime CreatedAt { get; set; }

    public ICollection<TestQuestion> Questions { get; set; } = new List<TestQuestion>();
    public ICollection<TestAttempt> Attempts { get; set; } = new List<TestAttempt>();
}
