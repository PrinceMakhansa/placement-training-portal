using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Data.Seed;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Tests;

public class InterviewPromptSeederTests
{
    [Fact]
    public void Catalog_ContainsEnoughApprovedPromptsPerTopic()
    {
        var prompts = SeedInterviewPromptsCatalog.GetPrompts();

        Assert.NotEmpty(prompts);
        Assert.All(prompts, prompt =>
        {
            Assert.Equal(QuestionType.InterviewPrompt, prompt.Type);
            Assert.Equal(QuestionStatus.Approved, prompt.Status);
            Assert.Equal(QuestionSource.Admin, prompt.Source);
            Assert.False(string.IsNullOrWhiteSpace(prompt.Statement));
            Assert.False(string.IsNullOrWhiteSpace(prompt.ExpectedPoints));
            Assert.Contains(prompt.Topic, MockInterviewConstants.Topics);
        });

        foreach (var topic in MockInterviewConstants.Topics)
        {
            var count = prompts.Count(prompt => prompt.Topic == topic);
            Assert.True(
                count >= MockInterviewConstants.MaxQuestions,
                $"Topic '{topic}' has only {count} prompts; at least {MockInterviewConstants.MaxQuestions} are needed.");
        }
    }

    [Fact]
    public void Catalog_ExpectedPointsAreWithinSupportedRange()
    {
        foreach (var prompt in SeedInterviewPromptsCatalog.GetPrompts())
        {
            var points = System.Text.Json.JsonSerializer.Deserialize<string[]>(prompt.ExpectedPoints!);
            Assert.NotNull(points);
            Assert.InRange(points.Length, 1, 8);
            Assert.All(points, point => Assert.False(string.IsNullOrWhiteSpace(point)));
        }
    }

    [Fact]
    public async Task Seeder_FillsEveryTopicToMaxAndIsIdempotent()
    {
        var options = new DbContextOptionsBuilder<PlacementPortalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var db = new PlacementPortalDbContext(options);

        // Simulate the pre-existing bank: 3 interview-prep prompts, 0 DSA.
        db.Questions.AddRange(
            new Question
            {
                Title = "Behavioral: Resolving Team Conflict",
                Type = QuestionType.InterviewPrompt,
                Topic = TopicConstants.InterviewPrep,
                Difficulty = Difficulty.Medium,
                Statement = "Existing prompt",
                ExpectedPoints = "[\"point\"]",
                Status = QuestionStatus.Approved,
                Source = QuestionSource.Admin,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        await db.SaveChangesAsync();

        var sut = new InterviewPromptSeeder(db, NullLogger<InterviewPromptSeeder>.Instance);
        await sut.SeedAsync();

        foreach (var topic in MockInterviewConstants.Topics)
        {
            Assert.Equal(
                MockInterviewConstants.MaxQuestions,
                await db.Questions.CountAsync(q =>
                    q.Type == QuestionType.InterviewPrompt &&
                    q.Status == QuestionStatus.Approved &&
                    q.Topic == topic));
        }

        var total = await db.Questions.CountAsync();
        await sut.SeedAsync();
        Assert.Equal(total, await db.Questions.CountAsync());
        Assert.Equal(1, await db.Questions.CountAsync(q => q.Title == "Behavioral: Resolving Team Conflict"));
    }
}
