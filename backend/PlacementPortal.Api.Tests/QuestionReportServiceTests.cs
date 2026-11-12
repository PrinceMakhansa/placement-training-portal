using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Tests;

public class QuestionReportServiceTests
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

    private static async Task<Question> SeedQuestionAsync(PlacementPortalDbContext db, string title)
    {
        var question = new Question
        {
            Title = title,
            Type = QuestionType.Mcq,
            Topic = TopicConstants.Dsa,
            Difficulty = Difficulty.Easy,
            Statement = "statement",
            Options = "[\"a\",\"b\"]",
            CorrectOptionIndex = 0,
            Status = QuestionStatus.Approved,
            Source = QuestionSource.Admin,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.Questions.Add(question);
        await db.SaveChangesAsync();
        return question;
    }

    [Fact]
    public async Task Create_StoresOpenReport()
    {
        using var db = CreateDbContext();
        var sut = new QuestionReportService(db);
        var user = await SeedUserAsync(db, "alice");
        var question = await SeedQuestionAsync(db, "q1");

        var result = await sut.CreateAsync(
            question.Id,
            user.Id,
            new CreateQuestionReportRequest("wrong-answer", "Option C should be correct."));

        Assert.True(result.Id > 0);
        Assert.Equal(ReportStatus.Open, result.Status);

        var stored = await db.QuestionReports.SingleAsync();
        Assert.Equal(ReportReason.WrongAnswer, stored.Reason);
        Assert.Equal("Option C should be correct.", stored.Details);
        Assert.Equal(user.Id, stored.ReportedById);
    }

    [Fact]
    public async Task Create_DuplicateBySameUser_Returns409()
    {
        using var db = CreateDbContext();
        var sut = new QuestionReportService(db);
        var user = await SeedUserAsync(db, "alice");
        var question = await SeedQuestionAsync(db, "q1");

        await sut.CreateAsync(question.Id, user.Id, new CreateQuestionReportRequest("typo", null));

        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            sut.CreateAsync(question.Id, user.Id, new CreateQuestionReportRequest("ambiguous", null)));

        Assert.Equal(409, ex.StatusCode);
        Assert.Equal(ErrorCodes.DuplicateReport, ex.Code);
    }

    [Fact]
    public async Task Create_TwoDifferentUsers_BothRowsExist()
    {
        using var db = CreateDbContext();
        var sut = new QuestionReportService(db);
        var alice = await SeedUserAsync(db, "alice");
        var bob = await SeedUserAsync(db, "bob");
        var question = await SeedQuestionAsync(db, "q1");

        await sut.CreateAsync(question.Id, alice.Id, new CreateQuestionReportRequest("typo", null));
        await sut.CreateAsync(question.Id, bob.Id, new CreateQuestionReportRequest("wrong-answer", null));

        Assert.Equal(2, await db.QuestionReports.CountAsync());
    }

    [Fact]
    public async Task Create_InvalidReason_Returns400()
    {
        using var db = CreateDbContext();
        var sut = new QuestionReportService(db);
        var user = await SeedUserAsync(db, "alice");
        var question = await SeedQuestionAsync(db, "q1");

        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            sut.CreateAsync(question.Id, user.Id, new CreateQuestionReportRequest("boring", null)));

        Assert.Equal(400, ex.StatusCode);
        Assert.Equal(ErrorCodes.ValidationError, ex.Code);
    }

    [Fact]
    public async Task Create_UnknownQuestion_Returns404()
    {
        using var db = CreateDbContext();
        var sut = new QuestionReportService(db);
        var user = await SeedUserAsync(db, "alice");

        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            sut.CreateAsync(999, user.Id, new CreateQuestionReportRequest("typo", null)));

        Assert.Equal(404, ex.StatusCode);
        Assert.Equal(ErrorCodes.QuestionNotFound, ex.Code);
    }

    [Fact]
    public async Task GetAdminReports_DefaultsToOpenAndNewestFirst()
    {
        using var db = CreateDbContext();
        var sut = new QuestionReportService(db);
        var alice = await SeedUserAsync(db, "alice");
        var bob = await SeedUserAsync(db, "bob");
        var q1 = await SeedQuestionAsync(db, "q1");
        var q2 = await SeedQuestionAsync(db, "q2");

        var older = await sut.CreateAsync(q1.Id, alice.Id, new CreateQuestionReportRequest("typo", null));
        var newer = await sut.CreateAsync(q2.Id, bob.Id, new CreateQuestionReportRequest("wrong-answer", null));
        await sut.UpdateStatusAsync(older.Id, new UpdateQuestionReportRequest("resolved"));

        var (openItems, openTotal) = await sut.GetAdminReportsAsync(null, null, 1, 20);
        Assert.Equal(1, openTotal);
        Assert.Single(openItems);
        Assert.Equal(newer.Id, openItems[0].Id);
        Assert.Equal("bob", openItems[0].ReporterNickname);
        Assert.Equal("q2", openItems[0].QuestionTitle);

        var (resolvedItems, resolvedTotal) = await sut.GetAdminReportsAsync("resolved", null, 1, 20);
        Assert.Equal(1, resolvedTotal);
        Assert.Equal(older.Id, resolvedItems[0].Id);

        var (allItems, allTotal) = await sut.GetAdminReportsAsync("all", null, 1, 20);
        Assert.Equal(2, allTotal);
        Assert.Equal(2, allItems.Count);
    }

    [Fact]
    public async Task UpdateStatus_SetsResolvedAt_AndValidatesStatus()
    {
        using var db = CreateDbContext();
        var sut = new QuestionReportService(db);
        var user = await SeedUserAsync(db, "alice");
        var question = await SeedQuestionAsync(db, "q1");
        var created = await sut.CreateAsync(question.Id, user.Id, new CreateQuestionReportRequest("typo", null));

        await sut.UpdateStatusAsync(created.Id, new UpdateQuestionReportRequest("dismissed"));

        var stored = await db.QuestionReports.SingleAsync();
        Assert.Equal(ReportStatus.Dismissed, stored.Status);
        Assert.NotNull(stored.ResolvedAt);

        var invalid = await Assert.ThrowsAsync<ApiException>(() =>
            sut.UpdateStatusAsync(created.Id, new UpdateQuestionReportRequest("open")));
        Assert.Equal(400, invalid.StatusCode);

        var missing = await Assert.ThrowsAsync<ApiException>(() =>
            sut.UpdateStatusAsync(999, new UpdateQuestionReportRequest("resolved")));
        Assert.Equal(404, missing.StatusCode);
    }

    [Fact]
    public async Task GetAdminReports_UnknownStatus_Returns400()
    {
        using var db = CreateDbContext();
        var sut = new QuestionReportService(db);

        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            sut.GetAdminReportsAsync("bogus", null, 1, 20));

        Assert.Equal(400, ex.StatusCode);
        Assert.Equal(ErrorCodes.ValidationError, ex.Code);
    }

    [Fact]
    public async Task GetMine_ReturnsOnlyCurrentUsersReports()
    {
        using var db = CreateDbContext();
        var sut = new QuestionReportService(db);
        var alice = await SeedUserAsync(db, "alice");
        var bob = await SeedUserAsync(db, "bob");
        var question = await SeedQuestionAsync(db, "q1");

        await sut.CreateAsync(question.Id, alice.Id, new CreateQuestionReportRequest("typo", null));

        var mine = await sut.GetMineAsync(alice.Id);
        var notMine = await sut.GetMineAsync(bob.Id);

        Assert.Single(mine);
        Assert.Equal(question.Id, mine[0].QuestionId);
        Assert.Empty(notMine);
    }
}
