using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.HostedServices;

public sealed class AttemptExpirySweepService(
    IServiceScopeFactory scopeFactory,
    ILogger<AttemptExpirySweepService> logger) : BackgroundService
{
    private static readonly TimeSpan SweepInterval = TimeSpan.FromMinutes(1);
    private const int BatchSize = 10;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(SweepInterval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await SweepExpiredAttemptsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Attempt expiry sweep failed.");
            }
        }
    }

    private async Task SweepExpiredAttemptsAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlacementPortalDbContext>();

        var expiredAttempts = await db.TestAttempts
            .AsNoTracking()
            .Where(a => a.Status == AttemptStatus.InProgress && a.ExpiresAt <= DateTime.UtcNow)
            .OrderBy(a => a.ExpiresAt)
            .Take(BatchSize)
            .Select(a => new { a.Id, a.UserId })
            .ToListAsync(ct);

        if (expiredAttempts.Count == 0)
        {
            return;
        }

        var attemptService = scope.ServiceProvider.GetRequiredService<TestAttemptService>();
        foreach (var attempt in expiredAttempts)
        {
            try
            {
                await attemptService.SubmitAttemptAsync(
                    attempt.Id,
                    attempt.UserId,
                    new SubmitAttemptRequest(AutoSubmitted: true),
                    ct);

                logger.LogInformation("Auto-submitted expired attempt {AttemptId}.", attempt.Id);
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "Failed to auto-submit expired attempt {AttemptId}; it will be retried on the next sweep.",
                    attempt.Id);
            }
        }
    }
}
