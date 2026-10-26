using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Tests;

public class StatsServiceTests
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

    private static async Task<User> SeedUserAsync(PlacementPortalDbContext db, string nickname = "student1")
    {
        var user = new User
        {
            Nickname = nickname,
            SessionToken = Guid.NewGuid(),
            CurrentStreak = 0,
            CreatedAt = DateTime.UtcNow
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private static async Task<Question> SeedQuestionAsync(
        PlacementPortalDbContext db,
        string topic,
        string type = QuestionType.Mcq)
    {
        var question = new Question
        {
            Title = $"Question {topic}",
            Type = type,
            Topic = topic,
            Difficulty = Difficulty.Easy,
            Statement = "Statement",
            Options = type == QuestionType.Mcq ? JsonSerializer.Serialize(new[] { "A", "B" }) : null,
            CorrectOptionIndex = type == QuestionType.Mcq ? 0 : null,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.Questions.Add(question);
        await db.SaveChangesAsync();
        return question;
    }

    private static async Task<TestAttempt> SeedAttemptAsync(
        PlacementPortalDbContext db,
        User user,
        string status,
        decimal? score = null,
        int? maxScore = null,
        IEnumerable<string>? topics = null,
        string mode = TestMode.Normal,
        string type = QuestionType.Mcq,
        DateTime? startedAt = null,
        DateTime? submittedAt = null)
    {
        var test = new Test
        {
            CreatedById = user.Id,
            Topics = JsonSerializer.Serialize(topics ?? new[] { TopicConstants.Dsa }, JsonOptions),
            Type = type,
            Difficulty = null,
            QuestionCount = 5,
            TimeLimitMinutes = 30,
            Mode = mode,
            CreatedAt = DateTime.UtcNow
        };

        db.Tests.Add(test);
        await db.SaveChangesAsync();

        var attempt = new TestAttempt
        {
            TestId = test.Id,
            UserId = user.Id,
            Status = status,
            Score = score,
            MaxScore = maxScore,
            StartedAt = startedAt ?? DateTime.UtcNow.AddMinutes(-20),
            ExpiresAt = (startedAt ?? DateTime.UtcNow.AddMinutes(-20)).AddMinutes(30),
            SubmittedAt = submittedAt,
            Test = test
        };

        db.TestAttempts.Add(attempt);
        await db.SaveChangesAsync();
        return attempt;
    }

    private static async Task SeedAnswerAsync(
        PlacementPortalDbContext db,
        TestAttempt attempt,
        Question question,
        bool? isCorrect,
        bool answered = true)
    {
        db.UserAnswers.Add(new UserAnswer
        {
            AttemptId = attempt.Id,
            QuestionId = question.Id,
            SelectedOptionIndex = answered ? 0 : null,
            Code = answered && question.Type == QuestionType.Coding ? "code" : null,
            IsCorrect = isCorrect,
            ScoreAwarded = isCorrect == true ? 1m : 0m,
            Attempt = attempt,
            Question = question,
            AnsweredAt = DateTime.UtcNow.AddMinutes(-10),
            UpdatedAt = DateTime.UtcNow.AddMinutes(-10)
        });

        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task GetStats_ComputesAggregatesAndPerTopicAccuracy()
    {
        using var db = CreateDbContext();
        var sut = new StatsService(db);

        var user = await SeedUserAsync(db);
        var dsa = await SeedQuestionAsync(db, TopicConstants.Dsa);
        var dsa2 = await SeedQuestionAsync(db, TopicConstants.Dsa);
        var aptitude = await SeedQuestionAsync(db, TopicConstants.Aptitude);
        var coding = await SeedQuestionAsync(db, TopicConstants.Coding, QuestionType.Coding);

        var attemptA = await SeedAttemptAsync(
            db, user, AttemptStatus.Submitted, score: 3m, maxScore: 4,
            topics: [TopicConstants.Dsa, TopicConstants.Aptitude],
            startedAt: DateTime.UtcNow.AddHours(-3),
            submittedAt: DateTime.UtcNow.AddHours(-2));

        await SeedAnswerAsync(db, attemptA, dsa, isCorrect: true);
        await SeedAnswerAsync(db, attemptA, dsa2, isCorrect: false);
        await SeedAnswerAsync(db, attemptA, aptitude, isCorrect: true);

        var attemptB = await SeedAttemptAsync(
            db, user, AttemptStatus.Submitted, score: 2m, maxScore: 4,
            topics: [TopicConstants.Dsa, TopicConstants.Coding],
            startedAt: DateTime.UtcNow.AddHours(-1),
            submittedAt: DateTime.UtcNow.AddMinutes(-30));

        await SeedAnswerAsync(db, attemptB, dsa, isCorrect: true);
        await SeedAnswerAsync(db, attemptB, dsa2, isCorrect: false);
        await SeedAnswerAsync(db, attemptB, coding, isCorrect: false);

        // Unanswered placeholder created at submit time must not count as attempted.
        await SeedAnswerAsync(db, attemptB, aptitude, isCorrect: false, answered: false);

        // In-progress and abandoned attempts are excluded from stats.
        var inProgress = await SeedAttemptAsync(db, user, AttemptStatus.InProgress);
        await SeedAnswerAsync(db, inProgress, dsa, isCorrect: true);

        var abandoned = await SeedAttemptAsync(db, user, AttemptStatus.Abandoned);
        await SeedAnswerAsync(db, abandoned, dsa, isCorrect: true);

        var stats = await sut.GetStatsAsync(user.Id);

        Assert.Equal(2, stats.AttemptsTotal);
        Assert.Equal(6, stats.QuestionsAnswered);
        Assert.Equal(3, stats.CorrectCount);
        Assert.Equal(62.5, stats.AvgScorePercent);
        Assert.Equal(75.0, stats.BestScorePercent);

        var dsaStat = stats.PerTopic.Single(t => t.Topic == TopicConstants.Dsa);
        Assert.Equal(4, dsaStat.Attempted);
        Assert.Equal(2, dsaStat.Correct);
        Assert.Equal(50.0, dsaStat.AccuracyPercent);

        var aptitudeStat = stats.PerTopic.Single(t => t.Topic == TopicConstants.Aptitude);
        Assert.Equal(1, aptitudeStat.Attempted);
        Assert.Equal(1, aptitudeStat.Correct);
        Assert.Equal(100.0, aptitudeStat.AccuracyPercent);

        var codingStat = stats.PerTopic.Single(t => t.Topic == TopicConstants.Coding);
        Assert.Equal(1, codingStat.Attempted);
        Assert.Equal(0, codingStat.Correct);
        Assert.Equal(0.0, codingStat.AccuracyPercent);

        Assert.Equal(2, stats.RecentAttempts.Count);
        Assert.Equal(attemptB.Id, stats.RecentAttempts[0].Id);
    }

    [Fact]
    public async Task GetStats_WithNoAttempts_ReturnsZeroedStats()
    {
        using var db = CreateDbContext();
        var sut = new StatsService(db);
        var user = await SeedUserAsync(db);

        var stats = await sut.GetStatsAsync(user.Id);

        Assert.Equal(0, stats.AttemptsTotal);
        Assert.Equal(0, stats.QuestionsAnswered);
        Assert.Equal(0.0, stats.AvgScorePercent);
        Assert.Empty(stats.PerTopic);
        Assert.Empty(stats.RecentAttempts);
    }

    [Fact]
    public async Task GetAttemptHistory_ExcludesInProgressAndPaginatesNewestFirst()
    {
        using var db = CreateDbContext();
        var sut = new StatsService(db);
        var user = await SeedUserAsync(db);

        var old = await SeedAttemptAsync(
            db, user, AttemptStatus.Submitted, score: 5m, maxScore: 10, mode: TestMode.Strict,
            startedAt: DateTime.UtcNow.AddDays(-2), submittedAt: DateTime.UtcNow.AddDays(-2).AddMinutes(14));
        var recent = await SeedAttemptAsync(
            db, user, AttemptStatus.Submitted, score: 8m, maxScore: 10,
            startedAt: DateTime.UtcNow.AddHours(-1), submittedAt: DateTime.UtcNow.AddMinutes(-40));
        await SeedAttemptAsync(db, user, AttemptStatus.InProgress);
        await SeedAttemptAsync(db, user, AttemptStatus.Abandoned, startedAt: DateTime.UtcNow.AddMinutes(-5));

        var (items, total) = await sut.GetAttemptHistoryAsync(user.Id, page: 1, pageSize: 1);

        Assert.Equal(2, total);
        Assert.Single(items);
        Assert.Equal(recent.Id, items[0].Id);
        Assert.Equal(14, (await sut.GetAttemptHistoryAsync(user.Id, 1, 10)).Items.Single(i => i.Id == old.Id).TimeTakenMinutes);
        Assert.Equal(TestMode.Strict, (await sut.GetAttemptHistoryAsync(user.Id, 1, 10)).Items.Single(i => i.Id == old.Id).Mode);
        Assert.False(items[0].Flagged);
    }
}
