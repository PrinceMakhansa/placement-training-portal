using PlacementPortal.Api.Domain.Enums;

namespace PlacementPortal.Api.Domain.Entities;

public class Resource
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Topic { get; set; } = string.Empty;
    public ResourceFormat Format { get; set; }
    public string? Content { get; set; }
    public string? Url { get; set; }
    public int CreatedById { get; set; }
    public User? CreatedBy { get; set; }
    public int UpvoteCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ICollection<ResourceVote> Votes { get; set; } = new List<ResourceVote>();
    public ICollection<Bookmark> Bookmarks { get; set; } = new List<Bookmark>();
    public ICollection<ReadingProgress> ReadingProgresses { get; set; } = new List<ReadingProgress>();
}
