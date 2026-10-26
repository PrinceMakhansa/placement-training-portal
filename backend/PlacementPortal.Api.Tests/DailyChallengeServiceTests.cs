using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Tests;

public class StreakCalculatorTests
{
    private static readonly DateOnly Today = new(2026, 10, 26);

    [Fact]
    public void Yesterday_AdvancesStreak() =>
        Assert.Equal(4, StreakCalculator.Advance(3, Today.AddDays(-1), Today));

    [Fact]
    public void GapOfTwoDays_ResetsToOne() =>
        Assert.Equal(1, StreakCalculator.Advance(9, Today.AddDays(-2), Today));

    [Fact]
    public void AlreadyAnsweredToday_LeavesStreakUnchanged() =>
        Assert.Equal(9, StreakCalculator.Advance(9, Today, Today));

    [Fact]
    public void NeverAnswered_StartsAtOne() =>
        Assert.Equal(1, StreakCalculator.Advance(0, null, Today));

    [Fact]
    public void Effective_KeepsStreakAnsweredTodayOrYesterday() =>
        Assert.Equal(9, StreakCalculator.Effective(9, Today, Today));

    [Fact]
    public void Effective_KeepsStreakAnsweredYesterday() =>
        Assert.Equal(9, StreakCalculator.Effective(9, Today.AddDays(-1), Today));

    [Fact]
    public void Effective_LapsedStreakShowsZero() =>
        Assert.Equal(0, StreakCalculator.Effective(9, Today.AddDays(-3), Today));

    [Fact]
    public void Effective_NoHistoryShowsZero() =>
        Assert.Equal(0, StreakCalculator.Effective(0, null, Today));
}

