namespace PlacementPortal.Api.Dtos;

public record DailyQuestionDto(
    int Id,
    string Title,
    string Statement,
    string Topic,
    string Difficulty,
    IReadOnlyList<string> Options
);

public record DailyChallengeResponse(
    DateOnly Date,
    DailyQuestionDto Question,
    bool CompletedToday,
    bool? WasCorrect,
    int CurrentStreak,
    int? SelectedOptionIndex = null,
    int? CorrectOptionIndex = null,
    string? Explanation = null
);

public record DailyAnswerRequest(int SelectedOptionIndex);

public record DailyAnswerResponse(
    bool WasCorrect,
    int CorrectOptionIndex,
    string? Explanation,
    int CurrentStreak
);
