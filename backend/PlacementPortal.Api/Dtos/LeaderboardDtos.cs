namespace PlacementPortal.Api.Dtos;

public record LeaderboardEntryDto(
    string Nickname,
    decimal Score,
    int AttemptCount,
    DateTime LastAttemptAt,
    decimal AverageAccuracyPercent
);

public record YourRankDto(int Rank, decimal Score, decimal AverageAccuracyPercent);

public record LeaderboardResponseDto(
    string Topic,
    string Period,
    string Mode,
    IReadOnlyList<LeaderboardEntryDto> Entries,
    YourRankDto? YourRank
);

public record LeaderboardUpdateDto(
    string Topic,
    string Period,
    string Mode,
    IReadOnlyList<LeaderboardEntryDto> Entries,
    YourRankDto? YourRank
);

public record ActivityItemDto(
    string Nickname,
    decimal Score,
    IReadOnlyList<string> Topics,
    string Mode,
    DateTime At
);

public record JoinLeaderboardRequest(string? Topic, string? Period, string? Mode);
