using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;

namespace PlacementPortal.Api.Tests;

public class QuestionEntityTests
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
    public void QuestionEntity_IsConfiguredInDbContext()
    {
        using var context = CreateDbContext();
        var entityType = context.Model.FindEntityType(typeof(Question));

        Assert.NotNull(entityType);
        Assert.Equal("question", entityType.GetTableName());
    }

    [Fact]
    public void QuestionEntity_HasExpectedPrimaryKey()
    {
        using var context = CreateDbContext();
        var entityType = context.Model.FindEntityType(typeof(Question))!;
        var primaryKey = entityType.FindPrimaryKey();

        Assert.NotNull(primaryKey);
        Assert.Single(primaryKey.Properties);
        Assert.Equal(nameof(Question.Id), primaryKey.Properties[0].Name);
    }

    [Fact]
    public void QuestionEntity_ConfiguresRequiredAndOptionalColumnsCorrectly()
    {
        using var context = CreateDbContext();
        var entityType = context.Model.FindEntityType(typeof(Question))!;

        var title = entityType.FindProperty(nameof(Question.Title))!;
        Assert.False(title.IsNullable);
        Assert.Equal(200, title.GetMaxLength());
        Assert.Equal("title", title.GetColumnName());

        var type = entityType.FindProperty(nameof(Question.Type))!;
        Assert.False(type.IsNullable);
        Assert.Equal(30, type.GetMaxLength());
        Assert.Equal("type", type.GetColumnName());

        var topic = entityType.FindProperty(nameof(Question.Topic))!;
        Assert.False(topic.IsNullable);
        Assert.Equal(50, topic.GetMaxLength());
        Assert.Equal("topic", topic.GetColumnName());

        var difficulty = entityType.FindProperty(nameof(Question.Difficulty))!;
        Assert.False(difficulty.IsNullable);
        Assert.Equal(20, difficulty.GetMaxLength());
        Assert.Equal("difficulty", difficulty.GetColumnName());

        var statement = entityType.FindProperty(nameof(Question.Statement))!;
        Assert.False(statement.IsNullable);
        Assert.Equal("statement", statement.GetColumnName());
        Assert.Equal("text", statement.GetColumnType());

        var options = entityType.FindProperty(nameof(Question.Options))!;
        Assert.True(options.IsNullable);
        Assert.Equal("options", options.GetColumnName());
        Assert.Equal("jsonb", options.GetColumnType());

        var correctOptionIndex = entityType.FindProperty(nameof(Question.CorrectOptionIndex))!;
        Assert.True(correctOptionIndex.IsNullable);
        Assert.Equal("correct_option_index", correctOptionIndex.GetColumnName());

        var language = entityType.FindProperty(nameof(Question.Language))!;
        Assert.True(language.IsNullable);
        Assert.Equal(30, language.GetMaxLength());
        Assert.Equal("language", language.GetColumnName());

        var starterCode = entityType.FindProperty(nameof(Question.StarterCode))!;
        Assert.True(starterCode.IsNullable);
        Assert.Equal("starter_code", starterCode.GetColumnName());
        Assert.Equal("text", starterCode.GetColumnType());

        var testCases = entityType.FindProperty(nameof(Question.TestCases))!;
        Assert.True(testCases.IsNullable);
        Assert.Equal("test_cases", testCases.GetColumnName());
        Assert.Equal("jsonb", testCases.GetColumnType());

        var expectedPoints = entityType.FindProperty(nameof(Question.ExpectedPoints))!;
        Assert.True(expectedPoints.IsNullable);
        Assert.Equal("expected_points", expectedPoints.GetColumnName());
        Assert.Equal("jsonb", expectedPoints.GetColumnType());

        var explanation = entityType.FindProperty(nameof(Question.Explanation))!;
        Assert.True(explanation.IsNullable);
        Assert.Equal("explanation", explanation.GetColumnName());
        Assert.Equal("text", explanation.GetColumnType());

        var status = entityType.FindProperty(nameof(Question.Status))!;
        Assert.False(status.IsNullable);
        Assert.Equal(30, status.GetMaxLength());
        Assert.Equal("status", status.GetColumnName());
        Assert.Equal(QuestionStatus.Approved, status.GetDefaultValue());

        var source = entityType.FindProperty(nameof(Question.Source))!;
        Assert.False(source.IsNullable);
        Assert.Equal(30, source.GetMaxLength());
        Assert.Equal("source", source.GetColumnName());
        Assert.Equal(QuestionSource.Admin, source.GetDefaultValue());

        var createdAt = entityType.FindProperty(nameof(Question.CreatedAt))!;
        Assert.False(createdAt.IsNullable);
        Assert.Equal("created_at", createdAt.GetColumnName());

        var updatedAt = entityType.FindProperty(nameof(Question.UpdatedAt))!;
        Assert.False(updatedAt.IsNullable);
        Assert.Equal("updated_at", updatedAt.GetColumnName());
    }

    [Fact]
    public void QuestionEntity_HasExpectedIndexes()
    {
        using var context = CreateDbContext();
        var entityType = context.Model.FindEntityType(typeof(Question))!;
        var indexes = entityType.GetIndexes().ToList();

        var compoundIndex = indexes.FirstOrDefault(i =>
            i.Properties.Count == 4 &&
            i.Properties.Select(p => p.Name).SequenceEqual([
                nameof(Question.Status),
                nameof(Question.Type),
                nameof(Question.Topic),
                nameof(Question.Difficulty)
            ]));
        Assert.NotNull(compoundIndex);
        Assert.Equal("ix_question_status_type_topic_difficulty", compoundIndex.GetDatabaseName());

        var statusIndex = indexes.FirstOrDefault(i =>
            i.Properties.Count == 1 &&
            i.Properties[0].Name == nameof(Question.Status));
        Assert.NotNull(statusIndex);
        Assert.Equal("ix_question_status", statusIndex.GetDatabaseName());
    }

    [Fact]
    public void QuestionEnums_HaveExpectedConstants()
    {
        Assert.Equal("mcq", QuestionType.Mcq);
        Assert.Equal("coding", QuestionType.Coding);
        Assert.Equal("interview-prompt", QuestionType.InterviewPrompt);
        Assert.Contains(QuestionType.Mcq, QuestionType.All);
        Assert.Contains(QuestionType.Coding, QuestionType.All);
        Assert.Contains(QuestionType.InterviewPrompt, QuestionType.All);

        Assert.Equal("approved", QuestionStatus.Approved);
        Assert.Equal("pending", QuestionStatus.Pending);
        Assert.Equal("rejected", QuestionStatus.Rejected);
        Assert.Contains(QuestionStatus.Approved, QuestionStatus.All);
        Assert.Contains(QuestionStatus.Pending, QuestionStatus.All);
        Assert.Contains(QuestionStatus.Rejected, QuestionStatus.All);

        Assert.Equal("admin", QuestionSource.Admin);
        Assert.Equal("community", QuestionSource.Community);
        Assert.Contains(QuestionSource.Admin, QuestionSource.All);
        Assert.Contains(QuestionSource.Community, QuestionSource.All);

        Assert.Equal("easy", Difficulty.Easy);
        Assert.Equal("medium", Difficulty.Medium);
        Assert.Equal("hard", Difficulty.Hard);
        Assert.Contains(Difficulty.Easy, Difficulty.All);
        Assert.Contains(Difficulty.Medium, Difficulty.All);
        Assert.Contains(Difficulty.Hard, Difficulty.All);
    }

    [Fact]
    public void QuestionEntity_DefaultsAreSetOnInstance()
    {
        var question = new Question();
        Assert.Equal(QuestionStatus.Approved, question.Status);
        Assert.Equal(QuestionSource.Admin, question.Source);
    }
}
