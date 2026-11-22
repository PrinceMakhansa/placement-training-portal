using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Data.Seed;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;

namespace PlacementPortal.Api.Services;

public class InterviewPromptSeeder(
    PlacementPortalDbContext db,
    ILogger<InterviewPromptSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var existingTitles = await db.Questions
            .Where(question => question.Type == QuestionType.InterviewPrompt)
            .Select(question => question.Title)
            .ToListAsync(cancellationToken);

        var countsByTopic = await db.Questions
            .Where(question => question.Type == QuestionType.InterviewPrompt &&
                               question.Status == QuestionStatus.Approved)
            .GroupBy(question => question.Topic)
            .Select(group => new { Topic = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Topic, group => group.Count, cancellationToken);

        var catalog = SeedInterviewPromptsCatalog.GetPrompts();
        var toAdd = new List<Question>();

        foreach (var topic in MockInterviewConstants.Topics)
        {
            var missing = MockInterviewConstants.MaxQuestions - countsByTopic.GetValueOrDefault(topic);
            if (missing <= 0)
            {
                continue;
            }

            toAdd.AddRange(catalog
                .Where(prompt => prompt.Topic == topic && !existingTitles.Contains(prompt.Title))
                .Take(missing));
        }

        if (toAdd.Count == 0)
        {
            logger.LogInformation("Interview prompt bank already has enough prompts. Skipping.");
            return;
        }

        var now = DateTime.UtcNow;
        foreach (var prompt in toAdd)
        {
            prompt.CreatedAt = now;
            prompt.UpdatedAt = now;
        }

        db.Questions.AddRange(toAdd);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seeded {Count} additional interview prompts.", toAdd.Count);
    }
}
