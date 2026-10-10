namespace PlacementPortal.Api.Domain.Entities;

public class ResourceVote
{
    public int ResourceId { get; set; }
    public Resource? Resource { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public short Value { get; set; }
    public DateTime CreatedAt { get; set; }
}
