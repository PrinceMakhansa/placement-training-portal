namespace PlacementPortal.Api.Dtos.Session;

public record SessionMeResponse(int Id, string Nickname, int CurrentStreak, DateOnly? LastStreakDate, DateTime CreatedAt);
