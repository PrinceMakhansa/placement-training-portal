using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Options;

namespace PlacementPortal.Api.Services;

public class AdminSeeder(
    PlacementPortalDbContext db,
    IOptions<AdminOptions> options,
    ILogger<AdminSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var admin = options.Value;

        if (string.IsNullOrWhiteSpace(admin.Username) || string.IsNullOrWhiteSpace(admin.Password))
        {
            logger.LogWarning(
                "Admin seed skipped: both Admin__Username and Admin__Password must be configured.");
            return;
        }

        var exists = await db.AdminUsers.AnyAsync(user => user.Username == admin.Username, cancellationToken);
        if (exists)
        {
            return;
        }

        db.AdminUsers.Add(new AdminUser
        {
            Username = admin.Username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(admin.Password, workFactor: 12),
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Admin user {Username} seeded.", admin.Username);
    }
}
