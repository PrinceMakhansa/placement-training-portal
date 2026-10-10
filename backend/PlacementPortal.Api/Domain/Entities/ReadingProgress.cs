namespace PlacementPortal.Api.Domain.Entities;

public class ReadingProgress
{
    public int ResourceId { get; set; }
    public Resource? Resource { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int PercentRead { get; set; }
    public DateTime UpdatedAt { get; set; }
}
