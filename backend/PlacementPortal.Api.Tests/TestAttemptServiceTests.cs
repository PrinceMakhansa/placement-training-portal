using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;
using Xunit;

namespace PlacementPortal.Api.Tests;

public class TestAttemptServiceTests
{
    private class FakePistonService : IPistonService
    {
        public Func<string, string, string, PistonExecutionResult>? OnExecute { get; set; }
        public int CallCount { get; private set; }
        public List<(string Language, string Code, string Stdin)> Calls { get; } = new();

        public Task<PistonExecutionResult> ExecuteCodeAsync(
            string language,
            string code,
            string stdin,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            Calls.Add((language, code, stdin));

            if (OnExecute != null)
            {
                return Task.FromResult(OnExecute(language, code, stdin));
            }

            return Task.FromResult(new PistonExecutionResult(
                Success: true,
                ExitCode: 0,
                Stdout: "output\n",
                Stderr: string.Empty,
                CompileError: null,
                TimedOut: false
            ));
        }
    }

    private class SpyScoringService : IScoringService
    {
        private readonly IScoringService _inner;
        public int CallCount { get; private set; }

        public SpyScoringService(IScoringService inner)
        {
            _inner = inner;
        }

        public async Task<AttemptScoreResult> ScoreAttemptAsync(
            Test test,
            IReadOnlyList<Question> questions,
            IReadOnlyList<UserAnswer> answers,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            return await _inner.ScoreAttemptAsync(test, questions, answers, cancellationToken);
        }
    }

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

    private static async Task<User> SeedUserAsync(PlacementPortalDbContext db, string nickname = "student1")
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

