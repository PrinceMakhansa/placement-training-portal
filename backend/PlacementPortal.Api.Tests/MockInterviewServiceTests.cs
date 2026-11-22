using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Tests;

public class MockInterviewServiceTests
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
            CreatedAt = DateTime.UtcNow
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private static async Task<Question> SeedPromptAsync(
        PlacementPortalDbContext db,
        string topic,
        string title,
        params string[] points)
    {
        var question = new Question
        {
            Title = title,
            Type = QuestionType.InterviewPrompt,
            Topic = topic,
            Difficulty = Difficulty.Medium,
            Statement = $"Prompt: {title}",
            ExpectedPoints = JsonSerializer.Serialize(points, JsonOptions),
            Status = QuestionStatus.Approved,
            Source = QuestionSource.Admin,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.Questions.Add(question);
        await db.SaveChangesAsync();
        return question;
    }

    private static async Task SeedPoolAsync(PlacementPortalDbContext db)
    {
        for (var i = 1; i <= 10; i++)
        {
            await SeedPromptAsync(db, TopicConstants.InterviewPrep, $"Behavioural {i}", "Point A", "Point B");
            await SeedPromptAsync(db, TopicConstants.SystemDesign, $"Design {i}", "Point A", "Point B");
            await SeedPromptAsync(db, TopicConstants.Dsa, $"DSA {i}", "Point A", "Point B");
        }
    }

    [Fact]
    public async Task Create_SnapshotsExactCountOfApprovedPromptsInChosenTopics()
    {
        using var db = CreateDbContext();
        var sut = new MockInterviewService(db);
        var user = await SeedUserAsync(db, "alice");
        await SeedPoolAsync(db);

        var result = await sut.CreateAsync(
            user.Id,
            new CreateMockInterviewRequest([TopicConstants.InterviewPrep, TopicConstants.Dsa], 5));

        Assert.Equal(5, result.QuestionCount);
        Assert.Equal(2, result.Topics.Count);

        var detail = await sut.GetAsync(result.Id, user.Id);
        Assert.Equal(5, detail.Questions.Count);
        Assert.All(detail.Questions, q =>
            Assert.True(new[] { TopicConstants.InterviewPrep, TopicConstants.Dsa }.Contains(q.Topic)));
        Assert.Equal(Enumerable.Range(0, 5), detail.Questions.Select(q => q.OrderIndex));
    }

    [Fact]
    public async Task Create_InsufficientPool_Returns400()
    {
        using var db = CreateDbContext();
        var sut = new MockInterviewService(db);
        var user = await SeedUserAsync(db, "alice");
        await SeedPromptAsync(db, TopicConstants.Dsa, "Only one", "Point A");

        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            sut.CreateAsync(user.Id, new CreateMockInterviewRequest([TopicConstants.Dsa], 3)));

        Assert.Equal(400, ex.StatusCode);
        Assert.Equal(ErrorCodes.InsufficientQuestions, ex.Code);
    }

    [Fact]
    public async Task Create_InvalidTopic_Returns400()
    {
        using var db = CreateDbContext();
        var sut = new MockInterviewService(db);
        var user = await SeedUserAsync(db, "alice");
        await SeedPoolAsync(db);

        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            sut.CreateAsync(user.Id, new CreateMockInterviewRequest([TopicConstants.Quantitative], 3)));

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task Get_OtherUsersSession_Returns404()
    {
        using var db = CreateDbContext();
        var sut = new MockInterviewService(db);
        var alice = await SeedUserAsync(db, "alice");
        var bob = await SeedUserAsync(db, "bob");
        await SeedPoolAsync(db);
        var created = await sut.CreateAsync(alice.Id, new CreateMockInterviewRequest([TopicConstants.Dsa], 3));

        var ex = await Assert.ThrowsAsync<ApiException>(() => sut.GetAsync(created.Id, bob.Id));
        Assert.Equal(404, ex.StatusCode);
    }

    [Fact]
    public async Task SaveAnswer_PersistsNotesChecklistAndRating()
    {
        using var db = CreateDbContext();
        var sut = new MockInterviewService(db);
        var user = await SeedUserAsync(db, "alice");
        await SeedPoolAsync(db);
        var created = await sut.CreateAsync(user.Id, new CreateMockInterviewRequest([TopicConstants.Dsa], 3));
        var prompt = (await sut.GetAsync(created.Id, user.Id)).Questions[0];

        var scores = new[]
        {
            new ChecklistSelfScoreDto("Point A", 4),
            new ChecklistSelfScoreDto("Point B", 2)
        };

        await sut.SaveAnswerAsync(created.Id, prompt.QuestionId, user.Id,
            new SaveMockInterviewAnswerRequest("I covered X and Y.", scores, 3, 120));

        var detail = await sut.GetAsync(created.Id, user.Id);
        var saved = Assert.Single(detail.Answers);
        Assert.Equal("I covered X and Y.", saved.ResponseNotes);
        Assert.Equal(2, saved.ChecklistSelfScores!.Count);
        Assert.Equal(3, saved.SelfRating);
        Assert.Equal(120, saved.DurationSeconds);

        // Autosave = upsert, not duplicate
        await sut.SaveAnswerAsync(created.Id, prompt.QuestionId, user.Id,
            new SaveMockInterviewAnswerRequest("Updated.", scores, 5, null));
        Assert.Single((await sut.GetAsync(created.Id, user.Id)).Answers);
    }

    [Fact]
    public async Task SaveAnswer_MismatchedChecklist_Returns400()
    {
        using var db = CreateDbContext();
        var sut = new MockInterviewService(db);
        var user = await SeedUserAsync(db, "alice");
        await SeedPoolAsync(db);
        var created = await sut.CreateAsync(user.Id, new CreateMockInterviewRequest([TopicConstants.Dsa], 3));
        var prompt = (await sut.GetAsync(created.Id, user.Id)).Questions[0];

        var badScores = new[] { new ChecklistSelfScoreDto("Wrong point", 4) };

        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            sut.SaveAnswerAsync(created.Id, prompt.QuestionId, user.Id,
                new SaveMockInterviewAnswerRequest(null, badScores, null, null)));

        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public async Task SaveAnswer_AfterCompletion_Returns409()
    {
        using var db = CreateDbContext();
        var sut = new MockInterviewService(db);
        var user = await SeedUserAsync(db, "alice");
        await SeedPoolAsync(db);
        var created = await sut.CreateAsync(user.Id, new CreateMockInterviewRequest([TopicConstants.Dsa], 3));
        var prompt = (await sut.GetAsync(created.Id, user.Id)).Questions[0];
        await sut.CompleteAsync(created.Id, user.Id);

        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            sut.SaveAnswerAsync(created.Id, prompt.QuestionId, user.Id,
                new SaveMockInterviewAnswerRequest("late", null, 4, null)));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task Complete_AveragesSelfRatingsAndIsIdempotent()
    {
        using var db = CreateDbContext();
        var sut = new MockInterviewService(db);
        var user = await SeedUserAsync(db, "alice");
        await SeedPoolAsync(db);
        var created = await sut.CreateAsync(user.Id, new CreateMockInterviewRequest([TopicConstants.Dsa], 3));
        var prompts = (await sut.GetAsync(created.Id, user.Id)).Questions;

        await sut.SaveAnswerAsync(created.Id, prompts[0].QuestionId, user.Id,
            new SaveMockInterviewAnswerRequest("a", null, 4, null));
        await sut.SaveAnswerAsync(created.Id, prompts[1].QuestionId, user.Id,
            new SaveMockInterviewAnswerRequest("b", null, 5, null));

        var first = await sut.CompleteAsync(created.Id, user.Id);
        Assert.Equal(4.5m, first.TotalSelfScore);
        Assert.Equal(2, first.RatedCount);

        var second = await sut.CompleteAsync(created.Id, user.Id);
        Assert.Equal(first.TotalSelfScore, second.TotalSelfScore);
        Assert.Equal(first.RatedCount, second.RatedCount);

        var session = await db.MockInterviewSessions.SingleAsync();
        Assert.NotNull(session.CompletedAt);
    }

    [Fact]
    public async Task Complete_NoRatings_ProducesNullScore()
    {
        using var db = CreateDbContext();
        var sut = new MockInterviewService(db);
        var user = await SeedUserAsync(db, "alice");
        await SeedPoolAsync(db);
        var created = await sut.CreateAsync(user.Id, new CreateMockInterviewRequest([TopicConstants.Dsa], 3));

        var result = await sut.CompleteAsync(created.Id, user.Id);

        Assert.Null(result.TotalSelfScore);
        Assert.Equal(0, result.RatedCount);
    }

    [Fact]
    public async Task History_ListsCompletedSessionsNewestFirst()
    {
        using var db = CreateDbContext();
        var sut = new MockInterviewService(db);
        var user = await SeedUserAsync(db, "alice");
        await SeedPoolAsync(db);

        var first = await sut.CreateAsync(user.Id, new CreateMockInterviewRequest([TopicConstants.Dsa], 3));
        var second = await sut.CreateAsync(user.Id, new CreateMockInterviewRequest([TopicConstants.SystemDesign], 4));
        await sut.CompleteAsync(second.Id, user.Id);

        var (items, total) = await sut.GetHistoryAsync(user.Id, 1, 20);

        Assert.Equal(2, total);
        Assert.Equal(second.Id, items[0].Id);
        Assert.NotNull(items[0].CompletedAt);
        Assert.Null(items[1].CompletedAt);
    }
}
