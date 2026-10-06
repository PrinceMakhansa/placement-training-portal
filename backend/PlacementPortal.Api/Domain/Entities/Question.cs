using PlacementPortal.Api.Domain.Enums;

namespace PlacementPortal.Api.Domain.Entities;

public class Question
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;
    public string Difficulty { get; set; } = string.Empty;
    public string Statement { get; set; } = string.Empty;
    public string? Options { get; set; }
    public int? CorrectOptionIndex { get; set; }
    public string? Language { get; set; }
    public string? StarterCode { get; set; }
    public string? TestCases { get; set; }
    public string? ExpectedPoints { get; set; }
    public string? Explanation { get; set; }
    public string Status { get; set; } = QuestionStatus.Approved;
    public string Source { get; set; } = QuestionSource.Admin;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
