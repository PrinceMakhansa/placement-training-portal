using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;

namespace PlacementPortal.Api.Tests;

public class TestAttemptEntityTests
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
    public void AttemptStatus_HasExpectedConstants()
    {
        Assert.Equal("in-progress", AttemptStatus.InProgress);
        Assert.Equal("submitted", AttemptStatus.Submitted);
        Assert.Equal("abandoned", AttemptStatus.Abandoned);

        Assert.Contains(AttemptStatus.InProgress, AttemptStatus.All);
        Assert.Contains(AttemptStatus.Submitted, AttemptStatus.All);
        Assert.Contains(AttemptStatus.Abandoned, AttemptStatus.All);

        Assert.True(AttemptStatus.IsValid("in-progress"));
        Assert.True(AttemptStatus.IsValid("IN-PROGRESS"));
        Assert.False(AttemptStatus.IsValid("unknown"));
    }

    [Fact]
    public void TestAttempt_DefaultPropertiesAreSetOnInstance()
    {
        var attempt = new TestAttempt();

        Assert.Equal(AttemptStatus.InProgress, attempt.Status);
        Assert.False(attempt.IsAutoSubmitted);
        Assert.False(attempt.IsFlagged);
        Assert.Equal(0, attempt.ViolationCount);
        Assert.NotNull(attempt.Answers);
        Assert.Empty(attempt.Answers);
        Assert.True(attempt.StartedAt <= DateTime.UtcNow);
        Assert.Null(attempt.Score);
        Assert.Null(attempt.MaxScore);
        Assert.Null(attempt.SubmittedAt);
    }

    [Fact]
    public void UserAnswer_DefaultPropertiesAreSetOnInstance()
    {
        var answer = new UserAnswer
        {
            Language = "python",
            Code = "print('hello')",
            SelectedOptionIndex = 2,
            ScoreAwarded = 1.00m,
            ExecutionOutput = "[]",
            IsCorrect = true
        };

        Assert.Equal("python", answer.Language);
        Assert.Equal("print('hello')", answer.Code);
        Assert.Equal(2, answer.SelectedOptionIndex);
        Assert.Equal(1.00m, answer.ScoreAwarded);
        Assert.Equal("[]", answer.ExecutionOutput);
        Assert.True(answer.IsCorrect);
        Assert.True(answer.AnsweredAt <= DateTime.UtcNow);
        Assert.True(answer.UpdatedAt <= DateTime.UtcNow);
    }

    [Fact]
    public void TestAttemptEntity_IsConfiguredInDbContext()
    {
        using var context = CreateDbContext();
        var entityType = context.Model.FindEntityType(typeof(TestAttempt));

        Assert.NotNull(entityType);
        Assert.Equal("test_attempt", entityType.GetTableName());

        var pk = entityType.FindPrimaryKey();
        Assert.NotNull(pk);
        Assert.Single(pk.Properties);
        Assert.Equal(nameof(TestAttempt.Id), pk.Properties[0].Name);

        var statusProp = entityType.FindProperty(nameof(TestAttempt.Status))!;
        Assert.False(statusProp.IsNullable);
        Assert.Equal(30, statusProp.GetMaxLength());
        Assert.Equal(AttemptStatus.InProgress, statusProp.GetDefaultValue());

        var scoreProp = entityType.FindProperty(nameof(TestAttempt.Score))!;
        Assert.True(scoreProp.IsNullable);
        Assert.Equal(10, scoreProp.GetPrecision());
        Assert.Equal(2, scoreProp.GetScale());

        var autoSubmittedProp = entityType.FindProperty(nameof(TestAttempt.IsAutoSubmitted))!;
        Assert.False(autoSubmittedProp.IsNullable);
        Assert.Equal(false, autoSubmittedProp.GetDefaultValue());

        var isFlaggedProp = entityType.FindProperty(nameof(TestAttempt.IsFlagged))!;
        Assert.False(isFlaggedProp.IsNullable);
        Assert.Equal(false, isFlaggedProp.GetDefaultValue());

        var violationCountProp = entityType.FindProperty(nameof(TestAttempt.ViolationCount))!;
        Assert.False(violationCountProp.IsNullable);
        Assert.Equal(0, violationCountProp.GetDefaultValue());

        // Check indexes: (UserId, Status) and (TestId, Status)
        var userStatusIndex = entityType.GetIndexes().SingleOrDefault(i =>
            i.Properties.Select(p => p.Name).SequenceEqual([nameof(TestAttempt.UserId), nameof(TestAttempt.Status)]));
        Assert.NotNull(userStatusIndex);
        Assert.Equal("ix_test_attempt_user_id_status", userStatusIndex.GetDatabaseName());

        var testStatusIndex = entityType.GetIndexes().SingleOrDefault(i =>
            i.Properties.Select(p => p.Name).SequenceEqual([nameof(TestAttempt.TestId), nameof(TestAttempt.Status)]));
        Assert.NotNull(testStatusIndex);
        Assert.Equal("ix_test_attempt_test_id_status", testStatusIndex.GetDatabaseName());

        // Check foreign keys
        var testFk = entityType.GetForeignKeys().SingleOrDefault(fk =>
            fk.Properties.Any(p => p.Name == nameof(TestAttempt.TestId)));
        Assert.NotNull(testFk);
        Assert.Equal(typeof(Test), testFk.PrincipalEntityType.ClrType);

        var userFk = entityType.GetForeignKeys().SingleOrDefault(fk =>
            fk.Properties.Any(p => p.Name == nameof(TestAttempt.UserId)));
        Assert.NotNull(userFk);
        Assert.Equal(typeof(User), userFk.PrincipalEntityType.ClrType);
    }

    [Fact]
    public void UserAnswerEntity_IsConfiguredInDbContext()
    {
        using var context = CreateDbContext();
        var entityType = context.Model.FindEntityType(typeof(UserAnswer));

        Assert.NotNull(entityType);
        Assert.Equal("user_answer", entityType.GetTableName());

        var pk = entityType.FindPrimaryKey();
        Assert.NotNull(pk);
        Assert.Single(pk.Properties);
        Assert.Equal(nameof(UserAnswer.Id), pk.Properties[0].Name);

        var scoreAwardedProp = entityType.FindProperty(nameof(UserAnswer.ScoreAwarded))!;
        Assert.True(scoreAwardedProp.IsNullable);
        Assert.Equal(4, scoreAwardedProp.GetPrecision());
        Assert.Equal(2, scoreAwardedProp.GetScale());

        var languageProp = entityType.FindProperty(nameof(UserAnswer.Language))!;
        Assert.True(languageProp.IsNullable);
        Assert.Equal(30, languageProp.GetMaxLength());

        var executionOutputProp = entityType.FindProperty(nameof(UserAnswer.ExecutionOutput))!;
        Assert.True(executionOutputProp.IsNullable);
        Assert.Equal("jsonb", executionOutputProp.GetColumnType());

        // Unique index: (AttemptId, QuestionId)
        var uniqueIndex = entityType.GetIndexes().SingleOrDefault(i =>
            i.IsUnique &&
            i.Properties.Select(p => p.Name).SequenceEqual([nameof(UserAnswer.AttemptId), nameof(UserAnswer.QuestionId)]));
        Assert.NotNull(uniqueIndex);
        Assert.Equal("ix_user_answer_attempt_id_question_id", uniqueIndex.GetDatabaseName());

        // Foreign key to TestAttempt (Cascade)
        var attemptFk = entityType.GetForeignKeys().SingleOrDefault(fk =>
            fk.Properties.Any(p => p.Name == nameof(UserAnswer.AttemptId)));
        Assert.NotNull(attemptFk);
        Assert.Equal(typeof(TestAttempt), attemptFk.PrincipalEntityType.ClrType);
        Assert.Equal(DeleteBehavior.Cascade, attemptFk.DeleteBehavior);

        // Foreign key to Question
        var questionFk = entityType.GetForeignKeys().SingleOrDefault(fk =>
            fk.Properties.Any(p => p.Name == nameof(UserAnswer.QuestionId)));
        Assert.NotNull(questionFk);
        Assert.Equal(typeof(Question), questionFk.PrincipalEntityType.ClrType);
    }

    [Fact]
    public void TestAndUser_HaveNavigationsToTestAttempt()
    {
        using var context = CreateDbContext();

        var testType = context.Model.FindEntityType(typeof(Test))!;
        var testAttemptsNav = testType.FindNavigation(nameof(Test.Attempts));
        Assert.NotNull(testAttemptsNav);
        Assert.True(testAttemptsNav.IsCollection);

        var userType = context.Model.FindEntityType(typeof(User))!;
        var userAttemptsNav = userType.FindNavigation(nameof(User.TestAttempts));
        Assert.NotNull(userAttemptsNav);
        Assert.True(userAttemptsNav.IsCollection);
    }
}
