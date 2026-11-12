using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Dtos;
using PlacementPortal.Api.Services;
using Xunit;

namespace PlacementPortal.Api.Tests;

public class ScoringServiceTests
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
                Stdout: string.Empty,
                Stderr: string.Empty,
                CompileError: null,
                TimedOut: false
            ));
        }
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly FakePistonService _fakePiston = new();
    private readonly ScoringService _sut;

    public ScoringServiceTests()
    {
        _sut = new ScoringService(_fakePiston, NullLogger<ScoringService>.Instance);
    }

    [Fact]
    public async Task Mcq_CorrectOption_YieldsFullScore()
    {
        // Arrange
        var test = new Test { Id = 1 };
        var question = new Question
        {
            Id = 10,
            Type = QuestionType.Mcq,
            CorrectOptionIndex = 2
        };
        var answer = new UserAnswer
        {
            QuestionId = 10,
            SelectedOptionIndex = 2
        };

        // Act
        var result = await _sut.ScoreAttemptAsync(test, new[] { question }, new[] { answer });

        // Assert
        Assert.Equal(10.0m, result.TotalScore);
        Assert.Equal(10, result.MaxScore);
        var qResult = Assert.Single(result.QuestionScores);
        Assert.Equal(10, qResult.QuestionId);
        Assert.True(qResult.IsCorrect);
        Assert.Equal(10.0m, qResult.ScoreAwarded);
        Assert.Null(qResult.ExecutionDetails);
    }

    [Fact]
    public async Task Mcq_IncorrectOption_YieldsZeroScore()
    {
        // Arrange
        var test = new Test { Id = 1 };
        var question = new Question
        {
            Id = 10,
            Type = QuestionType.Mcq,
            CorrectOptionIndex = 2
        };
        var answer = new UserAnswer
        {
            QuestionId = 10,
            SelectedOptionIndex = 0
        };

        // Act
        var result = await _sut.ScoreAttemptAsync(test, new[] { question }, new[] { answer });

        // Assert
        Assert.Equal(0.0m, result.TotalScore);
        Assert.Equal(10, result.MaxScore);
        var qResult = Assert.Single(result.QuestionScores);
        Assert.False(qResult.IsCorrect);
        Assert.Equal(0.0m, qResult.ScoreAwarded);
        Assert.Null(qResult.ExecutionDetails);
    }

    [Fact]
    public async Task Mcq_Unanswered_YieldsZeroScore()
    {
        // Arrange
        var test = new Test { Id = 1 };
        var question = new Question
        {
            Id = 10,
            Type = QuestionType.Mcq,
            CorrectOptionIndex = 2
        };

        // Act - No answer provided
        var result = await _sut.ScoreAttemptAsync(test, new[] { question }, Array.Empty<UserAnswer>());

        // Assert
        Assert.Equal(0.0m, result.TotalScore);
        Assert.Equal(10, result.MaxScore);
        var qResult = Assert.Single(result.QuestionScores);
        Assert.False(qResult.IsCorrect);
        Assert.Equal(0.0m, qResult.ScoreAwarded);
        Assert.Null(qResult.ExecutionDetails);
    }

    [Fact]
    public async Task Coding_ThreeOfFivePass_YieldsPartialScore()
    {
        // Arrange
        var test = new Test { Id = 1 };
        var testCases = new List<CodingTestCaseDto>
        {
            new("1", "10", true),
            new("2", "20", false),
            new("3", "30", false),
            new("4", "40", false),
            new("5", "50", false)
        };

        var question = new Question
        {
            Id = 20,
            Type = QuestionType.Coding,
            Language = "python",
            TestCases = JsonSerializer.Serialize(testCases, JsonOptions)
        };

        var answer = new UserAnswer
        {
            QuestionId = 20,
            Code = "print(int(input()) * 10)",
            Language = "python"
        };

        // Cases 1, 2, 3 return matching output, cases 4, 5 return wrong output
        _fakePiston.OnExecute = (lang, code, stdin) =>
        {
            var actual = stdin switch
            {
                "1" => "10",
                "2" => "20",
                "3" => "30",
                "4" => "wrong",
                "5" => "wrong",
                _ => ""
            };

            return new PistonExecutionResult(
                Success: true,
                ExitCode: 0,
                Stdout: actual,
                Stderr: "",
                CompileError: null,
                TimedOut: false
            );
        };

        // Act
        var result = await _sut.ScoreAttemptAsync(test, new[] { question }, new[] { answer });

        // Assert
        Assert.Equal(12.00m, result.TotalScore);
        Assert.Equal(20, result.MaxScore);
        var qResult = Assert.Single(result.QuestionScores);
        Assert.False(qResult.IsCorrect);
        Assert.Equal(12.00m, qResult.ScoreAwarded);
        Assert.NotNull(qResult.ExecutionDetails);
        Assert.Equal(5, qResult.ExecutionDetails!.Count);

        Assert.Equal(3, qResult.ExecutionDetails.Count(c => c.Passed));
        Assert.Equal(2, qResult.ExecutionDetails.Count(c => !c.Passed));
        Assert.True(qResult.ExecutionDetails[0].IsSample);
        Assert.False(qResult.ExecutionDetails[1].IsSample);
    }

    [Fact]
    public async Task Coding_FiveOfFivePass_YieldsFullScore()
    {
        // Arrange
        var test = new Test { Id = 1 };
        var testCases = new List<CodingTestCaseDto>
        {
            new("1", "1", true),
            new("2", "2", false),
            new("3", "3", false),
            new("4", "4", false),
            new("5", "5", false)
        };

        var question = new Question
        {
            Id = 20,
            Type = QuestionType.Coding,
            TestCases = JsonSerializer.Serialize(testCases, JsonOptions)
        };

        var answer = new UserAnswer
        {
            QuestionId = 20,
            Code = "print(input())",
            Language = "python"
        };

        _fakePiston.OnExecute = (lang, code, stdin) => new PistonExecutionResult(
            Success: true,
            ExitCode: 0,
            Stdout: stdin,
            Stderr: "",
            CompileError: null,
            TimedOut: false
        );

        // Act
        var result = await _sut.ScoreAttemptAsync(test, new[] { question }, new[] { answer });

        // Assert
        Assert.Equal(20.00m, result.TotalScore);
        var qResult = Assert.Single(result.QuestionScores);
        Assert.True(qResult.IsCorrect);
        Assert.Equal(20.00m, qResult.ScoreAwarded);
        Assert.NotNull(qResult.ExecutionDetails);
        Assert.Equal(5, qResult.ExecutionDetails!.Count);
        Assert.All(qResult.ExecutionDetails, c => Assert.True(c.Passed));
    }

    [Fact]
    public async Task Coding_CompilationErrorOnAllCases_YieldsZeroAndCapturesError()
    {
        // Arrange
        var test = new Test { Id = 1 };
        var testCases = new List<CodingTestCaseDto>
        {
            new("1", "1", true),
            new("2", "2", false)
        };

        var question = new Question
        {
            Id = 20,
            Type = QuestionType.Coding,
            TestCases = JsonSerializer.Serialize(testCases, JsonOptions)
        };

        var answer = new UserAnswer
        {
            QuestionId = 20,
            Code = "bad python code {{",
            Language = "python"
        };

        _fakePiston.OnExecute = (lang, code, stdin) => new PistonExecutionResult(
            Success: false,
            ExitCode: 1,
            Stdout: "",
            Stderr: "",
            CompileError: "SyntaxError: invalid syntax",
            TimedOut: false
        );

        // Act
        var result = await _sut.ScoreAttemptAsync(test, new[] { question }, new[] { answer });

        // Assert
        Assert.Equal(0.00m, result.TotalScore);
        var qResult = Assert.Single(result.QuestionScores);
        Assert.False(qResult.IsCorrect);
        Assert.Equal(0.00m, qResult.ScoreAwarded);
        Assert.NotNull(qResult.ExecutionDetails);
        Assert.Equal(2, qResult.ExecutionDetails!.Count);
        Assert.All(qResult.ExecutionDetails, c =>
        {
            Assert.False(c.Passed);
            Assert.Equal("SyntaxError: invalid syntax", c.Error);
        });
    }

    [Fact]
    public async Task Coding_WhitespaceTrimming_MatchesCorrectly()
    {
        // Arrange
        var test = new Test { Id = 1 };
        var testCases = new List<CodingTestCaseDto>
        {
            new("1", "42\n", true)
        };

        var question = new Question
        {
            Id = 30,
            Type = QuestionType.Coding,
            TestCases = JsonSerializer.Serialize(testCases, JsonOptions)
        };

        var answer = new UserAnswer
        {
            QuestionId = 30,
            Code = "print(42)",
            Language = "python"
        };

        _fakePiston.OnExecute = (lang, code, stdin) => new PistonExecutionResult(
            Success: true,
            ExitCode: 0,
            Stdout: " 42 \r\n",
            Stderr: "",
            CompileError: null,
            TimedOut: false
        );

        // Act
        var result = await _sut.ScoreAttemptAsync(test, new[] { question }, new[] { answer });

        // Assert
        Assert.Equal(20.00m, result.TotalScore);
        var qResult = Assert.Single(result.QuestionScores);
        Assert.True(qResult.IsCorrect);
        Assert.Equal(20.00m, qResult.ScoreAwarded);
        var caseDetails = Assert.Single(qResult.ExecutionDetails!);
        Assert.True(caseDetails.Passed);
        Assert.Equal(" 42 \r\n", caseDetails.ActualOutput);
    }

    [Fact]
    public async Task Coding_UnansweredOrWhitespaceCode_YieldsZeroWithoutCallingPiston()
    {
        // Arrange
        var test = new Test { Id = 1 };
        var testCases = new List<CodingTestCaseDto>
        {
            new("1", "1", true)
        };

        var question = new Question
        {
            Id = 30,
            Type = QuestionType.Coding,
            TestCases = JsonSerializer.Serialize(testCases, JsonOptions)
        };

        var answer = new UserAnswer
        {
            QuestionId = 30,
            Code = "   \n\t  ",
            Language = "python"
        };

        // Act
        var result = await _sut.ScoreAttemptAsync(test, new[] { question }, new[] { answer });

        // Assert
        Assert.Equal(0.00m, result.TotalScore);
        var qResult = Assert.Single(result.QuestionScores);
        Assert.False(qResult.IsCorrect);
        Assert.Equal(0.00m, qResult.ScoreAwarded);
        Assert.NotNull(qResult.ExecutionDetails);
        Assert.Empty(qResult.ExecutionDetails!);
        Assert.Equal(0, _fakePiston.CallCount);
    }

    [Fact]
    public async Task Coding_LanguageFallback_UsesQuestionOrPython()
    {
        // Arrange
        var test = new Test { Id = 1 };
        var testCases = new List<CodingTestCaseDto> { new("1", "1", true) };

        var question1 = new Question
        {
            Id = 1,
            Type = QuestionType.Coding,
            Language = "javascript",
            TestCases = JsonSerializer.Serialize(testCases, JsonOptions)
        };
        var answer1 = new UserAnswer
        {
            QuestionId = 1,
            Code = "console.log(1)",
            Language = null // should fall back to question language "javascript"
        };

        var question2 = new Question
        {
            Id = 2,
            Type = QuestionType.Coding,
            Language = null, // should fall back to "python"
            TestCases = JsonSerializer.Serialize(testCases, JsonOptions)
        };
        var answer2 = new UserAnswer
        {
            QuestionId = 2,
            Code = "print(1)",
            Language = "" // should fall back to default "python"
        };

        // Act
        await _sut.ScoreAttemptAsync(test, new[] { question1, question2 }, new[] { answer1, answer2 });

        // Assert
        Assert.Equal(2, _fakePiston.Calls.Count);
        Assert.Equal("javascript", _fakePiston.Calls[0].Language);
        Assert.Equal("python", _fakePiston.Calls[1].Language);
    }

    [Fact]
    public async Task TotalScore_SumsCorrectlyAcrossMixedMcqAndCodingTest()
    {
        // Arrange
        var test = new Test { Id = 1 };

        var q1Mcq = new Question
        {
            Id = 1,
            Type = QuestionType.Mcq,
            CorrectOptionIndex = 2
        };
        var a1 = new UserAnswer { QuestionId = 1, SelectedOptionIndex = 2 }; // +1.00

        var q2Mcq = new Question
        {
            Id = 2,
            Type = QuestionType.Mcq,
            CorrectOptionIndex = 1
        };
        var a2 = new UserAnswer { QuestionId = 2, SelectedOptionIndex = 3 }; // +0.00

        var q3Coding = new Question
        {
            Id = 3,
            Type = QuestionType.Coding,
            TestCases = JsonSerializer.Serialize(new List<CodingTestCaseDto>
            {
                new("1", "10", true),
                new("2", "20", false),
                new("3", "30", false),
                new("4", "40", false),
                new("5", "50", false)
            }, JsonOptions)
        };
        var a3 = new UserAnswer { QuestionId = 3, Code = "some code", Language = "python" }; // 3 of 5 pass -> +0.60

        var q4Coding = new Question
        {
            Id = 4,
            Type = QuestionType.Coding,
            TestCases = JsonSerializer.Serialize(new List<CodingTestCaseDto>
            {
                new("a", "A", true),
                new("b", "B", false),
                new("c", "C", false),
                new("d", "D", false)
            }, JsonOptions)
        };
        var a4 = new UserAnswer { QuestionId = 4, Code = "uppercase code", Language = "python" }; // 4 of 4 pass -> +1.00

        var q5Mcq = new Question
        {
            Id = 5,
            Type = QuestionType.Mcq,
            CorrectOptionIndex = 0
        };
        // a5 missing -> +0.00

        _fakePiston.OnExecute = (lang, code, stdin) =>
        {
            if (code == "some code")
            {
                var stdout = stdin switch
                {
                    "1" => "10",
                    "2" => "20",
                    "3" => "30",
                    _ => "bad"
                };
                return new PistonExecutionResult(true, 0, stdout, "", null, false);
            }

            if (code == "uppercase code")
            {
                return new PistonExecutionResult(true, 0, stdin.ToUpperInvariant(), "", null, false);
            }

            return new PistonExecutionResult(false, 1, "", "unknown code", null, false);
        };

        var questions = new[] { q1Mcq, q2Mcq, q3Coding, q4Coding, q5Mcq };
        var answers = new[] { a1, a2, a3, a4 };

        // Act
        var result = await _sut.ScoreAttemptAsync(test, questions, answers);

        // Assert
        Assert.Equal(70, result.MaxScore);
        Assert.Equal(5, result.QuestionScores.Count);

        Assert.Equal(10.00m, result.QuestionScores[0].ScoreAwarded);
        Assert.True(result.QuestionScores[0].IsCorrect);

        Assert.Equal(0.00m, result.QuestionScores[1].ScoreAwarded);
        Assert.False(result.QuestionScores[1].IsCorrect);

        Assert.Equal(12.00m, result.QuestionScores[2].ScoreAwarded);
        Assert.False(result.QuestionScores[2].IsCorrect);

        Assert.Equal(20.00m, result.QuestionScores[3].ScoreAwarded);
        Assert.True(result.QuestionScores[3].IsCorrect);

        Assert.Equal(0.00m, result.QuestionScores[4].ScoreAwarded);
        Assert.False(result.QuestionScores[4].IsCorrect);

        // Total score = 10.00 + 0.00 + 12.00 + 20.00 + 0.00 = 42.00
        Assert.Equal(42.00m, result.TotalScore);
    }


    [Fact]
    public async Task Coding_InfrastructureFailure_Throws503AndDoesNotScoreZero()
    {
        var test = new Test { Id = 1 };
        var testCases = new List<CodingTestCaseDto> { new("1", "1", true) };
        var question = new Question
        {
            Id = 20,
            Type = QuestionType.Coding,
            TestCases = JsonSerializer.Serialize(testCases, JsonOptions)
        };
        var answer = new UserAnswer { QuestionId = 20, Code = "print(1)", Language = "python" };

        _fakePiston.OnExecute = (_, _, _) => new PistonExecutionResult(
            Success: false,
            ExitCode: null,
            Stdout: string.Empty,
            Stderr: "Failed to communicate with execution sandbox",
            CompileError: null,
            TimedOut: false,
            Failure: ExecutionFailureKind.Infrastructure);

        var ex = await Assert.ThrowsAsync<ApiException>(() => _sut.ScoreAttemptAsync(test, new[] { question }, new[] { answer }));

        Assert.Equal(503, ex.StatusCode);
        Assert.Equal("CODE_EXECUTION_UNAVAILABLE", ex.Code);
    }

}
