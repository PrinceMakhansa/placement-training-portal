using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Tests;

public class LeaderboardServiceTests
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

    private static async Task<User> SeedUserAsync(PlacementPortalDbContext db, string nickname)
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

    private static async Task AddAttemptAsync(
        PlacementPortalDbContext db,
        User user,
        decimal score,
        DateTime submittedAt,
        string[]? topics = null,
        string mode = TestMode.Normal,
        string status = AttemptStatus.Submitted,
        bool flagged = false)
    {
        var test = new Test
        {
            CreatedById = user.Id,
            Topics = JsonSerializer.Serialize(topics ?? [TopicConstants.Dsa], JsonOptions),
            Type = QuestionType.Mcq,
            Difficulty = null,
            QuestionCount = 5,
            TimeLimitMinutes = 20,
            Mode = mode,
            CreatedAt = submittedAt.AddMinutes(-20)
        };

        db.Tests.Add(test);
        await db.SaveChangesAsync();

        db.TestAttempts.Add(new TestAttempt
        {
            TestId = test.Id,
            UserId = user.Id,
            Status = status,
            Score = score,
            MaxScore = 10,
            IsFlagged = flagged,
            StartedAt = submittedAt.AddMinutes(-15),
            ExpiresAt = submittedAt.AddMinutes(15),
            SubmittedAt = status == AttemptStatus.Submitted ? submittedAt : null
        });

        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task GetLeaderboard_RanksByScoreThenEarliestSubmission()
    {
        using var db = CreateDbContext();
        var sut = new LeaderboardService(db);

        var alice = await SeedUserAsync(db, "alice");
        var bob = await SeedUserAsync(db, "bob");
        var carol = await SeedUserAsync(db, "carol");

        // alice + bob tie at 15; bob wins the tie on higher average accuracy.
        await AddAttemptAsync(db, alice, 10m, DateTime.UtcNow.AddHours(-5));
        await AddAttemptAsync(db, alice, 5m, DateTime.UtcNow.AddHours(-4));
        await AddAttemptAsync(db, bob, 15m, DateTime.UtcNow.AddHours(-3));
        await AddAttemptAsync(db, carol, 20m, DateTime.UtcNow.AddHours(-2));

        var result = await sut.GetLeaderboardAsync("all", "all", "all", "alice");

        Assert.Equal(3, result.Entries.Count);
        Assert.Equal("carol", result.Entries[0].Nickname);
        Assert.Equal("bob", result.Entries[1].Nickname);
        Assert.Equal("alice", result.Entries[2].Nickname);
        Assert.Equal(15m, result.Entries[1].Score);
        Assert.Equal(2, result.Entries[2].AttemptCount);
        Assert.Equal(75m, result.Entries[2].AverageAccuracyPercent);
        Assert.Equal(3, result.YourRank?.Rank);
        Assert.Equal(15m, result.YourRank?.Score);
        Assert.Equal(75m, result.YourRank?.AverageAccuracyPercent);
    }

    [Fact]
    public async Task GetLeaderboard_ExcludesFlaggedAndNonSubmittedAttempts()
    {
        using var db = CreateDbContext();
        var sut = new LeaderboardService(db);

        var alice = await SeedUserAsync(db, "alice");
        var cheater = await SeedUserAsync(db, "cheater");
        var quitter = await SeedUserAsync(db, "quitter");

        await AddAttemptAsync(db, alice, 8m, DateTime.UtcNow.AddMinutes(-30));
        await AddAttemptAsync(db, cheater, 100m, DateTime.UtcNow.AddMinutes(-20), flagged: true);
        await AddAttemptAsync(db, quitter, 99m, DateTime.UtcNow.AddMinutes(-10), status: AttemptStatus.Abandoned);

        var result = await sut.GetLeaderboardAsync("all", "all", "all", "cheater");

        Assert.Single(result.Entries);
        Assert.Equal("alice", result.Entries[0].Nickname);
        Assert.Null(result.YourRank);
    }

    [Fact]
    public async Task GetLeaderboard_AppliesTopicModeAndPeriodFilters()
    {
        using var db = CreateDbContext();
        var sut = new LeaderboardService(db);

        var dsaUser = await SeedUserAsync(db, "dsa-user");
        var codingUser = await SeedUserAsync(db, "coding-user");
        var strictUser = await SeedUserAsync(db, "strict-user");
        var oldUser = await SeedUserAsync(db, "old-user");

        await AddAttemptAsync(db, dsaUser, 6m, DateTime.UtcNow.AddMinutes(-30), [TopicConstants.Dsa]);
        await AddAttemptAsync(db, codingUser, 7m, DateTime.UtcNow.AddMinutes(-25), [TopicConstants.Coding]);
        await AddAttemptAsync(db, strictUser, 9m, DateTime.UtcNow.AddMinutes(-10), [TopicConstants.Dsa], mode: TestMode.Strict);
        await AddAttemptAsync(db, oldUser, 10m, DateTime.UtcNow.AddDays(-10), [TopicConstants.Dsa]);

        var topicResult = await sut.GetLeaderboardAsync(TopicConstants.Dsa, "all", "all", "dsa-user");
        Assert.Equal(new[] { 10m, 9m, 6m }, topicResult.Entries.Select(e => e.Score).ToList());
        Assert.DoesNotContain(topicResult.Entries, e => e.Nickname == "coding-user");

        var strictResult = await sut.GetLeaderboardAsync("all", "all", TestMode.Strict, "strict-user");
        Assert.Single(strictResult.Entries);
        Assert.Equal("strict-user", strictResult.Entries[0].Nickname);
        Assert.Equal(1, strictResult.YourRank?.Rank);

        var weekResult = await sut.GetLeaderboardAsync("all", "week", "all", "old-user");
        Assert.DoesNotContain(weekResult.Entries, e => e.Nickname == "old-user");
        Assert.Equal(3, weekResult.Entries.Count);

        var todayResult = await sut.GetLeaderboardAsync("all", "today", "all", "old-user");
        Assert.Equal(3, todayResult.Entries.Count);
        Assert.Null(todayResult.YourRank);
    }

    [Fact]
    public async Task GetLeaderboard_InvalidFilters_FallBackToAll()
    {
        using var db = CreateDbContext();
        var sut = new LeaderboardService(db);
        var user = await SeedUserAsync(db, "student");
        await AddAttemptAsync(db, user, 4m, DateTime.UtcNow.AddMinutes(-5));

        var result = await sut.GetLeaderboardAsync("not-a-topic", "fortnight", "relaxed", "student");

        Assert.Equal("all", result.Topic);
        Assert.Equal("all", result.Period);
        Assert.Equal("all", result.Mode);
        Assert.Single(result.Entries);
        Assert.Equal(1, result.YourRank?.Rank);
    }

    [Fact]
    public void ApplyTopicFilter_OnNpgsql_UsesJsonbContainmentInsteadOfLike()
    {
        var options = new DbContextOptionsBuilder<PlacementPortalDbContext>()
            .UseNpgsql("Host=localhost;Database=test;Username=postgres;Password=postgres")
            .Options;

        using var db = new PlacementPortalDbContext(options);

        var query = LeaderboardService.ApplyTopicFilter(
            db.TestAttempts.Include(attempt => attempt.Test),
            db,
            TopicConstants.Dsa);

        var sql = query.ToQueryString();

        Assert.Contains("@>", sql);
        Assert.DoesNotContain("LIKE", sql);
    }

    [Fact]
    public async Task GetSnapshot_ReturnsEntriesForExactGroup()
    {
        using var db = CreateDbContext();
        var sut = new LeaderboardService(db);
        var user = await SeedUserAsync(db, "student");
        await AddAttemptAsync(db, user, 5m, DateTime.UtcNow.AddMinutes(-5), [TopicConstants.Coding], mode: TestMode.Strict);

        var snapshot = await sut.GetSnapshotAsync(TopicConstants.Coding, "today", TestMode.Strict, "student");

        Assert.Equal(TopicConstants.Coding, snapshot.Topic);
        Assert.Equal("today", snapshot.Period);
        Assert.Equal(TestMode.Strict, snapshot.Mode);
        Assert.Single(snapshot.Entries);
        Assert.Equal(50m, snapshot.YourRank?.AverageAccuracyPercent ?? -1m);
    }

    [Theory]
    [InlineData("all", "all", new[] { TopicConstants.Dsa }, TestMode.Normal, true)]
    [InlineData(TopicConstants.Dsa, "all", new[] { TopicConstants.Dsa, TopicConstants.Coding }, TestMode.Strict, true)]
    [InlineData(TopicConstants.Coding, "all", new[] { TopicConstants.Dsa }, TestMode.Normal, false)]
    [InlineData("all", TestMode.Strict, new[] { TopicConstants.Dsa }, TestMode.Normal, false)]
    public void MatchesAttempt_ChecksTopicAndMode(
        string groupTopic,
        string groupMode,
        string[] attemptTopics,
        string attemptMode,
        bool expected)
    {
        var matches = LeaderboardFilters.MatchesAttempt(groupTopic, groupMode, attemptTopics, attemptMode);
        Assert.Equal(expected, matches);
    }
}
