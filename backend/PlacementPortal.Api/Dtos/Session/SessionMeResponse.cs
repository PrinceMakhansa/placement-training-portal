using System.Text.Json.Serialization;

namespace PlacementPortal.Api.Dtos.Session;

public record SessionMeResponse(
    int Id,
    string Nickname,
    int CurrentStreak,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] DateOnly? LastStreakDate,
    DateTime CreatedAt,
    bool IsGuest = false);
