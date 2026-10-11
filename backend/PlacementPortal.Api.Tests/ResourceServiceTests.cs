using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Tests;

public class ResourceServiceTests
{
    private static PlacementPortalDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<PlacementPortalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new PlacementPortalDbContext(options);
    }

    private static async Task<User> SeedUserAsync(PlacementPortalDbContext db, string nickname = "testuser")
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

    [Fact]
    public async Task GetResourcesAsync_FiltersByTopicFormatAndSearchQuery()
    {
        using var db = CreateDbContext();
        var user = await SeedUserAsync(db);
        var service = new ResourceService(db);

        var r1 = new Resource
        {
            Title = "Binary Search Deep Dive",
            Topic = TopicConstants.Dsa,
            Format = ResourceFormat.Markdown,
            Content = "content",
            CreatedById = user.Id,
            CreatedAt = DateTime.UtcNow.AddMinutes(-10),
            UpvoteCount = 5
        };
        var r2 = new Resource
        {
            Title = "Database Indexing Guide",
            Topic = TopicConstants.Dbms,
            Format = ResourceFormat.Link,
            Url = "https://example.com/db",
            CreatedById = user.Id,
            CreatedAt = DateTime.UtcNow.AddMinutes(-5),
            UpvoteCount = 10
        };
        var r3 = new Resource
        {
            Title = "DSA Linked Lists",
            Topic = TopicConstants.Dsa,
            Format = ResourceFormat.Link,
            Url = "https://example.com/dsa",
            CreatedById = user.Id,
            CreatedAt = DateTime.UtcNow,
            UpvoteCount = 2
        };

        db.Resources.AddRange(r1, r2, r3);
        await db.SaveChangesAsync();

        // Topic filter
        var dsaRes = await service.GetResourcesAsync(user.Id, new ResourceFilter(Topic: "dsa"));
        Assert.Equal(2, dsaRes.Total);
        Assert.All(dsaRes.Items, item => Assert.Equal("dsa", item.Topic));

        // Format filter
        var linkRes = await service.GetResourcesAsync(user.Id, new ResourceFilter(Format: "link"));
        Assert.Equal(2, linkRes.Total);
        Assert.All(linkRes.Items, item => Assert.Equal("link", item.Format));

        // Q (search) filter
        var searchRes = await service.GetResourcesAsync(user.Id, new ResourceFilter(Q: "search"));
        Assert.Single(searchRes.Items);
        Assert.Equal("Binary Search Deep Dive", searchRes.Items[0].Title);

        // Sorting: default is upvotes desc
        var upvoteSorted = await service.GetResourcesAsync(user.Id, new ResourceFilter());
        Assert.Equal(3, upvoteSorted.Total);
        Assert.Equal(10, upvoteSorted.Items[0].UpvoteCount);
        Assert.Equal(5, upvoteSorted.Items[1].UpvoteCount);
        Assert.Equal(2, upvoteSorted.Items[2].UpvoteCount);

        // Sorting: newest desc
        var newestSorted = await service.GetResourcesAsync(user.Id, new ResourceFilter(Sort: "newest"));
        Assert.Equal("DSA Linked Lists", newestSorted.Items[0].Title);
    }

    [Fact]
    public async Task GetResourcesAsync_EnrichesCurrentUserVoteBookmarkAndProgress()
    {
        using var db = CreateDbContext();
        var user = await SeedUserAsync(db);
        var service = new ResourceService(db);

        var resource = new Resource
        {
            Title = "System Design Primer",
            Topic = TopicConstants.SystemDesign,
            Format = ResourceFormat.Markdown,
            Content = "# System Design",
            CreatedById = user.Id,
            CreatedAt = DateTime.UtcNow,
            UpvoteCount = 1
        };
        db.Resources.Add(resource);
        await db.SaveChangesAsync();

        db.ResourceVotes.Add(new ResourceVote { ResourceId = resource.Id, UserId = user.Id, Value = 1 });
        db.Bookmarks.Add(new Bookmark { ResourceId = resource.Id, UserId = user.Id, CreatedAt = DateTime.UtcNow });
        db.ReadingProgresses.Add(new ReadingProgress { ResourceId = resource.Id, UserId = user.Id, PercentRead = 75, UpdatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var result = await service.GetResourcesAsync(user.Id, new ResourceFilter());
        Assert.Single(result.Items);
        var item = result.Items[0];
        Assert.Equal((short)1, item.MyVote);
        Assert.True(item.IsBookmarked);
        Assert.Equal(75, item.MyPercentRead);
        Assert.Equal(user.Nickname, item.AuthorNickname);

        // For anonymous user (userId <= 0)
        var anonResult = await service.GetResourcesAsync(0, new ResourceFilter());
        Assert.Null(anonResult.Items[0].MyVote);
        Assert.False(anonResult.Items[0].IsBookmarked);
        Assert.Null(anonResult.Items[0].MyPercentRead);
    }

    [Fact]
    public async Task GetResourceByIdAsync_ReturnsDetailedDtoOrNull()
    {
        using var db = CreateDbContext();
        var user = await SeedUserAsync(db);
        var service = new ResourceService(db);

        var notFound = await service.GetResourceByIdAsync(999, user.Id);
        Assert.Null(notFound);

        var resource = new Resource
        {
            Title = "OS Concurrency",
            Topic = TopicConstants.Os,
            Format = ResourceFormat.Markdown,
            Content = "Concurrency notes",
            CreatedById = user.Id,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            UpvoteCount = 0
        };
        db.Resources.Add(resource);
        await db.SaveChangesAsync();

        var found = await service.GetResourceByIdAsync(resource.Id, user.Id);
        Assert.NotNull(found);
        Assert.Equal("OS Concurrency", found.Title);
        Assert.Equal("Concurrency notes", found.Content);
        Assert.Equal("os", found.Topic);
        Assert.Equal("markdown", found.Format);
    }

    [Fact]
    public async Task CreateResourceAsync_ValidatesInputAndCreatesResource()
    {
        using var db = CreateDbContext();
        var user = await SeedUserAsync(db);
        var service = new ResourceService(db);

        // Missing title
        await Assert.ThrowsAsync<ApiException>(() =>
            service.CreateResourceAsync(user.Id, new CreateResourceRequest("", "dsa", "markdown", "content")));

        // Invalid topic
        await Assert.ThrowsAsync<ApiException>(() =>
            service.CreateResourceAsync(user.Id, new CreateResourceRequest("Title", "invalid-topic", "markdown", "content")));

        // Invalid format
        await Assert.ThrowsAsync<ApiException>(() =>
            service.CreateResourceAsync(user.Id, new CreateResourceRequest("Title", "dsa", "pdf", "content")));

        // Markdown without content
        await Assert.ThrowsAsync<ApiException>(() =>
            service.CreateResourceAsync(user.Id, new CreateResourceRequest("Title", "dsa", "markdown", "")));

        // Markdown with content shorter than 10 chars
        var shortContentEx = await Assert.ThrowsAsync<ApiException>(() =>
            service.CreateResourceAsync(user.Id, new CreateResourceRequest("Title", "dsa", "markdown", "short")));
        Assert.Equal(400, shortContentEx.StatusCode);
        Assert.Equal(ErrorCodes.ValidationError, shortContentEx.Code);
        Assert.Equal("Markdown content must be at least 10 characters.", shortContentEx.Message);

        // Link without url
        await Assert.ThrowsAsync<ApiException>(() =>
            service.CreateResourceAsync(user.Id, new CreateResourceRequest("Title", "dsa", "link", Url: "")));

        // Link with invalid url
        await Assert.ThrowsAsync<ApiException>(() =>
            service.CreateResourceAsync(user.Id, new CreateResourceRequest("Title", "dsa", "link", Url: "not-a-valid-url")));

        // Valid markdown resource
        var created = await service.CreateResourceAsync(user.Id, new CreateResourceRequest("New Guide", "cn", "markdown", "# Networking"));
        Assert.True(created.Id > 0);
        Assert.Equal("New Guide", created.Title);
        Assert.Equal("cn", created.Topic);
        Assert.Equal("markdown", created.Format);
        Assert.Equal(user.Nickname, created.AuthorNickname);

        // Valid link resource
        var createdLink = await service.CreateResourceAsync(user.Id, new CreateResourceRequest("HR Questions", "hr", "link", Url: "https://example.com/hr"));
        Assert.True(createdLink.Id > 0);
        Assert.Equal("https://example.com/hr", createdLink.Url);
    }

    [Fact]
    public async Task VoteAsync_ToggleAndOppositeVote_UpdatesUpvoteCountCorrectly()
    {
        using var db = CreateDbContext();
        var user1 = await SeedUserAsync(db, "user1");
        var user2 = await SeedUserAsync(db, "user2");
        var service = new ResourceService(db);

        var resource = new Resource
        {
            Title = "Aptitude Tricks",
            Topic = TopicConstants.Aptitude,
            Format = ResourceFormat.Markdown,
            Content = "Tricks",
            CreatedById = user1.Id,
            UpvoteCount = 0
        };
        db.Resources.Add(resource);
        await db.SaveChangesAsync();

        // 1. User 1 votes +1
        var vote1 = await service.VoteAsync(resource.Id, user1.Id, 1);
        Assert.NotNull(vote1);
        Assert.Equal(1, vote1.UpvoteCount);
        Assert.Equal((short)1, vote1.MyVote);

        // 2. User 1 votes +1 again (toggle off)
        var toggleOff = await service.VoteAsync(resource.Id, user1.Id, 1);
        Assert.NotNull(toggleOff);
        Assert.Equal(0, toggleOff.UpvoteCount);
        Assert.Null(toggleOff.MyVote);

        // 3. User 1 votes -1 (downvote)
        var downvote = await service.VoteAsync(resource.Id, user1.Id, -1);
        Assert.NotNull(downvote);
        Assert.Equal(-1, downvote.UpvoteCount);
        Assert.Equal((short)-1, downvote.MyVote);

        // 4. User 1 switches to +1
        var switchVote = await service.VoteAsync(resource.Id, user1.Id, 1);
        Assert.NotNull(switchVote);
        Assert.Equal(1, switchVote.UpvoteCount);
        Assert.Equal((short)1, switchVote.MyVote);

        // 5. User 2 also votes +1
        var user2Vote = await service.VoteAsync(resource.Id, user2.Id, 1);
        Assert.NotNull(user2Vote);
        Assert.Equal(2, user2Vote.UpvoteCount);

        // 6. DeleteVoteAsync for User 1
        var delVote = await service.DeleteVoteAsync(resource.Id, user1.Id);
        Assert.NotNull(delVote);
        Assert.Equal(1, delVote.UpvoteCount);
        Assert.Null(delVote.MyVote);

        // Invalid vote value throws
        await Assert.ThrowsAsync<ApiException>(() => service.VoteAsync(resource.Id, user1.Id, 2));
    }

    [Fact]
    public async Task SetBookmarkAsync_IsIdempotent()
    {
        using var db = CreateDbContext();
        var user = await SeedUserAsync(db);
        var service = new ResourceService(db);

        var resource = new Resource
        {
            Title = "DBMS Normalization",
            Topic = TopicConstants.Dbms,
            Format = ResourceFormat.Markdown,
            Content = "1NF 2NF 3NF",
            CreatedById = user.Id
        };
        db.Resources.Add(resource);
        await db.SaveChangesAsync();

        // Add bookmark
        var added = await service.SetBookmarkAsync(resource.Id, user.Id, true);
        Assert.True(added);
        Assert.True(await db.Bookmarks.AnyAsync(b => b.ResourceId == resource.Id && b.UserId == user.Id));

        // Add again (idempotent)
        var addedAgain = await service.SetBookmarkAsync(resource.Id, user.Id, true);
        Assert.True(addedAgain);
        Assert.Equal(1, await db.Bookmarks.CountAsync(b => b.ResourceId == resource.Id && b.UserId == user.Id));

        // Remove bookmark
        var removed = await service.SetBookmarkAsync(resource.Id, user.Id, false);
        Assert.True(removed);
        Assert.False(await db.Bookmarks.AnyAsync(b => b.ResourceId == resource.Id && b.UserId == user.Id));

        // Remove again (idempotent)
        var removedAgain = await service.SetBookmarkAsync(resource.Id, user.Id, false);
        Assert.True(removedAgain);
    }

    [Fact]
    public async Task UpdateProgressAsync_ValidatesPercentageAndUpserts()
    {
        using var db = CreateDbContext();
        var user = await SeedUserAsync(db);
        var service = new ResourceService(db);

        var resource = new Resource
        {
            Title = "Interview Prep",
            Topic = TopicConstants.Hr,
            Format = ResourceFormat.Markdown,
            Content = "Behavioral questions",
            CreatedById = user.Id
        };
        db.Resources.Add(resource);
        await db.SaveChangesAsync();

        // Validation errors
        await Assert.ThrowsAsync<ApiException>(() => service.UpdateProgressAsync(resource.Id, user.Id, -5));
        await Assert.ThrowsAsync<ApiException>(() => service.UpdateProgressAsync(resource.Id, user.Id, 105));

        // Insert
        var ok1 = await service.UpdateProgressAsync(resource.Id, user.Id, 40);
        Assert.True(ok1);
        var prog1 = await db.ReadingProgresses.FirstOrDefaultAsync(p => p.ResourceId == resource.Id && p.UserId == user.Id);
        Assert.NotNull(prog1);
        Assert.Equal(40, prog1.PercentRead);

        // Update
        var ok2 = await service.UpdateProgressAsync(resource.Id, user.Id, 90);
        Assert.True(ok2);
        var prog2 = await db.ReadingProgresses.FirstOrDefaultAsync(p => p.ResourceId == resource.Id && p.UserId == user.Id);
        Assert.NotNull(prog2);
        Assert.Equal(90, prog2.PercentRead);
    }

    [Fact]
    public async Task GetMyBookmarksAsync_ReturnsOnlyBookmarkedResources()
    {
        using var db = CreateDbContext();
        var user = await SeedUserAsync(db);
        var service = new ResourceService(db);

        var r1 = new Resource { Title = "R1", Topic = TopicConstants.Dsa, Format = ResourceFormat.Markdown, Content = "c1", CreatedById = user.Id };
        var r2 = new Resource { Title = "R2", Topic = TopicConstants.Dbms, Format = ResourceFormat.Markdown, Content = "c2", CreatedById = user.Id };
        var r3 = new Resource { Title = "R3", Topic = TopicConstants.Cn, Format = ResourceFormat.Markdown, Content = "c3", CreatedById = user.Id };
        db.Resources.AddRange(r1, r2, r3);
        await db.SaveChangesAsync();

        await service.SetBookmarkAsync(r1.Id, user.Id, true);
        await service.SetBookmarkAsync(r3.Id, user.Id, true);

        var bookmarks = await service.GetMyBookmarksAsync(user.Id, 1, 20);
        Assert.Equal(2, bookmarks.Total);
        Assert.Equal(2, bookmarks.Items.Count);
        Assert.Contains(bookmarks.Items, b => b.Id == r1.Id);
        Assert.Contains(bookmarks.Items, b => b.Id == r3.Id);
        Assert.DoesNotContain(bookmarks.Items, b => b.Id == r2.Id);
        Assert.All(bookmarks.Items, b => Assert.True(b.IsBookmarked));
    }

    [Fact]
    public async Task DeleteResourceByAdminAsync_RemovesResource()
    {
        using var db = CreateDbContext();
        var user = await SeedUserAsync(db);
        var service = new ResourceService(db);

        var notFound = await service.DeleteResourceByAdminAsync(999);
        Assert.False(notFound);

        var resource = new Resource
        {
            Title = "To delete",
            Topic = TopicConstants.Dsa,
            Format = ResourceFormat.Markdown,
            Content = "content",
            CreatedById = user.Id
        };
        db.Resources.Add(resource);
        await db.SaveChangesAsync();

        var deleted = await service.DeleteResourceByAdminAsync(resource.Id);
        Assert.True(deleted);
        Assert.False(await db.Resources.AnyAsync(r => r.Id == resource.Id));
    }
}
