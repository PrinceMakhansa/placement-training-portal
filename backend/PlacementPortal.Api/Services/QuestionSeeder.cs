using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Data.Seed;

namespace PlacementPortal.Api.Services;

public class QuestionSeeder(
    PlacementPortalDbContext db,
    ILogger<QuestionSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var exists = await db.Questions.AnyAsync(cancellationToken);
        if (exists)
        {
            logger.LogInformation("Question bank already contains questions. Skipping seed.");
            return;
        }

        var questions = SeedQuestionsCatalog.GetQuestions();
        var now = DateTime.UtcNow;

        foreach (var question in questions)
        {
            question.CreatedAt = now;
            question.UpdatedAt = now;
        }

        db.Questions.AddRange(questions);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Question bank seeded with {Count} questions.", questions.Count);
    }
}
