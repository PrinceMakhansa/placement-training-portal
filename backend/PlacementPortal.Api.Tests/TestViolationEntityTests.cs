using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using Xunit;

namespace PlacementPortal.Api.Tests;

public class TestViolationEntityTests
{
    [Fact]
    public void ViolationType_AllConstants_AreValid()
    {
        Assert.True(ViolationType.IsValid("tab-switch"));
        Assert.True(ViolationType.IsValid("fullscreen-exit"));
        Assert.True(ViolationType.IsValid("copy-attempt"));
        Assert.True(ViolationType.IsValid("paste-attempt"));
        Assert.True(ViolationType.IsValid("context-menu"));
        Assert.True(ViolationType.IsValid("devtools"));
        Assert.True(ViolationType.IsValid("other"));
        Assert.True(ViolationType.IsValid("TAB-SWITCH")); // case-insensitive

        Assert.False(ViolationType.IsValid("invalid-type"));
        Assert.False(ViolationType.IsValid(""));
        Assert.False(ViolationType.IsValid(null));
    }

    [Fact]
    public void TestViolation_Defaults_AreSetCorrectly()
    {
        var violation = new TestViolation();

        Assert.Equal(0, violation.Id);
        Assert.Equal(0, violation.AttemptId);
        Assert.Equal(string.Empty, violation.Type);
        Assert.True((DateTime.UtcNow - violation.OccurredAt).TotalSeconds < 5);
    }

    [Fact]
    public void DbContext_ConfiguresTestViolationTable_Correctly()
    {
        var options = new DbContextOptionsBuilder<PlacementPortalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        using var db = new PlacementPortalDbContext(options);
        var entityType = db.Model.FindEntityType(typeof(TestViolation));

        Assert.NotNull(entityType);
        Assert.Equal("test_violation", entityType.GetTableName());

        var typeProp = entityType.FindProperty(nameof(TestViolation.Type));
        Assert.NotNull(typeProp);
        Assert.False(typeProp.IsNullable);
        Assert.Equal(30, typeProp.GetMaxLength());

        var attemptFk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(TestAttempt));
        Assert.NotNull(attemptFk);
        Assert.Equal(DeleteBehavior.Cascade, attemptFk.DeleteBehavior);
    }
}
