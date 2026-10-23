namespace PlacementPortal.Api.Services;

using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Dtos;

public interface IScoringService
{
    Task<AttemptScoreResult> ScoreAttemptAsync(
        Test test,
        IReadOnlyList<Question> questions,
        IReadOnlyList<UserAnswer> answers,
        CancellationToken cancellationToken = default
    );
}
