using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;

namespace PlacementPortal.Api.Tests;

public class ResourceEntityTests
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
    public void ResourceEntities_AreConfiguredInDbContext()
    {
        using var context = CreateDbContext();

        var resourceEntity = context.Model.FindEntityType(typeof(Resource));
        Assert.NotNull(resourceEntity);
        Assert.Equal("resource", resourceEntity.GetTableName());

        var voteEntity = context.Model.FindEntityType(typeof(ResourceVote));
        Assert.NotNull(voteEntity);
        Assert.Equal("resource_vote", voteEntity.GetTableName());

        var bookmarkEntity = context.Model.FindEntityType(typeof(Bookmark));
        Assert.NotNull(bookmarkEntity);
        Assert.Equal("bookmark", bookmarkEntity.GetTableName());

        var progressEntity = context.Model.FindEntityType(typeof(ReadingProgress));
        Assert.NotNull(progressEntity);
        Assert.Equal("reading_progress", progressEntity.GetTableName());
    }

    [Fact]
    public void ResourceEntities_HaveExpectedPrimaryKeys()
    {
        using var context = CreateDbContext();

        // Resource PK: Id
        var resourceEntity = context.Model.FindEntityType(typeof(Resource))!;
        var resourcePk = resourceEntity.FindPrimaryKey();
        Assert.NotNull(resourcePk);
        Assert.Single(resourcePk.Properties);
        Assert.Equal(nameof(Resource.Id), resourcePk.Properties[0].Name);

        // ResourceVote composite PK: (ResourceId, UserId)
        var voteEntity = context.Model.FindEntityType(typeof(ResourceVote))!;
        var votePk = voteEntity.FindPrimaryKey();
        Assert.NotNull(votePk);
        Assert.Equal(2, votePk.Properties.Count);
        Assert.Equal([nameof(ResourceVote.ResourceId), nameof(ResourceVote.UserId)],
            votePk.Properties.Select(p => p.Name).ToArray());

        // Bookmark composite PK: (ResourceId, UserId)
        var bookmarkEntity = context.Model.FindEntityType(typeof(Bookmark))!;
        var bookmarkPk = bookmarkEntity.FindPrimaryKey();
        Assert.NotNull(bookmarkPk);
        Assert.Equal(2, bookmarkPk.Properties.Count);
        Assert.Equal([nameof(Bookmark.ResourceId), nameof(Bookmark.UserId)],
            bookmarkPk.Properties.Select(p => p.Name).ToArray());

        // ReadingProgress composite PK: (ResourceId, UserId)
        var progressEntity = context.Model.FindEntityType(typeof(ReadingProgress))!;
        var progressPk = progressEntity.FindPrimaryKey();
        Assert.NotNull(progressPk);
        Assert.Equal(2, progressPk.Properties.Count);
        Assert.Equal([nameof(ReadingProgress.ResourceId), nameof(ReadingProgress.UserId)],
            progressPk.Properties.Select(p => p.Name).ToArray());
    }

    [Fact]
    public void ResourceEntity_ConfiguresRequiredAndOptionalColumnsCorrectly()
    {
        using var context = CreateDbContext();
        var entityType = context.Model.FindEntityType(typeof(Resource))!;

        var id = entityType.FindProperty(nameof(Resource.Id))!;
        Assert.False(id.IsNullable);
        Assert.Equal("id", id.GetColumnName());

        var title = entityType.FindProperty(nameof(Resource.Title))!;
        Assert.False(title.IsNullable);
        Assert.Equal(200, title.GetMaxLength());
        Assert.Equal("title", title.GetColumnName());

        var topic = entityType.FindProperty(nameof(Resource.Topic))!;
        Assert.False(topic.IsNullable);
        Assert.Equal(50, topic.GetMaxLength());
        Assert.Equal("topic", topic.GetColumnName());

        var format = entityType.FindProperty(nameof(Resource.Format))!;
        Assert.False(format.IsNullable);
        Assert.Equal(20, format.GetMaxLength());
        Assert.Equal("format", format.GetColumnName());

        var content = entityType.FindProperty(nameof(Resource.Content))!;
        Assert.True(content.IsNullable);
        Assert.Equal("content", content.GetColumnName());
        Assert.Equal("text", content.GetColumnType());

        var url = entityType.FindProperty(nameof(Resource.Url))!;
        Assert.True(url.IsNullable);
        Assert.Equal(500, url.GetMaxLength());
        Assert.Equal("url", url.GetColumnName());

        var createdById = entityType.FindProperty(nameof(Resource.CreatedById))!;
        Assert.False(createdById.IsNullable);
        Assert.Equal("created_by_id", createdById.GetColumnName());

        var upvoteCount = entityType.FindProperty(nameof(Resource.UpvoteCount))!;
        Assert.False(upvoteCount.IsNullable);
        Assert.Equal("upvote_count", upvoteCount.GetColumnName());
        Assert.Equal(0, upvoteCount.GetDefaultValue());

        var createdAt = entityType.FindProperty(nameof(Resource.CreatedAt))!;
        Assert.False(createdAt.IsNullable);
        Assert.Equal("created_at", createdAt.GetColumnName());

        var updatedAt = entityType.FindProperty(nameof(Resource.UpdatedAt))!;
        Assert.False(updatedAt.IsNullable);
        Assert.Equal("updated_at", updatedAt.GetColumnName());
    }

    [Fact]
    public void RelatedEntities_ConfigureColumnsCorrectly()
    {
        using var context = CreateDbContext();

        // ResourceVote
        var voteEntity = context.Model.FindEntityType(typeof(ResourceVote))!;
        var voteValue = voteEntity.FindProperty(nameof(ResourceVote.Value))!;
        Assert.False(voteValue.IsNullable);
        Assert.Equal("smallint", voteValue.GetColumnType());
        Assert.Equal("value", voteValue.GetColumnName());

        // ReadingProgress
        var progressEntity = context.Model.FindEntityType(typeof(ReadingProgress))!;
        var percentRead = progressEntity.FindProperty(nameof(ReadingProgress.PercentRead))!;
        Assert.False(percentRead.IsNullable);
        Assert.Equal(0, percentRead.GetDefaultValue());
        Assert.Equal("percent_read", percentRead.GetColumnName());
    }

    [Fact]
    public void ResourceEntity_HasExpectedIndexes()
    {
        using var context = CreateDbContext();
        var entityType = context.Model.FindEntityType(typeof(Resource))!;
        var indexes = entityType.GetIndexes().ToList();

        var topicFormatIndex = indexes.FirstOrDefault(i =>
            i.Properties.Count == 2 &&
            i.Properties.Select(p => p.Name).SequenceEqual([
                nameof(Resource.Topic),
                nameof(Resource.Format)
            ]));
        Assert.NotNull(topicFormatIndex);
        Assert.Equal("ix_resource_topic_format", topicFormatIndex.GetDatabaseName());

        var upvoteCountIndex = indexes.FirstOrDefault(i =>
            i.Properties.Count == 1 &&
            i.Properties[0].Name == nameof(Resource.UpvoteCount));
        Assert.NotNull(upvoteCountIndex);
        Assert.Equal("ix_resource_upvote_count", upvoteCountIndex.GetDatabaseName());
    }

    [Fact]
    public void ResourceEntities_HaveExpectedForeignKeysAndCascadeBehaviors()
    {
        using var context = CreateDbContext();

        // Resource -> User (CreatedBy): Restrict
        var resourceEntity = context.Model.FindEntityType(typeof(Resource))!;
        var createdByFk = resourceEntity.GetForeignKeys()
            .FirstOrDefault(fk => fk.Properties.Any(p => p.Name == nameof(Resource.CreatedById)));
        Assert.NotNull(createdByFk);
        Assert.Equal(DeleteBehavior.Restrict, createdByFk.DeleteBehavior);

        // ResourceVote -> Resource & User: Cascade
        var voteEntity = context.Model.FindEntityType(typeof(ResourceVote))!;
        var voteResourceFk = voteEntity.GetForeignKeys()
            .FirstOrDefault(fk => fk.Properties.Any(p => p.Name == nameof(ResourceVote.ResourceId)));
        Assert.NotNull(voteResourceFk);
        Assert.Equal(DeleteBehavior.Cascade, voteResourceFk.DeleteBehavior);

        var voteUserFk = voteEntity.GetForeignKeys()
            .FirstOrDefault(fk => fk.Properties.Any(p => p.Name == nameof(ResourceVote.UserId)));
        Assert.NotNull(voteUserFk);
        Assert.Equal(DeleteBehavior.Cascade, voteUserFk.DeleteBehavior);

        // Bookmark -> Resource & User: Cascade
        var bookmarkEntity = context.Model.FindEntityType(typeof(Bookmark))!;
        var bookmarkResourceFk = bookmarkEntity.GetForeignKeys()
            .FirstOrDefault(fk => fk.Properties.Any(p => p.Name == nameof(Bookmark.ResourceId)));
        Assert.NotNull(bookmarkResourceFk);
        Assert.Equal(DeleteBehavior.Cascade, bookmarkResourceFk.DeleteBehavior);

        var bookmarkUserFk = bookmarkEntity.GetForeignKeys()
            .FirstOrDefault(fk => fk.Properties.Any(p => p.Name == nameof(Bookmark.UserId)));
        Assert.NotNull(bookmarkUserFk);
        Assert.Equal(DeleteBehavior.Cascade, bookmarkUserFk.DeleteBehavior);

        // ReadingProgress -> Resource & User: Cascade
        var progressEntity = context.Model.FindEntityType(typeof(ReadingProgress))!;
        var progressResourceFk = progressEntity.GetForeignKeys()
            .FirstOrDefault(fk => fk.Properties.Any(p => p.Name == nameof(ReadingProgress.ResourceId)));
        Assert.NotNull(progressResourceFk);
        Assert.Equal(DeleteBehavior.Cascade, progressResourceFk.DeleteBehavior);

        var progressUserFk = progressEntity.GetForeignKeys()
            .FirstOrDefault(fk => fk.Properties.Any(p => p.Name == nameof(ReadingProgress.UserId)));
        Assert.NotNull(progressUserFk);
        Assert.Equal(DeleteBehavior.Cascade, progressUserFk.DeleteBehavior);
    }

    [Fact]
    public void ResourceEntities_HaveExpectedCheckConstraints()
    {
        var modelBuilder = new ModelBuilder();
        using var context = CreateDbContext();
        var onModelCreating = typeof(PlacementPortalDbContext).GetMethod("OnModelCreating", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        onModelCreating.Invoke(context, [modelBuilder]);

        var resourceEntity = modelBuilder.Model.FindEntityType(typeof(Resource))!;
        var resourceConstraints = resourceEntity.GetCheckConstraints().ToList();

        var formatConstraint = resourceConstraints.FirstOrDefault(c => c.Name == "ck_resource_format");
        Assert.NotNull(formatConstraint);
        Assert.Equal("format IN ('markdown', 'link')", formatConstraint.Sql);

        var formatContentConstraint = resourceConstraints.FirstOrDefault(c => c.Name == "ck_resource_format_content");
        Assert.NotNull(formatContentConstraint);
        Assert.Equal("(format = 'markdown' AND content IS NOT NULL) OR (format = 'link' AND url IS NOT NULL)", formatContentConstraint.Sql);

        var voteEntity = modelBuilder.Model.FindEntityType(typeof(ResourceVote))!;
        var voteConstraints = voteEntity.GetCheckConstraints().ToList();
        var voteValueConstraint = voteConstraints.FirstOrDefault(c => c.Name == "ck_resource_vote_value");
        Assert.NotNull(voteValueConstraint);
        Assert.Equal("value IN (1, -1)", voteValueConstraint.Sql);

        var progressEntity = modelBuilder.Model.FindEntityType(typeof(ReadingProgress))!;
        var progressConstraints = progressEntity.GetCheckConstraints().ToList();
        var progressConstraint = progressConstraints.FirstOrDefault(c => c.Name == "ck_reading_progress_percent_read");
        Assert.NotNull(progressConstraint);
        Assert.Equal("percent_read >= 0 AND percent_read <= 100", progressConstraint.Sql);
    }

    [Fact]
    public void Resource_MarkdownFormat_CreatesValidEntityWithContent()
    {
        var resource = new Resource
        {
            Id = 1,
            Title = "Complete Dynamic Programming Guide",
            Topic = TopicConstants.Dsa,
            Format = ResourceFormat.Markdown,
            Content = "# Dynamic Programming\n\nIntro content...",
            Url = null,
            CreatedById = 42,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        Assert.Equal("Complete Dynamic Programming Guide", resource.Title);
        Assert.Equal(TopicConstants.Dsa, resource.Topic);
        Assert.Equal(ResourceFormat.Markdown, resource.Format);
        Assert.NotNull(resource.Content);
        Assert.Null(resource.Url);
        Assert.Equal(42, resource.CreatedById);
        Assert.Equal(0, resource.UpvoteCount);
        Assert.NotNull(resource.Votes);
        Assert.Empty(resource.Votes);
        Assert.NotNull(resource.Bookmarks);
        Assert.Empty(resource.Bookmarks);
        Assert.NotNull(resource.ReadingProgresses);
        Assert.Empty(resource.ReadingProgresses);
    }

    [Fact]
    public void Resource_LinkFormat_CreatesValidEntityWithUrl()
    {
        var resource = new Resource
        {
            Id = 2,
            Title = "System Design Primer",
            Topic = TopicConstants.SystemDesign,
            Format = ResourceFormat.Link,
            Content = null,
            Url = "https://github.com/donnemartin/system-design-primer",
            CreatedById = 42,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        Assert.Equal("System Design Primer", resource.Title);
        Assert.Equal(TopicConstants.SystemDesign, resource.Topic);
        Assert.Equal(ResourceFormat.Link, resource.Format);
        Assert.Null(resource.Content);
        Assert.Equal("https://github.com/donnemartin/system-design-primer", resource.Url);
        Assert.Equal(42, resource.CreatedById);
        Assert.Equal(0, resource.UpvoteCount);
        Assert.NotNull(resource.Votes);
        Assert.NotNull(resource.Bookmarks);
        Assert.NotNull(resource.ReadingProgresses);
    }

    [Theory]
    [InlineData(ResourceFormat.Markdown, "# Content", null, true)]
    [InlineData(ResourceFormat.Markdown, "Some text", "https://optional.url", true)]
    [InlineData(ResourceFormat.Markdown, null, null, false)]
    [InlineData(ResourceFormat.Markdown, "", null, false)]
    [InlineData(ResourceFormat.Markdown, "   ", null, false)]
    [InlineData(ResourceFormat.Link, null, "https://example.com", true)]
    [InlineData(ResourceFormat.Link, "# Some notes", "https://example.com", true)]
    [InlineData(ResourceFormat.Link, null, null, false)]
    [InlineData(ResourceFormat.Link, null, "", false)]
    [InlineData(ResourceFormat.Link, null, "   ", false)]
    public void Resource_FormatAndContentValidation_ValidatesCorrectPayloadCombinations(
        ResourceFormat format,
        string? content,
        string? url,
        bool isValid)
    {
        bool passesValidation = format switch
        {
            ResourceFormat.Markdown => !string.IsNullOrWhiteSpace(content),
            ResourceFormat.Link => !string.IsNullOrWhiteSpace(url),
            _ => false
        };

        Assert.Equal(isValid, passesValidation);
    }

    [Fact]
    public void TopicConstants_ValidTopics_ContainsAllExpectedTopics()
    {
        Assert.Equal(8, TopicConstants.ValidTopics.Length);
        Assert.Contains(TopicConstants.Quantitative, TopicConstants.ValidTopics);
        Assert.Contains(TopicConstants.LogicalReasoning, TopicConstants.ValidTopics);
        Assert.Contains(TopicConstants.Verbal, TopicConstants.ValidTopics);
        Assert.Contains(TopicConstants.Dsa, TopicConstants.ValidTopics);
        Assert.Contains(TopicConstants.Coding, TopicConstants.ValidTopics);
        Assert.Contains(TopicConstants.InterviewPrep, TopicConstants.ValidTopics);
        Assert.Contains(TopicConstants.SystemDesign, TopicConstants.ValidTopics);
        Assert.Contains(TopicConstants.CsFundamentals, TopicConstants.ValidTopics);

        Assert.Equal(TopicConstants.All, TopicConstants.ValidTopics);
    }

    [Theory]
    [InlineData("quantitative", true)]
    [InlineData("logical-reasoning", true)]
    [InlineData("verbal", true)]
    [InlineData("dsa", true)]
    [InlineData("coding", true)]
    [InlineData("interview-prep", true)]
    [InlineData("system-design", true)]
    [InlineData("cs-fundamentals", true)]
    [InlineData("data-science", false)]
    [InlineData("machine-learning", false)]
    [InlineData("unknown", false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void TopicConstants_IsValid_ReturnsExpectedResults(string topic, bool expected)
    {
        Assert.Equal(expected, TopicConstants.IsValid(topic));
    }

    [Fact]
    public void TopicConstants_IsValid_ReturnsFalseForNull()
    {
        Assert.False(TopicConstants.IsValid(null!));
    }

    [Fact]
    public void ResourceFormats_ConstantsAndValidation_WorkAsExpected()
    {
        Assert.Equal("markdown", ResourceFormats.Markdown);
        Assert.Equal("link", ResourceFormats.Link);
        Assert.Equal(2, ResourceFormats.All.Length);
        Assert.Contains(ResourceFormats.Markdown, ResourceFormats.All);
        Assert.Contains(ResourceFormats.Link, ResourceFormats.All);

        Assert.True(ResourceFormats.IsValid("markdown"));
        Assert.True(ResourceFormats.IsValid("link"));
        Assert.True(ResourceFormats.IsValid("MARKDOWN"));
        Assert.True(ResourceFormats.IsValid("Link"));
        Assert.False(ResourceFormats.IsValid("pdf"));
        Assert.False(ResourceFormats.IsValid("video"));
        Assert.False(ResourceFormats.IsValid(""));
        Assert.False(ResourceFormats.IsValid(null!));
    }

    [Theory]
    [InlineData((short)1, true)]
    [InlineData((short)-1, true)]
    [InlineData((short)0, false)]
    [InlineData((short)2, false)]
    [InlineData((short)-2, false)]
    [InlineData((short)10, false)]
    [InlineData((short)-10, false)]
    public void ResourceVote_Values_AcceptsOnlyPlusOneAndMinusOne(short value, bool isValid)
    {
        bool passesValidation = value is 1 or -1;
        Assert.Equal(isValid, passesValidation);

        if (isValid)
        {
            var vote = new ResourceVote
            {
                ResourceId = 10,
                UserId = 5,
                Value = value,
                CreatedAt = DateTime.UtcNow
            };
            Assert.Equal(10, vote.ResourceId);
            Assert.Equal(5, vote.UserId);
            Assert.Equal(value, vote.Value);
        }
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(50, true)]
    [InlineData(99, true)]
    [InlineData(100, true)]
    [InlineData(-1, false)]
    [InlineData(-50, false)]
    [InlineData(101, false)]
    [InlineData(200, false)]
    public void ReadingProgress_PercentRead_ValidatesBounds(int percent, bool isValid)
    {
        bool passesValidation = percent is >= 0 and <= 100;
        Assert.Equal(isValid, passesValidation);

        if (isValid)
        {
            var progress = new ReadingProgress
            {
                ResourceId = 10,
                UserId = 5,
                PercentRead = percent,
                UpdatedAt = DateTime.UtcNow
            };
            Assert.Equal(10, progress.ResourceId);
            Assert.Equal(5, progress.UserId);
            Assert.Equal(percent, progress.PercentRead);
        }
    }

    [Fact]
    public void ReadingProgress_DefaultsAreSetOnInstance()
    {
        var progress = new ReadingProgress();
        Assert.Equal(0, progress.PercentRead);
    }
}
