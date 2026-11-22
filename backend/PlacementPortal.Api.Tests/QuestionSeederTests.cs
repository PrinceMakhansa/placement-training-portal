using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Data.Seed;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Services;

namespace PlacementPortal.Api.Tests;

public class QuestionSeederTests
{
    private static PlacementPortalDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<PlacementPortalDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new PlacementPortalDbContext(options);
    }

    [Fact]
    public async Task SeedAsync_WhenDatabaseIsEmpty_SeedsQuestionsSuccessfully()
    {
        using var db = CreateInMemoryDbContext();
        var seeder = new QuestionSeeder(db, NullLogger<QuestionSeeder>.Instance);

        await seeder.SeedAsync();

        var questions = await db.Questions.ToListAsync();
        Assert.InRange(questions.Count, 50, 70);

        // Verify timestamps populated
        Assert.All(questions, q =>
        {
            Assert.True(q.CreatedAt > DateTime.MinValue);
            Assert.True(q.UpdatedAt > DateTime.MinValue);
        });
    }

    [Fact]
    public async Task SeedAsync_WhenCalledMultipleTimes_IsIdempotent()
    {
        using var db = CreateInMemoryDbContext();
        var seeder = new QuestionSeeder(db, NullLogger<QuestionSeeder>.Instance);

        await seeder.SeedAsync();
        var countAfterFirstSeed = await db.Questions.CountAsync();

        await seeder.SeedAsync();
        var countAfterSecondSeed = await db.Questions.CountAsync();

        Assert.Equal(countAfterFirstSeed, countAfterSecondSeed);
    }

    [Fact]
    public async Task SeedAsync_WhenQuestionsAlreadyExist_DoesNotModifyDatabase()
    {
        using var db = CreateInMemoryDbContext();
        var existingQuestion = new Question
        {
            Title = "Pre-existing question",
            Type = QuestionType.Mcq,
            Topic = "quantitative",
            Difficulty = Difficulty.Easy,
            Statement = "Sample statement",
            Options = "[\"A\", \"B\"]",
            CorrectOptionIndex = 0,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.Questions.Add(existingQuestion);
        await db.SaveChangesAsync();

        var seeder = new QuestionSeeder(db, NullLogger<QuestionSeeder>.Instance);
        await seeder.SeedAsync();

        var questions = await db.Questions.ToListAsync();
        Assert.Single(questions);
        Assert.Equal("Pre-existing question", questions[0].Title);
    }

    [Fact]
    public void Catalog_ContainsBetween35And45Questions()
    {
        var questions = SeedQuestionsCatalog.GetQuestions();
        Assert.InRange(questions.Count, 50, 70);
    }

    [Fact]
    public void Catalog_CoversAllRequiredTopics()
    {
        var questions = SeedQuestionsCatalog.GetQuestions();
        var topics = questions.Select(q => q.Topic).Distinct().ToHashSet();

        string[] expectedTopics =
        [
            "quantitative",
            "logical-reasoning",
            "verbal",
            "dsa",
            "coding",
            "interview-prep",
            "system-design",
            "cs-fundamentals"
        ];

        foreach (var expectedTopic in expectedTopics)
        {
            Assert.Contains(expectedTopic, topics);
        }
    }

    [Fact]
    public void Catalog_CoversAllQuestionTypes()
    {
        var questions = SeedQuestionsCatalog.GetQuestions();
        var types = questions.Select(q => q.Type).Distinct().ToHashSet();

        Assert.Contains(QuestionType.Mcq, types);
        Assert.Contains(QuestionType.Coding, types);
        Assert.Contains(QuestionType.InterviewPrompt, types);
    }

    [Fact]
    public void Catalog_CoversAllDifficulties()
    {
        var questions = SeedQuestionsCatalog.GetQuestions();
        var difficulties = questions.Select(q => q.Difficulty).Distinct().ToHashSet();

        Assert.Contains(Difficulty.Easy, difficulties);
        Assert.Contains(Difficulty.Medium, difficulties);
        Assert.Contains(Difficulty.Hard, difficulties);
    }

    [Fact]
    public void Catalog_AllQuestions_HaveValidCommonMetadata()
    {
        var questions = SeedQuestionsCatalog.GetQuestions();

        foreach (var q in questions)
        {
            Assert.False(string.IsNullOrWhiteSpace(q.Title), $"Question has empty title: {q.Title}");
            Assert.True(q.Title.Length <= 200, $"Question title exceeds 200 characters: {q.Title}");
            Assert.False(string.IsNullOrWhiteSpace(q.Statement), $"Question statement is empty: {q.Title}");
            Assert.Contains(q.Type, QuestionType.All);
            Assert.Contains(q.Difficulty, Difficulty.All);
            Assert.Equal(QuestionStatus.Approved, q.Status);
            Assert.Equal(QuestionSource.Admin, q.Source);
        }
    }

    [Fact]
    public void Catalog_McqQuestions_ComplyWithDomainRules()
    {
        var mcqs = SeedQuestionsCatalog.GetQuestions()
            .Where(q => q.Type == QuestionType.Mcq)
            .ToList();

        Assert.True(mcqs.Count >= 20, $"Expected at least 20 MCQs, got {mcqs.Count}");

        foreach (var q in mcqs)
        {
            Assert.NotNull(q.Options);
            var options = JsonSerializer.Deserialize<List<string>>(q.Options);
            Assert.NotNull(options);
            Assert.InRange(options.Count, 2, 5);
            Assert.All(options, opt => Assert.False(string.IsNullOrWhiteSpace(opt)));

            Assert.NotNull(q.CorrectOptionIndex);
            Assert.InRange(q.CorrectOptionIndex.Value, 0, options.Count - 1);

            // Other type-specific fields must be null
            Assert.Null(q.Language);
            Assert.Null(q.StarterCode);
            Assert.Null(q.TestCases);
            Assert.Null(q.ExpectedPoints);
        }
    }

    [Fact]
    public void Catalog_CodingQuestions_ComplyWithDomainRules()
    {
        var codingQuestions = SeedQuestionsCatalog.GetQuestions()
            .Where(q => q.Type == QuestionType.Coding)
            .ToList();

        Assert.True(codingQuestions.Count >= 6, $"Expected at least 6 coding questions, got {codingQuestions.Count}");

        foreach (var q in codingQuestions)
        {
            Assert.NotNull(q.Language);
            Assert.Contains(q.Language, new[] { "javascript", "python" });

            Assert.False(string.IsNullOrWhiteSpace(q.StarterCode), $"Starter code missing for {q.Title}");

            Assert.NotNull(q.TestCases);
            using var doc = JsonDocument.Parse(q.TestCases);
            Assert.Equal(JsonValueKind.Array, doc.RootElement.ValueKind);

            var testCases = doc.RootElement.EnumerateArray().ToList();
            Assert.InRange(testCases.Count, 1, 10);

            var hasSample = false;
            foreach (var tc in testCases)
            {
                Assert.True(tc.TryGetProperty("input", out var inputProp));
                Assert.False(string.IsNullOrWhiteSpace(inputProp.GetString()));

                Assert.True(tc.TryGetProperty("expectedOutput", out var outputProp));
                Assert.False(string.IsNullOrWhiteSpace(outputProp.GetString()));

                Assert.True(tc.TryGetProperty("isSample", out var isSampleProp));
                if (isSampleProp.GetBoolean())
                {
                    hasSample = true;
                }
            }

            Assert.True(hasSample, $"Coding question '{q.Title}' has no test case with isSample: true");

            // MCQ & Interview prompt specific fields must be null
            Assert.Null(q.Options);
            Assert.Null(q.CorrectOptionIndex);
            Assert.Null(q.ExpectedPoints);
        }
    }

    [Fact]
    public void Catalog_InterviewPrompts_ComplyWithDomainRules()
    {
        var prompts = SeedQuestionsCatalog.GetQuestions()
            .Where(q => q.Type == QuestionType.InterviewPrompt)
            .ToList();

        Assert.True(prompts.Count >= 5, $"Expected at least 5 interview prompts, got {prompts.Count}");

        foreach (var q in prompts)
        {
            Assert.NotNull(q.ExpectedPoints);
            var points = JsonSerializer.Deserialize<List<string>>(q.ExpectedPoints);
            Assert.NotNull(points);
            Assert.InRange(points.Count, 1, 8);
            Assert.All(points, pt => Assert.False(string.IsNullOrWhiteSpace(pt)));

            // Other type-specific fields must be null
            Assert.Null(q.Options);
            Assert.Null(q.CorrectOptionIndex);
            Assert.Null(q.Language);
            Assert.Null(q.StarterCode);
            Assert.Null(q.TestCases);
        }
    }
}
