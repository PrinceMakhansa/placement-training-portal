using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Dtos.Auth;
using PlacementPortal.Api.Dtos.Session;

namespace PlacementPortal.Api.Services;

public class UserAuthService(PlacementPortalDbContext db, ILogger<UserAuthService> logger)
{
    private static readonly Regex EmailPattern = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public async Task<SessionUserResponse> RegisterAsync(UserRegisterRequest request, CancellationToken cancellationToken)
    {
        var usernameError = NicknameValidator.Validate(request.Username);
        if (usernameError is not null)
        {
            throw new ApiException(ErrorCodes.ValidationError, usernameError, StatusCodes.Status400BadRequest);
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
        {
            throw new ApiException(ErrorCodes.ValidationError, "Password must be at least 6 characters.", StatusCodes.Status400BadRequest);
        }

        string? normalizedEmail = null;
        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            var trimmedEmail = request.Email.Trim();
            if (!EmailPattern.IsMatch(trimmedEmail))
            {
                throw new ApiException(ErrorCodes.ValidationError, "Invalid email address format.", StatusCodes.Status400BadRequest);
            }
            normalizedEmail = trimmedEmail.ToLowerInvariant();
        }

        var normalizedUsername = request.Username.Trim().ToLowerInvariant();
        var isUsernameTaken = await db.Users.AnyAsync(u => u.Nickname.ToLower() == normalizedUsername, cancellationToken);
        if (isUsernameTaken)
        {
            throw new ApiException(ErrorCodes.UsernameTaken, "That username is already taken.", StatusCodes.Status409Conflict);
        }

        if (normalizedEmail is not null)
        {
            var isEmailTaken = await db.Users.AnyAsync(u => u.Email != null && u.Email.ToLower() == normalizedEmail, cancellationToken);
            if (isEmailTaken)
            {
                throw new ApiException(ErrorCodes.Conflict, "That email is already registered.", StatusCodes.Status409Conflict);
            }
        }

        var user = new User
        {
            Nickname = request.Username.Trim(),
            SessionToken = Guid.NewGuid(),
            IsGuest = false,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Email = normalizedEmail,
            CurrentStreak = 0,
            CreatedAt = DateTime.UtcNow
        };

        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            logger.LogWarning("Collision on register for username {Username}", request.Username);
            throw new ApiException(ErrorCodes.UsernameTaken, "That username is already taken.", StatusCodes.Status409Conflict);
        }

        return new SessionUserResponse(user.Id, user.Nickname, user.SessionToken, user.IsGuest);
    }

    public async Task<SessionUserResponse> LoginAsync(UserLoginRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new ApiException(ErrorCodes.ValidationError, "Username and password are required.", StatusCodes.Status400BadRequest);
        }

        var normalized = request.Username.Trim().ToLowerInvariant();
        var user = await db.Users
            .FirstOrDefaultAsync(u => u.Nickname.ToLower() == normalized, cancellationToken);

        if (user is null || user.IsGuest || string.IsNullOrEmpty(user.PasswordHash) || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            throw new ApiException(ErrorCodes.Unauthorized, "Invalid username or password.", StatusCodes.Status401Unauthorized);
        }

        return new SessionUserResponse(user.Id, user.Nickname, user.SessionToken, user.IsGuest);
    }

    public async Task<SessionUserResponse> UpgradeAsync(User currentUser, UserUpgradeRequest request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsGuest)
        {
            throw new ApiException(ErrorCodes.ValidationError, "User is already a permanent account.", StatusCodes.Status400BadRequest);
        }

        var usernameError = NicknameValidator.Validate(request.Username);
        if (usernameError is not null)
        {
            throw new ApiException(ErrorCodes.ValidationError, usernameError, StatusCodes.Status400BadRequest);
        }

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
        {
            throw new ApiException(ErrorCodes.ValidationError, "Password must be at least 6 characters.", StatusCodes.Status400BadRequest);
        }

        string? normalizedEmail = null;
        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            var trimmedEmail = request.Email.Trim();
            if (!EmailPattern.IsMatch(trimmedEmail))
            {
                throw new ApiException(ErrorCodes.ValidationError, "Invalid email address format.", StatusCodes.Status400BadRequest);
            }
            normalizedEmail = trimmedEmail.ToLowerInvariant();
        }

        var normalizedUsername = request.Username.Trim().ToLowerInvariant();
        var isUsernameTaken = await db.Users.AnyAsync(u => u.Id != currentUser.Id && u.Nickname.ToLower() == normalizedUsername, cancellationToken);
        if (isUsernameTaken)
        {
            throw new ApiException(ErrorCodes.UsernameTaken, "That username is already taken.", StatusCodes.Status409Conflict);
        }

        if (normalizedEmail is not null)
        {
            var isEmailTaken = await db.Users.AnyAsync(u => u.Id != currentUser.Id && u.Email != null && u.Email.ToLower() == normalizedEmail, cancellationToken);
            if (isEmailTaken)
            {
                throw new ApiException(ErrorCodes.Conflict, "That email is already registered.", StatusCodes.Status409Conflict);
            }
        }

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == currentUser.Id, cancellationToken);
        if (user is null)
        {
            throw new ApiException(ErrorCodes.NotFound, "User not found.", StatusCodes.Status404NotFound);
        }

        if (!user.IsGuest)
        {
            throw new ApiException(ErrorCodes.ValidationError, "User is already a permanent account.", StatusCodes.Status400BadRequest);
        }

        user.Nickname = request.Username.Trim();
        user.IsGuest = false;
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);
        user.Email = normalizedEmail;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            logger.LogWarning("Collision on upgrading user {UserId} to {Username}", currentUser.Id, request.Username);
            throw new ApiException(ErrorCodes.UsernameTaken, "That username is already taken.", StatusCodes.Status409Conflict);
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
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: "23505" })
        {
            logger.LogWarning("Collision on guest create for nickname {Nickname}", nickname);
            throw new ApiException(ErrorCodes.NicknameTaken, "That nickname is already taken.", StatusCodes.Status409Conflict);
        }

        return new SessionUserResponse(user.Id, user.Nickname, user.SessionToken, user.IsGuest);
    }
}
