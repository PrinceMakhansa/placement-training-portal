using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Tests;

public class ContributionServiceTests
{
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

    private static CreateQuestionRequest NewRequest(string title = "My question") =>
        new(
            title,
            QuestionType.Mcq,
            TopicConstants.Dsa,
            Difficulty.Easy,
            "Which option is correct?",
            ["one", "two"],
            0);

    [Fact]
    public async Task Submit_CreatesPendingCommunityQuestionNotInPublicPool()
    {
        using var db = CreateDbContext();
        var sut = new ContributionService(db);
        var user = await SeedUserAsync(db, "alice");

        var result = await sut.SubmitAsync(user.Id, NewRequest());

        Assert.Equal(ContributionStatus.Pending, result.Status);
        Assert.True(result.QuestionId > 0);

        var question = await db.Questions.SingleAsync();
        Assert.Equal(QuestionStatus.Pending, question.Status);
        Assert.Equal(QuestionSource.Community, question.Source);

        Assert.Empty(await db.Questions
            .Where(q => q.Status == QuestionStatus.Approved)
            .ToListAsync());
    }

    [Fact]
    public async Task Submit_EleventhPending_ReturnsValidationError()
    {
        using var db = CreateDbContext();
        var sut = new ContributionService(db);
        var user = await SeedUserAsync(db, "alice");

        for (var i = 0; i < ContributionService.MaxPendingContributions; i++)
        {
            await sut.SubmitAsync(user.Id, NewRequest($"Question {i}"));
        }

        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            sut.SubmitAsync(user.Id, NewRequest("One too many")));

        Assert.Equal(400, ex.StatusCode);
        Assert.Equal(ErrorCodes.ValidationError, ex.Code);
    }

    [Fact]
    public async Task Submit_InvalidQuestionShape_Returns400()
    {
        using var db = CreateDbContext();
        var sut = new ContributionService(db);
        var user = await SeedUserAsync(db, "alice");

        var invalid = new CreateQuestionRequest(
            "Broken", QuestionType.Mcq, TopicConstants.Dsa, Difficulty.Easy, "Statement", ["only-one"], 0);

        var ex = await Assert.ThrowsAsync<ApiException>(() => sut.SubmitAsync(user.Id, invalid));
        Assert.Equal(400, ex.StatusCode);
        Assert.Empty(await db.Contributions.ToListAsync());
    }

    [Fact]
    public async Task Review_Approve_MakesQuestionEnterSelectionPool()
    {
        using var db = CreateDbContext();
        var sut = new ContributionService(db);
        var user = await SeedUserAsync(db, "alice");
        var created = await sut.SubmitAsync(user.Id, NewRequest());

        await sut.ReviewAsync(created.Id, new ReviewContributionRequest("approve", null));

        var contribution = await db.Contributions.SingleAsync();
        Assert.Equal(ContributionStatus.Approved, contribution.Status);
        Assert.NotNull(contribution.ReviewedAt);
        Assert.Equal(QuestionStatus.Approved, (await db.Questions.SingleAsync()).Status);
    }

    [Fact]
    public async Task Review_RejectWithoutNote_Returns400()
    {
        using var db = CreateDbContext();
        var sut = new ContributionService(db);
        var user = await SeedUserAsync(db, "alice");
        var created = await sut.SubmitAsync(user.Id, NewRequest());

        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            sut.ReviewAsync(created.Id, new ReviewContributionRequest("reject", "   ")));

        Assert.Equal(400, ex.StatusCode);
        Assert.Equal(ErrorCodes.ValidationError, ex.Code);
    }

    [Fact]
    public async Task Review_Reject_WithNote_SurfacesNote()
    {
        using var db = CreateDbContext();
        var sut = new ContributionService(db);
        var user = await SeedUserAsync(db, "alice");
        var created = await sut.SubmitAsync(user.Id, NewRequest());

        await sut.ReviewAsync(created.Id, new ReviewContributionRequest("reject", "Duplicate of an existing question."));

        var (mine, _) = await sut.GetMineAsync(user.Id, 1, 20);
        Assert.Equal(ContributionStatus.Rejected, mine[0].Status);
        Assert.Equal("Duplicate of an existing question.", mine[0].ReviewerNote);
        Assert.Equal(QuestionStatus.Rejected, (await db.Questions.SingleAsync()).Status);
    }

    [Fact]
    public async Task Review_SecondReview_Returns409()
    {
        using var db = CreateDbContext();
        var sut = new ContributionService(db);
        var user = await SeedUserAsync(db, "alice");
        var created = await sut.SubmitAsync(user.Id, NewRequest());

        await sut.ReviewAsync(created.Id, new ReviewContributionRequest("approve", null));

        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            sut.ReviewAsync(created.Id, new ReviewContributionRequest("reject", "too late")));

        Assert.Equal(409, ex.StatusCode);
    }

    [Fact]
    public async Task AdminQueue_DefaultsToPendingAndFilters()
    {
        using var db = CreateDbContext();
        var sut = new ContributionService(db);
        var alice = await SeedUserAsync(db, "alice");
        var bob = await SeedUserAsync(db, "bob");

        var first = await sut.SubmitAsync(alice.Id, NewRequest("First"));
        await sut.SubmitAsync(bob.Id, NewRequest("Second"));
        await sut.ReviewAsync(first.Id, new ReviewContributionRequest("approve", null));

        var pending = await sut.GetAdminQueueAsync(null, 1, 20);
        Assert.Equal(1, pending.Total);
        Assert.Equal("bob", pending.Items[0].SubmitterNickname);

        var approved = await sut.GetAdminQueueAsync("approved", 1, 20);
        Assert.Equal(1, approved.Total);
        Assert.Equal("alice", approved.Items[0].SubmitterNickname);
        Assert.Equal(QuestionStatus.Approved, approved.Items[0].Question.Status);

        var all = await sut.GetAdminQueueAsync("all", 1, 20);
        Assert.Equal(2, all.Total);
    }
}
