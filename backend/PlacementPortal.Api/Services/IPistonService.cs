namespace PlacementPortal.Api.Services;

using PlacementPortal.Api.Dtos;

public interface IPistonService
{
    Task<PistonExecutionResult> ExecuteCodeAsync(
        string language,
        string code,
        string stdin,
        CancellationToken cancellationToken = default
    );
}