public class DailyChallengeServiceTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private static PlacementPortalDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<PlacementPortalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new PlacementPortalDbContext(options);
    }

    private static async Task<User> SeedUserAsync(
        PlacementPortalDbContext db,
        string nickname = "student",
        int streak = 0,
        DateOnly? lastStreakDate = null)
    {
        var user = new User
        {
            Nickname = nickname,
            SessionToken = Guid.NewGuid(),
            CurrentStreak = streak,
            LastStreakDate = lastStreakDate,
            CreatedAt = DateTime.UtcNow
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private static async Task<Question> SeedMcqAsync(
        PlacementPortalDbContext db,
        string title,
        int correctIndex = 2,
        string status = QuestionStatus.Approved)
    {
        var question = new Question
        {
            Title = title,
            Type = QuestionType.Mcq,
            Topic = TopicConstants.Dsa,
            Difficulty = Difficulty.Easy,
            Statement = $"{title} statement",
            Options = JsonSerializer.Serialize(new[] { "A", "B", "C", "D" }, JsonOptions),
            CorrectOptionIndex = correctIndex,
            Explanation = $"{title} explanation",
            Status = status,
            Source = QuestionSource.Admin,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.Questions.Add(question);
        await db.SaveChangesAsync();
        return question;
    }

    [Fact]
    public async Task GetToday_CreatesOneChallengeSharedByAllUsers()
    {
        using var db = CreateDbContext();
        var sut = new DailyChallengeService(db);
        var alice = await SeedUserAsync(db, "alice");
        var bob = await SeedUserAsync(db, "bob");
        await SeedMcqAsync(db, "q1");
        await SeedMcqAsync(db, "q2");

        var aliceView = await sut.GetTodayAsync(alice.Id);
        var bobView = await sut.GetTodayAsync(bob.Id);

        Assert.False(aliceView.CompletedToday);
        Assert.Equal(aliceView.Question.Id, bobView.Question.Id);
        Assert.Equal(4, aliceView.Question.Options.Count);
        Assert.Null(aliceView.CorrectOptionIndex);
        Assert.Null(aliceView.Explanation);
        Assert.Single(db.DailyChallenges);
    }

    [Fact]
    public async Task Answer_Correct_AdvancesStreakAndRevealsExplanation()
    {
        using var db = CreateDbContext();
        var sut = new DailyChallengeService(db);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var user = await SeedUserAsync(db, "alice", streak: 5, lastStreakDate: today.AddDays(-1));
        await SeedMcqAsync(db, "q1", correctIndex: 2);

        var result = await sut.AnswerAsync(user.Id, new DailyAnswerRequest(2));

        Assert.True(result.WasCorrect);
        Assert.Equal(2, result.CorrectOptionIndex);
        Assert.Equal("q1 explanation", result.Explanation);
        Assert.Equal(6, result.CurrentStreak);

        var view = await sut.GetTodayAsync(user.Id);
        Assert.True(view.CompletedToday);
        Assert.True(view.WasCorrect);
        Assert.Equal(2, view.SelectedOptionIndex);
        Assert.Equal(2, view.CorrectOptionIndex);
        Assert.Equal(6, view.CurrentStreak);

        var stored = await db.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id);
        Assert.Equal(6, stored.CurrentStreak);
        Assert.Equal(today, stored.LastStreakDate);
    }

    [Fact]
    public async Task Answer_Wrong_StillAdvancesParticipationStreak()
    {
        using var db = CreateDbContext();
        var sut = new DailyChallengeService(db);
        var user = await SeedUserAsync(db, "alice", streak: 2, lastStreakDate: DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-3));
        await SeedMcqAsync(db, "q1", correctIndex: 1);

        var result = await sut.AnswerAsync(user.Id, new DailyAnswerRequest(3));

        Assert.False(result.WasCorrect);
        Assert.Equal(1, result.CorrectOptionIndex);
        Assert.Equal(1, result.CurrentStreak);
    }

    [Fact]
    public async Task Answer_TwiceSameDay_Returns409AlreadyAnswered()
    {
        using var db = CreateDbContext();
        var sut = new DailyChallengeService(db);
        var user = await SeedUserAsync(db);
        await SeedMcqAsync(db, "q1");

        await sut.AnswerAsync(user.Id, new DailyAnswerRequest(0));

        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            sut.AnswerAsync(user.Id, new DailyAnswerRequest(2)));

        Assert.Equal(409, ex.StatusCode);
        Assert.Equal(ErrorCodes.AlreadyAnswered, ex.Code);
    }

    [Fact]
    public async Task Answer_OutOfRangeOption_Returns400ValidationError()
    {
        using var db = CreateDbContext();
        var sut = new DailyChallengeService(db);
        var user = await SeedUserAsync(db);
        await SeedMcqAsync(db, "q1");

        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            sut.AnswerAsync(user.Id, new DailyAnswerRequest(9)));

        Assert.Equal(400, ex.StatusCode);
        Assert.Equal(ErrorCodes.ValidationError, ex.Code);
    }

    [Fact]
    public async Task GetToday_AvoidsQuestionsUsedInTheLastFortnight()
    {
        using var db = CreateDbContext();
        var sut = new DailyChallengeService(db);
        var user = await SeedUserAsync(db);
        var recent = await SeedMcqAsync(db, "recent");
        var fresh = await SeedMcqAsync(db, "fresh");

        db.DailyChallenges.Add(new DailyChallenge
        {
            ChallengeDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-2),
            QuestionId = recent.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-2)
        });
        await db.SaveChangesAsync();

        var view = await sut.GetTodayAsync(user.Id);

        Assert.Equal(fresh.Id, view.Question.Id);
    }

    [Fact]
    public async Task GetToday_WithNoApprovedMcq_Returns409Conflict()
    {
        using var db = CreateDbContext();
        var sut = new DailyChallengeService(db);
        var user = await SeedUserAsync(db);

        await SeedMcqAsync(db, "pending", status: QuestionStatus.Pending);
        db.Questions.Add(new Question
        {
            Title = "coding",
            Type = QuestionType.Coding,
            Topic = TopicConstants.Coding,
            Difficulty = Difficulty.Easy,
            Statement = "code",
            Language = "javascript",
            Status = QuestionStatus.Approved,
            Source = QuestionSource.Admin,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<ApiException>(() => sut.GetTodayAsync(user.Id));

        Assert.Equal(409, ex.StatusCode);
        Assert.Equal(ErrorCodes.Conflict, ex.Code);
    }
}
