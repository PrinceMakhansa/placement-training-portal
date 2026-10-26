using Microsoft.EntityFrameworkCore;
using Npgsql;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Dtos.Session;

namespace PlacementPortal.Api.Services;

public class SessionService(PlacementPortalDbContext db, ILogger<SessionService> logger)
{
    public async Task<SessionUserResponse> CreateAsync(string nickname, CancellationToken cancellationToken)
    {
        var validationError = NicknameValidator.Validate(nickname);
        if (validationError is not null)
        {
            throw new ApiException(ErrorCodes.ValidationError, validationError, StatusCodes.Status400BadRequest);
        }

        var normalized = nickname.ToLowerInvariant();
        var isTaken = await db.Users.AnyAsync(user => user.Nickname.ToLower() == normalized, cancellationToken);
        if (isTaken)
        {
            throw new ApiException(ErrorCodes.NicknameTaken, "That nickname is already taken.", StatusCodes.Status409Conflict);
        }

        var user = new User
        {
            Nickname = nickname,
            SessionToken = Guid.NewGuid(),
            IsGuest = true,
            CurrentStreak = 0,
            LastStreakDate = null,
            CreatedAt = DateTime.UtcNow
        };

        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: "23505" })
        {
            logger.LogWarning("Nickname {Nickname} collided on insert; treating as taken.", nickname);
            throw new ApiException(ErrorCodes.NicknameTaken, "That nickname is already taken.", StatusCodes.Status409Conflict);
        }

        return new SessionUserResponse(user.Id, user.Nickname, user.SessionToken, user.IsGuest);
    }

    public async Task<SessionUserResponse> CreateGuestAsync(string? requestedNickname, CancellationToken cancellationToken)
    {
        string nickname;

        if (string.IsNullOrWhiteSpace(requestedNickname))
        {
            var attempts = 0;
            do
            {
                nickname = RandomNicknameGenerator.Generate();
                var lower = nickname.ToLowerInvariant();
                var exists = await db.Users.AnyAsync(u => u.Nickname.ToLower() == lower, cancellationToken);
                if (!exists)
                {
                    break;
                }
                attempts++;
            } while (attempts < 10);
        }
        else
        {
            var validationError = NicknameValidator.Validate(requestedNickname);
            if (validationError is not null)
            {
                throw new ApiException(ErrorCodes.ValidationError, validationError, StatusCodes.Status400BadRequest);
            }

            var normalized = requestedNickname.ToLowerInvariant();
            var isTaken = await db.Users.AnyAsync(u => u.Nickname.ToLower() == normalized, cancellationToken);
            if (isTaken)
            {
                throw new ApiException(ErrorCodes.NicknameTaken, "That nickname is already taken.", StatusCodes.Status409Conflict);
            }

            nickname = requestedNickname;
        }

        var user = new User
        {
            Nickname = nickname,
            SessionToken = Guid.NewGuid(),
            IsGuest = true,
            CurrentStreak = 0,
            LastStreakDate = null,
            CreatedAt = DateTime.UtcNow
        };

        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: "23505" })
        {
            logger.LogWarning("Nickname {Nickname} collided on insert; treating as taken.", nickname);
            throw new ApiException(ErrorCodes.NicknameTaken, "That nickname is already taken.", StatusCodes.Status409Conflict);
        }

        return new SessionUserResponse(user.Id, user.Nickname, user.SessionToken, user.IsGuest);
    }

    public async Task<SessionMeResponse?> GetByTokenAsync(Guid token, CancellationToken cancellationToken)
    {
        return await db.Users
            .AsNoTracking()
            .Where(user => user.SessionToken == token)
            .Select(user => new SessionMeResponse(
                user.Id,
                user.Nickname,
                user.CurrentStreak,
                user.LastStreakDate,
                user.CreatedAt,
                user.IsGuest))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
