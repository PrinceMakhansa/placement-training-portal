using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Data.Seed;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Tests;

public class ResourceSeederTests
{
    private static PlacementPortalDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<PlacementPortalDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new PlacementPortalDbContext(options);
    }

    [Fact]
    public async Task SeedAsync_WhenDatabaseIsEmpty_Seeds14ResourcesSuccessfully()
    {
        using var db = CreateInMemoryDbContext();
        var seeder = new ResourceSeeder(db, NullLogger<ResourceSeeder>.Instance);

        await seeder.SeedAsync();

        var resources = await db.Resources.ToListAsync();
        Assert.Equal(14, resources.Count);

        // Verify all 7 canonical topics are present
        var topics = resources.Select(r => r.Topic).Distinct().ToHashSet();
        Assert.Equal(7, topics.Count);
        foreach (var expectedTopic in TopicConstants.ResourceTopics)
        {
            Assert.Contains(expectedTopic, topics);
        }

        // Verify each topic has 1 Markdown and 1 Link
        foreach (var topic in TopicConstants.ResourceTopics)
        {
            var topicResources = resources.Where(r => r.Topic == topic).ToList();
            Assert.Equal(2, topicResources.Count);
            Assert.Single(topicResources, r => r.Format == ResourceFormat.Markdown);
            Assert.Single(topicResources, r => r.Format == ResourceFormat.Link);
        }

        // Verify timestamps and creator
        var adminUser = await db.Users.FirstOrDefaultAsync(u => u.Nickname == "admin");
        Assert.NotNull(adminUser);

        Assert.All(resources, r =>
        {
            Assert.Equal(adminUser.Id, r.CreatedById);
            Assert.True(r.CreatedAt > DateTime.MinValue);
            Assert.True(r.UpdatedAt > DateTime.MinValue);
            Assert.Equal(0, r.UpvoteCount);
        });
    }

    [Fact]
    public async Task SeedAsync_WhenCalledMultipleTimes_IsIdempotent()
    {
        using var db = CreateInMemoryDbContext();
        var seeder = new ResourceSeeder(db, NullLogger<ResourceSeeder>.Instance);

        await seeder.SeedAsync();
        var countAfterFirstSeed = await db.Resources.CountAsync();

        await seeder.SeedAsync();
        var countAfterSecondSeed = await db.Resources.CountAsync();

        Assert.Equal(14, countAfterFirstSeed);
        Assert.Equal(countAfterFirstSeed, countAfterSecondSeed);
    }

    [Fact]
    public async Task SeedAsync_WhenAtLeast10ResourcesAlreadyExist_SkipsSeeding()
    {
        using var db = CreateInMemoryDbContext();
        var user = new User
        {
            Nickname = "creator",
            SessionToken = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        for (int i = 1; i <= 10; i++)
        {
            db.Resources.Add(new Resource
            {
                Title = $"Pre-existing Resource {i}",
                Topic = TopicConstants.Dsa,
                Format = ResourceFormat.Markdown,
                Content = $"# Pre-existing Content {i} with sufficient characters for valid resource",
                CreatedById = user.Id,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }
        await db.SaveChangesAsync();

        var seeder = new ResourceSeeder(db, NullLogger<ResourceSeeder>.Instance);
        await seeder.SeedAsync();

        var totalResources = await db.Resources.CountAsync();
        Assert.Equal(10, totalResources);
    }

    [Fact]
    public async Task SeedAsync_WhenFewerThan10ResourcesExist_SeedsCatalog()
    {
        using var db = CreateInMemoryDbContext();
        var user = new User
        {
            Nickname = "creator",
            SessionToken = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        db.Resources.Add(new Resource
        {
            Title = "Single Pre-existing Resource",
            Topic = TopicConstants.Dsa,
            Format = ResourceFormat.Markdown,
            Content = "# Single Pre-existing Content with sufficient characters",
            CreatedById = user.Id,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var seeder = new ResourceSeeder(db, NullLogger<ResourceSeeder>.Instance);
        await seeder.SeedAsync();

        var totalResources = await db.Resources.CountAsync();
        Assert.Equal(1 + 14, totalResources);
    }

    [Fact]
    public async Task SeedAsync_WhenAdminUserAlreadyExists_UsesExistingAdminUser()
    {
        using var db = CreateInMemoryDbContext();
        var existingAdmin = new User
        {
            Nickname = "admin",
            SessionToken = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow
        };
        var regularUser = new User
        {
            Nickname = "student",
            SessionToken = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow
        };
        db.Users.AddRange(existingAdmin, regularUser);
        await db.SaveChangesAsync();

        var seeder = new ResourceSeeder(db, NullLogger<ResourceSeeder>.Instance);
        await seeder.SeedAsync();

        var resources = await db.Resources.ToListAsync();
        Assert.Equal(14, resources.Count);
        Assert.All(resources, r => Assert.Equal(existingAdmin.Id, r.CreatedById));

        var usersCount = await db.Users.CountAsync();
        Assert.Equal(2, usersCount);
    }

    [Fact]
    public async Task SeedAsync_WhenOtherUserExistsButNoAdminUser_FallsBackToExistingUser()
    {
        using var db = CreateInMemoryDbContext();
        var existingStudent = new User
        {
            Nickname = "student_one",
            SessionToken = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow
        };
        db.Users.Add(existingStudent);
        await db.SaveChangesAsync();

        var seeder = new ResourceSeeder(db, NullLogger<ResourceSeeder>.Instance);
        await seeder.SeedAsync();

        var resources = await db.Resources.ToListAsync();
        Assert.Equal(14, resources.Count);
        Assert.All(resources, r => Assert.Equal(existingStudent.Id, r.CreatedById));

        var usersCount = await db.Users.CountAsync();
        Assert.Equal(1, usersCount);
    }

    [Fact]
    public void Catalog_GetInitialResources_ReturnsExactly14Resources()
    {
        var resources = SeedResourcesCatalog.GetInitialResources(42);
        Assert.Equal(14, resources.Count);
        Assert.All(resources, r => Assert.Equal(42, r.CreatedById));
    }

    [Fact]
    public void Catalog_GetInitialResources_CoversAll7TopicsWithOneMarkdownAndOneLink()
    {
        var resources = SeedResourcesCatalog.GetInitialResources(1);

        var topicGroups = resources.GroupBy(r => r.Topic).ToList();
        Assert.Equal(7, topicGroups.Count);

        string[] expectedTopics =
        [
            TopicConstants.Dsa,
            TopicConstants.Dbms,
            TopicConstants.Os,
            TopicConstants.Cn,
            TopicConstants.Aptitude,
            TopicConstants.SystemDesign,
            TopicConstants.Hr
        ];

        foreach (var expectedTopic in expectedTopics)
        {
            var group = topicGroups.FirstOrDefault(g => g.Key == expectedTopic);
            Assert.NotNull(group);

            var list = group.ToList();
            Assert.Equal(2, list.Count);
            Assert.Single(list, r => r.Format == ResourceFormat.Markdown);
            Assert.Single(list, r => r.Format == ResourceFormat.Link);
        }
    }

    [Fact]
    public void Catalog_AllResources_HaveValidCommonMetadata()
    {
        var resources = SeedResourcesCatalog.GetInitialResources(1);

        foreach (var r in resources)
        {
            Assert.False(string.IsNullOrWhiteSpace(r.Title), $"Resource has empty title");
            Assert.True(r.Title.Length <= 200, $"Resource title exceeds 200 chars: {r.Title}");
            Assert.Contains(r.Topic, (IEnumerable<string>)TopicConstants.ResourceTopics);
            Assert.Contains(r.Format, new[] { ResourceFormat.Markdown, ResourceFormat.Link });
            Assert.Equal(0, r.UpvoteCount);
        }
    }

    [Fact]
    public void Catalog_MarkdownResources_HaveSubstantialContent()
    {
        var resources = SeedResourcesCatalog.GetInitialResources(1)
            .Where(r => r.Format == ResourceFormat.Markdown)
            .ToList();

        Assert.Equal(7, resources.Count);

        foreach (var r in resources)
        {
            Assert.NotNull(r.Content);
            Assert.False(string.IsNullOrWhiteSpace(r.Content));
            Assert.True(r.Content.Length >= 100, $"Markdown content too short ({r.Content.Length} chars) for {r.Title}");
            Assert.Null(r.Url);
        }
    }

    [Fact]
    public void Catalog_LinkResources_HaveValidHttpOrHttpsUrls()
    {
        var resources = SeedResourcesCatalog.GetInitialResources(1)
            .Where(r => r.Format == ResourceFormat.Link)
            .ToList();

        Assert.Equal(7, resources.Count);

        foreach (var r in resources)
        {
            Assert.NotNull(r.Url);
            Assert.False(string.IsNullOrWhiteSpace(r.Url));
            Assert.True(Uri.TryCreate(r.Url, UriKind.Absolute, out var uri) &&
                        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps),
                        $"Invalid URL '{r.Url}' for {r.Title}");
            Assert.Null(r.Content);
        }
    }
}
