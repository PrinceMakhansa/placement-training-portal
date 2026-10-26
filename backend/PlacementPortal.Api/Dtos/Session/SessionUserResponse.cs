namespace PlacementPortal.Api.Dtos.Session;

public record SessionUserResponse(int Id, string Nickname, Guid Token, bool IsGuest = true);
