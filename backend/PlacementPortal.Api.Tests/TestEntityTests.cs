using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;

namespace PlacementPortal.Api.Tests;

public class TestEntityTests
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
    public void TestEntity_IsConfiguredInDbContext()
    {
        using var context = CreateDbContext();
        var entityType = context.Model.FindEntityType(typeof(Test));

        Assert.NotNull(entityType);
        Assert.Equal("test", entityType.GetTableName());
    }

    [Fact]
    public void TestEntity_HasExpectedPrimaryKey()
    {
        using var context = CreateDbContext();
        var entityType = context.Model.FindEntityType(typeof(Test))!;
        var primaryKey = entityType.FindPrimaryKey();

        Assert.NotNull(primaryKey);
        Assert.Single(primaryKey.Properties);
        Assert.Equal(nameof(Test.Id), primaryKey.Properties[0].Name);
    }

    [Fact]
    public void TestEntity_ConfiguresColumnsAndDefaults()
    {
        using var context = CreateDbContext();
        var entityType = context.Model.FindEntityType(typeof(Test))!;

        var createdById = entityType.FindProperty(nameof(Test.CreatedById))!;
        Assert.False(createdById.IsNullable);
        Assert.Equal("created_by_id", createdById.GetColumnName());

        var topics = entityType.FindProperty(nameof(Test.Topics))!;
        Assert.False(topics.IsNullable);
        Assert.Equal("topics", topics.GetColumnName());
        Assert.Equal("jsonb", topics.GetColumnType());

        var type = entityType.FindProperty(nameof(Test.Type))!;
        Assert.False(type.IsNullable);
        Assert.Equal("type", type.GetColumnName());
        Assert.Equal(30, type.GetMaxLength());

        var difficulty = entityType.FindProperty(nameof(Test.Difficulty))!;
        Assert.True(difficulty.IsNullable);
        Assert.Equal("difficulty", difficulty.GetColumnName());
        Assert.Equal(20, difficulty.GetMaxLength());

        var questionCount = entityType.FindProperty(nameof(Test.QuestionCount))!;
        Assert.False(questionCount.IsNullable);
        Assert.Equal("question_count", questionCount.GetColumnName());

        var timeLimit = entityType.FindProperty(nameof(Test.TimeLimitMinutes))!;
        Assert.False(timeLimit.IsNullable);
        Assert.Equal("time_limit_minutes", timeLimit.GetColumnName());

        var mode = entityType.FindProperty(nameof(Test.Mode))!;
        Assert.False(mode.IsNullable);
        Assert.Equal("mode", mode.GetColumnName());
        Assert.Equal(20, mode.GetMaxLength());
        Assert.Equal(TestMode.Normal, mode.GetDefaultValue());

        var createdAt = entityType.FindProperty(nameof(Test.CreatedAt))!;
        Assert.False(createdAt.IsNullable);
        Assert.Equal("created_at", createdAt.GetColumnName());
    }

    [Fact]
    public void TestEntity_HasOwnerForeignKeyToUser()
    {
        using var context = CreateDbContext();
        var entityType = context.Model.FindEntityType(typeof(Test))!;
        var foreignKey = entityType.GetForeignKeys()
            .SingleOrDefault(fk => fk.Properties.Any(p => p.Name == nameof(Test.CreatedById)));

        Assert.NotNull(foreignKey);
        Assert.Equal(typeof(User), foreignKey.PrincipalEntityType.ClrType);
        Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior);
    }

    [Fact]
    public void TestQuestionEntity_HasCompositeKeyAndOrderUniqueness()
    {
        using var context = CreateDbContext();
        var entityType = context.Model.FindEntityType(typeof(TestQuestion));

        Assert.NotNull(entityType);
        Assert.Equal("test_question", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey()!;
        Assert.Equal(
            [nameof(TestQuestion.TestId), nameof(TestQuestion.QuestionId)],
            primaryKey.Properties.Select(p => p.Name).ToArray());

        var orderIndex = entityType.FindProperty(nameof(TestQuestion.OrderIndex))!;
        Assert.False(orderIndex.IsNullable);
        Assert.Equal("order_index", orderIndex.GetColumnName());

        var orderIndexUnique = entityType.GetIndexes().SingleOrDefault(index =>
            index.IsUnique &&
            index.Properties.Select(p => p.Name)
                .SequenceEqual([nameof(TestQuestion.TestId), nameof(TestQuestion.OrderIndex)]));

        Assert.NotNull(orderIndexUnique);
    }

    [Fact]
    public void TestQuestionEntity_CascadesWithTest()
    {
        using var context = CreateDbContext();
        var entityType = context.Model.FindEntityType(typeof(TestQuestion))!;
        var testForeignKey = entityType.GetForeignKeys()
            .Single(fk => fk.Properties.Any(p => p.Name == nameof(TestQuestion.TestId)));

        Assert.Equal(DeleteBehavior.Cascade, testForeignKey.DeleteBehavior);
    }

    [Fact]
    public void TestMode_HasExpectedConstants()
    {
        Assert.Equal("normal", TestMode.Normal);
        Assert.Equal("strict", TestMode.Strict);
        Assert.Contains(TestMode.Normal, TestMode.All);
        Assert.Contains(TestMode.Strict, TestMode.All);
    }

    [Fact]
    public void TestEntity_DefaultsAreSetOnInstance()
    {
        var test = new Test();
        Assert.Equal("[]", test.Topics);
        Assert.Equal(TestMode.Normal, test.Mode);
    }
}