    private static async Task<Test> SeedTestWithQuestionsAsync(PlacementPortalDbContext db, User user)
    {
        var q1 = new Question
        {
            Title = "What is 2+2?",
            Type = QuestionType.Mcq,
            Topic = "csharp",
            Difficulty = Difficulty.Easy,
            Statement = "Calculate 2+2",
            Options = JsonSerializer.Serialize(new[] { "1", "2", "3", "4" }, JsonOptions),
            CorrectOptionIndex = 3,
            Explanation = "2 + 2 = 4",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var codingCases = new List<CodingTestCaseDto>
        {
            new("input1", "output1", IsSample: true),
            new("input2", "output2", IsSample: true),
            new("hidden_input", "hidden_output", IsSample: false)
        };

        var q2 = new Question
        {
            Title = "Print hello",
            Type = QuestionType.Coding,
            Topic = "csharp",
            Difficulty = Difficulty.Medium,
            Statement = "Print hello string",
            Language = "csharp",
            StarterCode = "// write code here",
            TestCases = JsonSerializer.Serialize(codingCases, JsonOptions),
            Explanation = "Use Console.WriteLine",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.Questions.AddRange(q1, q2);
        await db.SaveChangesAsync();

        var test = new Test
        {
            CreatedById = user.Id,
            Type = QuestionType.Mcq,
            Topics = JsonSerializer.Serialize(new[] { "csharp" }, JsonOptions),
            Difficulty = Difficulty.Easy,
            QuestionCount = 2,
            TimeLimitMinutes = 30,
            Mode = TestMode.Normal,
            CreatedAt = DateTime.UtcNow
        };

        test.Questions.Add(new TestQuestion { TestId = test.Id, QuestionId = q1.Id, OrderIndex = 1, Question = q1 });
        test.Questions.Add(new TestQuestion { TestId = test.Id, QuestionId = q2.Id, OrderIndex = 2, Question = q2 });

        db.Tests.Add(test);
        await db.SaveChangesAsync();

        return test;
    }

    [Fact]
    public async Task StartAttempt_ReturnsSanitizedQuestions_WithoutCorrectAnswersOrHiddenTestCases()
    {
        using var db = CreateDbContext();
        var fakePiston = new FakePistonService();
        var scoringService = new ScoringService(fakePiston, NullLogger<ScoringService>.Instance);
        var sut = new TestAttemptService(db, fakePiston, scoringService, NullLogger<TestAttemptService>.Instance);

        var user = await SeedUserAsync(db);
        var test = await SeedTestWithQuestionsAsync(db, user);

        var response = await sut.StartAttemptAsync(test.Id, user.Id);

        Assert.NotNull(response);
        Assert.Equal(test.Id, response.TestId);
        Assert.Equal(AttemptStatus.InProgress, response.Status);
        Assert.Equal(test.TimeLimitMinutes, response.TimeLimitMinutes);
        Assert.Equal(2, response.Questions.Count);

        // Verify MCQ question sanitization
        var mcq = response.Questions.First(q => q.Type == QuestionType.Mcq);
        Assert.NotNull(mcq.Options);
        Assert.Equal(4, mcq.Options.Count);
        // CorrectOptionIndex and Explanation are not exposed on SanitizedQuestionDto

        // Verify Coding question sanitization
        var coding = response.Questions.First(q => q.Type == QuestionType.Coding);
        Assert.NotNull(coding.SampleTestCases);
        Assert.Equal(2, coding.SampleTestCases.Count);
        Assert.All(coding.SampleTestCases, tc => Assert.True(tc.IsSample));
        Assert.DoesNotContain(coding.SampleTestCases, tc => tc.Input == "hidden_input");

        // Verify attempt persisted in DB
        var savedAttempt = await db.TestAttempts.FirstOrDefaultAsync(a => a.Id == response.AttemptId);
        Assert.NotNull(savedAttempt);
        Assert.Equal(AttemptStatus.InProgress, savedAttempt.Status);
        Assert.True(savedAttempt.ExpiresAt > DateTime.UtcNow);
    }

    [Fact]
    public async Task StartAttempt_WhenAttemptAlreadyInProgress_ThrowsConflictException()
    {
        using var db = CreateDbContext();
        var fakePiston = new FakePistonService();
        var scoringService = new ScoringService(fakePiston, NullLogger<ScoringService>.Instance);
        var sut = new TestAttemptService(db, fakePiston, scoringService, NullLogger<TestAttemptService>.Instance);

        var user = await SeedUserAsync(db);
        var test = await SeedTestWithQuestionsAsync(db, user);

        // Start first attempt
        await sut.StartAttemptAsync(test.Id, user.Id);

        // Attempting to start a second attempt should fail with 409 ATTEMPT_IN_PROGRESS
        var ex = await Assert.ThrowsAsync<ApiException>(() => sut.StartAttemptAsync(test.Id, user.Id));
        Assert.Equal(409, ex.StatusCode);
        Assert.Equal("ATTEMPT_IN_PROGRESS", ex.Code);
    }

    [Fact]
    public async Task GetAttemptProgress_ReturnsRemainingTimeAndSavedAnswers()
    {
        using var db = CreateDbContext();
        var fakePiston = new FakePistonService();
        var scoringService = new ScoringService(fakePiston, NullLogger<ScoringService>.Instance);
        var sut = new TestAttemptService(db, fakePiston, scoringService, NullLogger<TestAttemptService>.Instance);

        var user = await SeedUserAsync(db);
        var test = await SeedTestWithQuestionsAsync(db, user);

        var startResponse = await sut.StartAttemptAsync(test.Id, user.Id);
        var mcqQuestion = startResponse.Questions.First(q => q.Type == QuestionType.Mcq);

        // Save an answer
        await sut.SaveAnswerAsync(startResponse.AttemptId, mcqQuestion.Id, user.Id, new SaveAnswerRequest(SelectedOptionIndex: 3));

        // Get progress
        var progress = await sut.GetAttemptProgressAsync(startResponse.AttemptId, user.Id);

        Assert.Equal(startResponse.AttemptId, progress.AttemptId);
        Assert.Equal(test.Id, progress.TestId);
        Assert.Equal(AttemptStatus.InProgress, progress.Status);
        Assert.True(progress.RemainingSeconds > 0 && progress.RemainingSeconds <= 30 * 60);
        Assert.Single(progress.Answers);
        Assert.Equal(mcqQuestion.Id, progress.Answers[0].QuestionId);
        Assert.Equal(3, progress.Answers[0].SelectedOptionIndex);
    }

    [Fact]
    public async Task SaveAnswer_UpsertsProperly()
    {
        using var db = CreateDbContext();
        var fakePiston = new FakePistonService();
        var scoringService = new ScoringService(fakePiston, NullLogger<ScoringService>.Instance);
        var sut = new TestAttemptService(db, fakePiston, scoringService, NullLogger<TestAttemptService>.Instance);

        var user = await SeedUserAsync(db);
        var test = await SeedTestWithQuestionsAsync(db, user);
        var startResponse = await sut.StartAttemptAsync(test.Id, user.Id);
        var mcqQuestion = startResponse.Questions.First(q => q.Type == QuestionType.Mcq);

        // First save (insert)
        var saveResult1 = await sut.SaveAnswerAsync(
            startResponse.AttemptId,
            mcqQuestion.Id,
            user.Id,
            new SaveAnswerRequest(SelectedOptionIndex: 1));

        Assert.Equal(mcqQuestion.Id, saveResult1.QuestionId);

        var answersCount = await db.UserAnswers.CountAsync(a => a.AttemptId == startResponse.AttemptId);
        Assert.Equal(1, answersCount);
        var answerInDb = await db.UserAnswers.FirstAsync(a => a.AttemptId == startResponse.AttemptId && a.QuestionId == mcqQuestion.Id);
        Assert.Equal(1, answerInDb.SelectedOptionIndex);

        // Second save (update)
        var saveResult2 = await sut.SaveAnswerAsync(
            startResponse.AttemptId,
            mcqQuestion.Id,
            user.Id,
            new SaveAnswerRequest(SelectedOptionIndex: 3));

        answersCount = await db.UserAnswers.CountAsync(a => a.AttemptId == startResponse.AttemptId);
        Assert.Equal(1, answersCount);
        answerInDb = await db.UserAnswers.FirstAsync(a => a.AttemptId == startResponse.AttemptId && a.QuestionId == mcqQuestion.Id);
        Assert.Equal(3, answerInDb.SelectedOptionIndex);
    }

    [Fact]
    public async Task SaveAnswer_WhenAttemptExpired_ThrowsTestExpiredConflict()
    {
        using var db = CreateDbContext();
        var fakePiston = new FakePistonService();
        var scoringService = new ScoringService(fakePiston, NullLogger<ScoringService>.Instance);
        var sut = new TestAttemptService(db, fakePiston, scoringService, NullLogger<TestAttemptService>.Instance);

        var user = await SeedUserAsync(db);
        var test = await SeedTestWithQuestionsAsync(db, user);

        var startResponse = await sut.StartAttemptAsync(test.Id, user.Id);
        var mcqQuestion = startResponse.Questions.First(q => q.Type == QuestionType.Mcq);

        // Manually expire the attempt
        var attempt = await db.TestAttempts.FindAsync(startResponse.AttemptId);
        attempt!.ExpiresAt = DateTime.UtcNow.AddMinutes(-5);
        await db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<ApiException>(() => sut.SaveAnswerAsync(
            startResponse.AttemptId,
            mcqQuestion.Id,
            user.Id,
            new SaveAnswerRequest(SelectedOptionIndex: 2)));

        Assert.Equal(409, ex.StatusCode);
        Assert.Equal("TEST_EXPIRED", ex.Code);
    }

    [Fact]
    public async Task SubmitAttempt_EvaluatesScoresAndSetsSubmittedStatus()
    {
        using var db = CreateDbContext();
        var fakePiston = new FakePistonService();
        var scoringService = new ScoringService(fakePiston, NullLogger<ScoringService>.Instance);
        var sut = new TestAttemptService(db, fakePiston, scoringService, NullLogger<TestAttemptService>.Instance);

        var user = await SeedUserAsync(db);
        var test = await SeedTestWithQuestionsAsync(db, user);
        var startResponse = await sut.StartAttemptAsync(test.Id, user.Id);
        var mcqQuestion = startResponse.Questions.First(q => q.Type == QuestionType.Mcq);

        // Answer MCQ correctly (index 3)
        await sut.SaveAnswerAsync(
            startResponse.AttemptId,
            mcqQuestion.Id,
            user.Id,
            new SaveAnswerRequest(SelectedOptionIndex: 3));

        var response = await sut.SubmitAttemptAsync(
            startResponse.AttemptId,
            user.Id,
            new SubmitAttemptRequest(AutoSubmitted: false));

        Assert.Equal(startResponse.AttemptId, response.AttemptId);
        Assert.Equal(50, response.MaxScore);
        Assert.Equal(10.0m, response.Score); // MCQ correct (10.0), Coding unanswered (0.0)
        Assert.False(response.IsAutoSubmitted);
        Assert.False(response.IsFlagged);

        var attemptInDb = await db.TestAttempts.FindAsync(startResponse.AttemptId);
        Assert.Equal(AttemptStatus.Submitted, attemptInDb!.Status);
        Assert.Equal(10.0m, attemptInDb.Score);
        Assert.NotNull(attemptInDb.SubmittedAt);
    }

    [Fact]
    public async Task SubmitAttempt_IsIdempotent_SecondCallReturnsExistingScoreWithoutRegrading()
    {
        using var db = CreateDbContext();
        var fakePiston = new FakePistonService();
        var realScoring = new ScoringService(fakePiston, NullLogger<ScoringService>.Instance);
        var spyScoring = new SpyScoringService(realScoring);
        var sut = new TestAttemptService(db, fakePiston, spyScoring, NullLogger<TestAttemptService>.Instance);

        var user = await SeedUserAsync(db);
        var test = await SeedTestWithQuestionsAsync(db, user);
        var startResponse = await sut.StartAttemptAsync(test.Id, user.Id);
        var mcqQuestion = startResponse.Questions.First(q => q.Type == QuestionType.Mcq);

        await sut.SaveAnswerAsync(
            startResponse.AttemptId,
            mcqQuestion.Id,
            user.Id,
            new SaveAnswerRequest(SelectedOptionIndex: 3));

        // First submit
        var submit1 = await sut.SubmitAttemptAsync(
            startResponse.AttemptId,
            user.Id,
            new SubmitAttemptRequest(AutoSubmitted: false));

        Assert.Equal(1, spyScoring.CallCount);

        // Second submit
        var submit2 = await sut.SubmitAttemptAsync(
            startResponse.AttemptId,
            user.Id,
            new SubmitAttemptRequest(AutoSubmitted: false));

        // Scoring should NOT be called again
        Assert.Equal(1, spyScoring.CallCount);
        Assert.Equal(submit1.Score, submit2.Score);
        Assert.Equal(submit1.SubmittedAt, submit2.SubmittedAt);
    }

    [Fact]
    public async Task SubmitAttempt_PastExpiration_SetsIsAutoSubmittedTrue()
    {
        using var db = CreateDbContext();
        var fakePiston = new FakePistonService();
        var scoringService = new ScoringService(fakePiston, NullLogger<ScoringService>.Instance);
        var sut = new TestAttemptService(db, fakePiston, scoringService, NullLogger<TestAttemptService>.Instance);

        var user = await SeedUserAsync(db);
        var test = await SeedTestWithQuestionsAsync(db, user);
        var startResponse = await sut.StartAttemptAsync(test.Id, user.Id);

        // Expire attempt
        var attempt = await db.TestAttempts.FindAsync(startResponse.AttemptId);
        attempt!.ExpiresAt = DateTime.UtcNow.AddMinutes(-10);
        await db.SaveChangesAsync();

        var submitResult = await sut.SubmitAttemptAsync(
            startResponse.AttemptId,
            user.Id,
            new SubmitAttemptRequest());

        Assert.True(submitResult.IsAutoSubmitted);
        var savedAttempt = await db.TestAttempts.FindAsync(startResponse.AttemptId);
        Assert.True(savedAttempt!.IsAutoSubmitted);
    }

    [Fact]
    public async Task RunSampleCases_ExecutesOnlySampleTestCases()
    {
        using var db = CreateDbContext();
        var fakePiston = new FakePistonService();
        var scoringService = new ScoringService(fakePiston, NullLogger<ScoringService>.Instance);
        var sut = new TestAttemptService(db, fakePiston, scoringService, NullLogger<TestAttemptService>.Instance);

        var user = await SeedUserAsync(db);
        var test = await SeedTestWithQuestionsAsync(db, user);
        var startResponse = await sut.StartAttemptAsync(test.Id, user.Id);
        var codingQuestion = startResponse.Questions.First(q => q.Type == QuestionType.Coding);

        var sampleResults = await sut.RunSampleCasesAsync(
            startResponse.AttemptId,
            user.Id,
            new RunSampleRequest(
                QuestionId: codingQuestion.Id,
                Code: "Console.WriteLine(\"output\");",
                Language: "csharp"));

        Assert.Equal(2, sampleResults.Count); // 2 sample cases on q2, hidden case omitted
        Assert.All(sampleResults, r => Assert.True(r.IsSample));
        Assert.Equal(2, fakePiston.CallCount);
    }

    [Fact]
    public async Task GetAttemptResults_ReturnsFullDetailsWithExplanationsAndCorrectOptions()
    {
        using var db = CreateDbContext();
        var fakePiston = new FakePistonService();
        var scoringService = new ScoringService(fakePiston, NullLogger<ScoringService>.Instance);
        var sut = new TestAttemptService(db, fakePiston, scoringService, NullLogger<TestAttemptService>.Instance);

        var user = await SeedUserAsync(db);
        var test = await SeedTestWithQuestionsAsync(db, user);
        var startResponse = await sut.StartAttemptAsync(test.Id, user.Id);
        var mcqQuestion = startResponse.Questions.First(q => q.Type == QuestionType.Mcq);

        await sut.SaveAnswerAsync(
            startResponse.AttemptId,
            mcqQuestion.Id,
            user.Id,
            new SaveAnswerRequest(SelectedOptionIndex: 3));

        await sut.SubmitAttemptAsync(startResponse.AttemptId, user.Id, new SubmitAttemptRequest());

        var result = await sut.GetAttemptResultsAsync(startResponse.AttemptId, user.Id);

        Assert.Equal(startResponse.AttemptId, result.AttemptId);
        Assert.Equal(AttemptStatus.Submitted, result.Status);
        Assert.Equal(10.0m, result.Score);
        Assert.Equal(2, result.Answers.Count);

        var mcqAnswer = result.Answers.First(a => a.QuestionId == mcqQuestion.Id);
        Assert.Equal(3, mcqAnswer.SelectedOptionIndex);
        Assert.Equal(3, mcqAnswer.CorrectOptionIndex);
        Assert.Equal("2 + 2 = 4", mcqAnswer.Explanation);
        Assert.True(mcqAnswer.IsCorrect);
        Assert.Equal(10.0m, mcqAnswer.ScoreAwarded);
    }

    [Fact]
    public async Task UserAuthorization_OtherUserCannotAccessAttempt()
    {
        using var db = CreateDbContext();
        var fakePiston = new FakePistonService();
        var scoringService = new ScoringService(fakePiston, NullLogger<ScoringService>.Instance);
        var sut = new TestAttemptService(db, fakePiston, scoringService, NullLogger<TestAttemptService>.Instance);

        var user1 = await SeedUserAsync(db, "user1");
        var user2 = await SeedUserAsync(db, "user2");
        var test = await SeedTestWithQuestionsAsync(db, user1);
        var startResponse = await sut.StartAttemptAsync(test.Id, user1.Id);

        var ex1 = await Assert.ThrowsAsync<ApiException>(() =>
            sut.GetAttemptProgressAsync(startResponse.AttemptId, user2.Id));
        Assert.Equal(403, ex1.StatusCode);
        Assert.Equal("FORBIDDEN", ex1.Code);

        var ex2 = await Assert.ThrowsAsync<ApiException>(() =>
            sut.SaveAnswerAsync(startResponse.AttemptId, 1, user2.Id, new SaveAnswerRequest()));
        Assert.Equal(403, ex2.StatusCode);
        Assert.Equal("FORBIDDEN", ex2.Code);

        var ex3 = await Assert.ThrowsAsync<ApiException>(() =>
            sut.SubmitAttemptAsync(startResponse.AttemptId, user2.Id, new SubmitAttemptRequest()));
        Assert.Equal(403, ex3.StatusCode);
        Assert.Equal("FORBIDDEN", ex3.Code);

        var ex4 = await Assert.ThrowsAsync<ApiException>(() =>
            sut.GetAttemptResultsAsync(startResponse.AttemptId, user2.Id));
        Assert.Equal(403, ex4.StatusCode);
        Assert.Equal("FORBIDDEN", ex4.Code);
    }

    [Fact]
    public async Task GetAttemptResults_WhileAttemptInProgress_Returns409AndDoesNotLeakAnswers()
    {
        using var db = CreateDbContext();
        var fakePiston = new FakePistonService();
        var scoringService = new ScoringService(fakePiston, NullLogger<ScoringService>.Instance);
        var sut = new TestAttemptService(db, fakePiston, scoringService, NullLogger<TestAttemptService>.Instance);

        var user = await SeedUserAsync(db);
        var test = await SeedTestWithQuestionsAsync(db, user);
        var startResponse = await sut.StartAttemptAsync(test.Id, user.Id);

        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            sut.GetAttemptResultsAsync(startResponse.AttemptId, user.Id));

        Assert.Equal(409, ex.StatusCode);
        Assert.Equal(ErrorCodes.AttemptNotActive, ex.Code);
    }


    [Fact]
    public async Task SubmitAttempt_WhenExecutionServiceUnavailable_LeavesAttemptInProgress()
    {
        using var db = CreateDbContext();
        var fakePiston = new FakePistonService();
        var scoringService = new ScoringService(fakePiston, NullLogger<ScoringService>.Instance);
        var sut = new TestAttemptService(db, fakePiston, scoringService, NullLogger<TestAttemptService>.Instance);

        var user = await SeedUserAsync(db);
        var test = await SeedTestWithQuestionsAsync(db, user);
        var startResponse = await sut.StartAttemptAsync(test.Id, user.Id);
        var codingQuestion = startResponse.Questions.First(q => q.Type == QuestionType.Coding);
        await sut.SaveAnswerAsync(
            startResponse.AttemptId,
            codingQuestion.Id,
            user.Id,
            new SaveAnswerRequest(Code: "print('hello')", Language: "python"));

        fakePiston.OnExecute = (_, _, _) => new PistonExecutionResult(
            Success: false,
            ExitCode: null,
            Stdout: string.Empty,
            Stderr: "Failed to communicate with execution sandbox",
            CompileError: null,
            TimedOut: false,
            Failure: ExecutionFailureKind.Infrastructure);

        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            sut.SubmitAttemptAsync(startResponse.AttemptId, user.Id, new SubmitAttemptRequest()));

        Assert.Equal(503, ex.StatusCode);
        Assert.Equal("CODE_EXECUTION_UNAVAILABLE", ex.Code);

        var attempt = await db.TestAttempts.FindAsync(startResponse.AttemptId);
        Assert.Equal(AttemptStatus.InProgress, attempt!.Status);
        Assert.Null(attempt.Score);
    }

}
