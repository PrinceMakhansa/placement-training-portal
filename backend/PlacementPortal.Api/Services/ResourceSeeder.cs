using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Data.Seed;
using PlacementPortal.Api.Domain.Entities;

namespace PlacementPortal.Api.Services;

public class ResourceSeeder(
    PlacementPortalDbContext db,
    ILogger<ResourceSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var existingCount = await db.Resources.CountAsync(cancellationToken);
        if (existingCount >= 10)
        {
            logger.LogInformation("Resource library already contains {Count} resources. Skipping seed.", existingCount);
            return;
        }

        var creatorUser = await db.Users.FirstOrDefaultAsync(u => u.Nickname == "admin", cancellationToken);
        if (creatorUser is null)
        {
            creatorUser = await db.Users.OrderBy(u => u.Id).FirstOrDefaultAsync(cancellationToken);
        }

        if (creatorUser is null)
        {
            creatorUser = new User
            {
                Nickname = "admin",
                SessionToken = Guid.NewGuid(),
                CurrentStreak = 0,
                CreatedAt = DateTime.UtcNow
            };
            db.Users.Add(creatorUser);
            await db.SaveChangesAsync(cancellationToken);
        }

        var resources = SeedResourcesCatalog.GetInitialResources(creatorUser.Id);
        var now = DateTime.UtcNow;

        foreach (var resource in resources)
        {
            resource.CreatedAt = now;
            resource.UpdatedAt = now;
        }

        db.Resources.AddRange(resources);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Resource library seeded with {Count} resources.", resources.Count);
    }
}
