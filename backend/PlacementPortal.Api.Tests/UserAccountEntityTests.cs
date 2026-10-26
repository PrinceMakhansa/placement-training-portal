using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;

namespace PlacementPortal.Api.Tests;

public class UserAccountEntityTests
{
    private static PlacementPortalDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<PlacementPortalDbContext>()
            .UseNpgsql("Host=localhost;Database=test;Username=postgres;Password=postgres")
            .UseSnakeCaseNamingConvention()
            .Options;

        return new PlacementPortalDbContext(options);
    }

    [Fact]
    public void User_DefaultsToGuest_AndSupportsCredentials()
    {
        var user = new User { Nickname = "test_user", SessionToken = Guid.NewGuid() };
        Assert.True(user.IsGuest);
        Assert.Null(user.PasswordHash);
        Assert.Null(user.Email);

        user.IsGuest = false;
        user.PasswordHash = "hashed_pw";
        user.Email = "student@example.com";
        Assert.False(user.IsGuest);
        Assert.Equal("hashed_pw", user.PasswordHash);
        Assert.Equal("student@example.com", user.Email);
    }

    [Fact]
    public void UserEntity_ConfiguresAccountColumnsCorrectly()
    {
        using var context = CreateDbContext();
        var entityType = context.Model.FindEntityType(typeof(User))!;

        var isGuest = entityType.FindProperty(nameof(User.IsGuest))!;
        Assert.False(isGuest.IsNullable);
        Assert.Equal(true, isGuest.GetDefaultValue());

        var passwordHash = entityType.FindProperty(nameof(User.PasswordHash))!;
        Assert.True(passwordHash.IsNullable);
        Assert.Equal(255, passwordHash.GetMaxLength());

        var email = entityType.FindProperty(nameof(User.Email))!;
        Assert.True(email.IsNullable);
        Assert.Equal(255, email.GetMaxLength());

        var emailIndex = entityType.GetIndexes().FirstOrDefault(i => i.Properties.Any(p => p.Name == nameof(User.Email)));
        Assert.NotNull(emailIndex);
        Assert.True(emailIndex.IsUnique);
        Assert.Equal("email IS NOT NULL", emailIndex.GetFilter());
    }
}
