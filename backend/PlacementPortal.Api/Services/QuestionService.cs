using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Dtos;

namespace PlacementPortal.Api.Services;

public class QuestionService(PlacementPortalDbContext db)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<(IReadOnlyList<PublicQuestionDto> Items, int Total)> GetPublicQuestionsAsync(
        QuestionQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize switch
        {
            < 1 => 20,
            > 100 => 100,
            _ => query.PageSize
        };

        var dbQuery = db.Questions
            .AsNoTracking()
            .Where(q => q.Status == QuestionStatus.Approved);

        if (!string.IsNullOrWhiteSpace(query.Topic))
        {
            var topicLower = query.Topic.Trim().ToLower();
            dbQuery = dbQuery.Where(q => q.Topic.ToLower() == topicLower);
        }

        if (!string.IsNullOrWhiteSpace(query.Difficulty))
        {
            var difficultyLower = query.Difficulty.Trim().ToLower();
            dbQuery = dbQuery.Where(q => q.Difficulty.ToLower() == difficultyLower);
        }

        if (!string.IsNullOrWhiteSpace(query.Type))
        {
            var typeLower = query.Type.Trim().ToLower();
            dbQuery = dbQuery.Where(q => q.Type.ToLower() == typeLower);
        }

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var searchLower = query.Q.Trim().ToLower();
            dbQuery = dbQuery.Where(q =>
                q.Title.ToLower().Contains(searchLower) ||
                q.Statement.ToLower().Contains(searchLower));
        }

        var total = await dbQuery.CountAsync(cancellationToken);

        var entities = await dbQuery
            .OrderBy(q => q.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = entities.Select(MapToPublicDto).ToList();

        return (items, total);
    }

    public async Task<(IReadOnlyList<AdminQuestionDto> Items, int Total)> GetAdminQuestionsAsync(
        AdminQuestionQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize switch
        {
            < 1 => 20,
            > 100 => 100,
            _ => query.PageSize
        };

        var dbQuery = db.Questions.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var statusLower = query.Status.Trim().ToLower();
            dbQuery = dbQuery.Where(q => q.Status.ToLower() == statusLower);
        }

        if (!string.IsNullOrWhiteSpace(query.Source))
        {
            var sourceLower = query.Source.Trim().ToLower();
            dbQuery = dbQuery.Where(q => q.Source.ToLower() == sourceLower);
        }

        if (!string.IsNullOrWhiteSpace(query.Topic))
        {
            var topicLower = query.Topic.Trim().ToLower();
            dbQuery = dbQuery.Where(q => q.Topic.ToLower() == topicLower);
        }

        if (!string.IsNullOrWhiteSpace(query.Difficulty))
        {
            var difficultyLower = query.Difficulty.Trim().ToLower();
            dbQuery = dbQuery.Where(q => q.Difficulty.ToLower() == difficultyLower);
        }

        if (!string.IsNullOrWhiteSpace(query.Type))
        {
            var typeLower = query.Type.Trim().ToLower();
            dbQuery = dbQuery.Where(q => q.Type.ToLower() == typeLower);
        }

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var searchLower = query.Q.Trim().ToLower();
            dbQuery = dbQuery.Where(q =>
                q.Title.ToLower().Contains(searchLower) ||
                q.Statement.ToLower().Contains(searchLower));
        }

        var total = await dbQuery.CountAsync(cancellationToken);

        var entities = await dbQuery
            .OrderBy(q => q.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = entities.Select(MapToAdminDto).ToList();

        return (items, total);
    }

    public async Task<AdminQuestionDto?> GetAdminQuestionByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var question = await db.Questions
            .AsNoTracking()
            .FirstOrDefaultAsync(q => q.Id == id, cancellationToken);

        return question is null ? null : MapToAdminDto(question);
    }

    public async Task<AdminQuestionDto> CreateQuestionAsync(CreateQuestionRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = ValidateCreateQuestion(request);
        if (validationError != null)
        {
            throw new ApiException(ErrorCodes.ValidationError, validationError, StatusCodes.Status400BadRequest);
        }

        var question = MapCreateRequestToEntity(request);
        var now = DateTime.UtcNow;
        question.CreatedAt = now;
        question.UpdatedAt = now;

        db.Questions.Add(question);
        await db.SaveChangesAsync(cancellationToken);

        return MapToAdminDto(question);
    }

    public async Task<AdminQuestionDto> UpdateQuestionAsync(int id, UpdateQuestionRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = ValidateUpdateQuestion(request);
        if (validationError != null)
        {
            throw new ApiException(ErrorCodes.ValidationError, validationError, StatusCodes.Status400BadRequest);
        }

        var question = await db.Questions.FirstOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (question is null)
        {
            throw new ApiException(ErrorCodes.NotFound, "Question not found.", StatusCodes.Status404NotFound);
        }

        ApplyUpdateRequestToEntity(request, question);
        question.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        return MapToAdminDto(question);
    }

    public async Task DeleteQuestionAsync(int id, CancellationToken cancellationToken = default)
    {
        var question = await db.Questions.FirstOrDefaultAsync(q => q.Id == id, cancellationToken);
        if (question is null)
        {
            throw new ApiException(ErrorCodes.NotFound, "Question not found.", StatusCodes.Status404NotFound);
        }

        try
        {
            db.Questions.Remove(question);
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw new ApiException(ErrorCodes.Conflict, "Question cannot be deleted because it is referenced by existing tests or answers.", StatusCodes.Status409Conflict);
        }
    }

    public async Task<BulkImportResultDto> BulkImportQuestionsAsync(
        BulkImportQuestionsRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request?.Questions == null || request.Questions.Count == 0)
        {
            return new BulkImportResultDto(0, []);
        }

        var failed = new List<BulkImportFailedItem>();
        var validEntities = new List<Question>();
        var now = DateTime.UtcNow;

        for (var i = 0; i < request.Questions.Count; i++)
        {
            var item = request.Questions[i];
            var error = ValidateCreateQuestion(item);
            if (error != null)
            {
                failed.Add(new BulkImportFailedItem(i, error));
                continue;
            }

            var question = MapCreateRequestToEntity(item);
            question.CreatedAt = now;
            question.UpdatedAt = now;
            validEntities.Add(question);
        }

        if (!request.DryRun && validEntities.Count > 0)
        {
            db.Questions.AddRange(validEntities);
            await db.SaveChangesAsync(cancellationToken);
        }

        return new BulkImportResultDto(validEntities.Count, failed);
    }

    public static string? ValidateCreateQuestion(CreateQuestionRequest? request)
    {
        if (request is null)
        {
            return "Request body cannot be null.";
        }

        return ValidateQuestionCore(
            request.Title,
            request.Type,
            request.Topic,
            request.Difficulty,
            request.Statement,
            request.Options,
            request.CorrectOptionIndex,
            request.Language,
            request.StarterCode,
            request.TestCases,
            request.ExpectedPoints,
            request.Status,
            request.Source
        );
    }

    public static string? ValidateUpdateQuestion(UpdateQuestionRequest? request)
    {
        if (request is null)
        {
            return "Request body cannot be null.";
        }

        return ValidateQuestionCore(
            request.Title,
            request.Type,
            request.Topic,
            request.Difficulty,
            request.Statement,
            request.Options,
            request.CorrectOptionIndex,
            request.Language,
            request.StarterCode,
            request.TestCases,
            request.ExpectedPoints,
            request.Status,
            request.Source
        );
    }

    private static string? ValidateQuestionCore(
        string? title,
        string? type,
        string? topic,
        string? difficulty,
        string? statement,
        IReadOnlyList<string>? options,
        int? correctOptionIndex,
        string? language,
        string? starterCode,
        IReadOnlyList<CodingTestCaseDto>? testCases,
        IReadOnlyList<string>? expectedPoints,
        string? status,
        string? source)
    {
        // 1. Common required fields
        if (string.IsNullOrWhiteSpace(title))
        {
            return "Title is required.";
        }
        if (title.Length > 200)
        {
            return "Title must not exceed 200 characters.";
        }

        if (string.IsNullOrWhiteSpace(statement))
        {
            return "Statement is required.";
        }

        if (string.IsNullOrWhiteSpace(topic) || !TopicConstants.All.Contains(topic.Trim().ToLower()))
        {
            return $"Topic '{topic}' is invalid. Valid topics: {string.Join(", ", TopicConstants.All)}.";
        }

        if (string.IsNullOrWhiteSpace(difficulty) || !Difficulty.All.Contains(difficulty.Trim().ToLower()))
        {
            return $"Difficulty '{difficulty}' is invalid. Valid difficulties: {string.Join(", ", Difficulty.All)}.";
        }

        if (string.IsNullOrWhiteSpace(type) || !QuestionType.All.Contains(type.Trim().ToLower()))
        {
            return $"Type '{type}' is invalid. Valid types: {string.Join(", ", QuestionType.All)}.";
        }

        if (!string.IsNullOrWhiteSpace(status) && !QuestionStatus.All.Contains(status.Trim().ToLower()))
        {
            return $"Status '{status}' is invalid. Valid statuses: {string.Join(", ", QuestionStatus.All)}.";
        }

        if (!string.IsNullOrWhiteSpace(source) && !QuestionSource.All.Contains(source.Trim().ToLower()))
        {
            return $"Source '{source}' is invalid. Valid sources: {string.Join(", ", QuestionSource.All)}.";
        }

        var normalizedType = type.Trim().ToLower();

        // 2. Type-specific validation
        if (normalizedType == QuestionType.Mcq)
        {
            if (options is null || options.Count < 2 || options.Count > 5)
            {
                return "MCQ question must provide between 2 and 5 options.";
            }

            if (options.Any(string.IsNullOrWhiteSpace))
            {
                return "MCQ options must not be empty.";
            }

            if (!correctOptionIndex.HasValue || correctOptionIndex.Value < 0 || correctOptionIndex.Value >= options.Count)
            {
                return $"MCQ correctOptionIndex must be between 0 and {options.Count - 1}.";
            }

            if (!string.IsNullOrEmpty(language))
            {
                return "Language must be null for MCQ questions.";
            }
            if (!string.IsNullOrEmpty(starterCode))
            {
                return "StarterCode must be null for MCQ questions.";
            }
            if (testCases != null && testCases.Count > 0)
            {
                return "TestCases must be null for MCQ questions.";
            }
            if (expectedPoints != null && expectedPoints.Count > 0)
            {
                return "ExpectedPoints must be null for MCQ questions.";
            }
        }
        else if (normalizedType == QuestionType.Coding)
        {
            if (string.IsNullOrWhiteSpace(language))
            {
                return "Language is required for coding questions.";
            }

            if (testCases is null || testCases.Count < 1 || testCases.Count > 10)
            {
                return "Coding question must provide between 1 and 10 test cases.";
            }

            if (testCases.Any(tc => tc == null || tc.Input == null || tc.ExpectedOutput == null))
            {
                return "All test cases must have non-null input and expectedOutput.";
            }

            if (!testCases.Any(tc => tc.IsSample))
            {
                return "Coding question must have at least 1 sample test case (isSample == true).";
            }

            if (options != null && options.Count > 0)
            {
                return "Options must be null for coding questions.";
            }
            if (correctOptionIndex.HasValue)
            {
                return "CorrectOptionIndex must be null for coding questions.";
            }
            if (expectedPoints != null && expectedPoints.Count > 0)
            {
                return "ExpectedPoints must be null for coding questions.";
            }
        }
        else if (normalizedType == QuestionType.InterviewPrompt)
        {
            if (expectedPoints is null || expectedPoints.Count < 1 || expectedPoints.Count > 8)
            {
                return "Interview prompt question must provide between 1 and 8 expected points.";
            }

            if (expectedPoints.Any(string.IsNullOrWhiteSpace))
            {
                return "Expected points must not be empty.";
            }

            if (options != null && options.Count > 0)
            {
                return "Options must be null for interview-prompt questions.";
            }
            if (correctOptionIndex.HasValue)
            {
                return "CorrectOptionIndex must be null for interview-prompt questions.";
            }
            if (!string.IsNullOrEmpty(language))
            {
                return "Language must be null for interview-prompt questions.";
            }
            if (!string.IsNullOrEmpty(starterCode))
            {
                return "StarterCode must be null for interview-prompt questions.";
            }
            if (testCases != null && testCases.Count > 0)
            {
                return "TestCases must be null for interview-prompt questions.";
            }
        }

        return null;
    }

    private static Question MapCreateRequestToEntity(CreateQuestionRequest request)
    {
        return new Question
        {
            Title = request.Title.Trim(),
            Type = request.Type.Trim().ToLower(),
            Topic = request.Topic.Trim().ToLower(),
            Difficulty = request.Difficulty.Trim().ToLower(),
            Statement = request.Statement,
            Options = request.Options != null ? JsonSerializer.Serialize(request.Options, JsonOptions) : null,
            CorrectOptionIndex = request.CorrectOptionIndex,
            Language = request.Language?.Trim(),
            StarterCode = request.StarterCode,
            TestCases = request.TestCases != null ? JsonSerializer.Serialize(request.TestCases, JsonOptions) : null,
            ExpectedPoints = request.ExpectedPoints != null ? JsonSerializer.Serialize(request.ExpectedPoints, JsonOptions) : null,
            Explanation = request.Explanation,
            Status = !string.IsNullOrWhiteSpace(request.Status) ? request.Status.Trim().ToLower() : QuestionStatus.Approved,
            Source = !string.IsNullOrWhiteSpace(request.Source) ? request.Source.Trim().ToLower() : QuestionSource.Admin
        };
    }

    private static void ApplyUpdateRequestToEntity(UpdateQuestionRequest request, Question entity)
    {
        entity.Title = request.Title.Trim();
        entity.Type = request.Type.Trim().ToLower();
        entity.Topic = request.Topic.Trim().ToLower();
        entity.Difficulty = request.Difficulty.Trim().ToLower();
        entity.Statement = request.Statement;
        entity.Options = request.Options != null ? JsonSerializer.Serialize(request.Options, JsonOptions) : null;
        entity.CorrectOptionIndex = request.CorrectOptionIndex;
        entity.Language = request.Language?.Trim();
        entity.StarterCode = request.StarterCode;
        entity.TestCases = request.TestCases != null ? JsonSerializer.Serialize(request.TestCases, JsonOptions) : null;
        entity.ExpectedPoints = request.ExpectedPoints != null ? JsonSerializer.Serialize(request.ExpectedPoints, JsonOptions) : null;
        entity.Explanation = request.Explanation;
        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            entity.Status = request.Status.Trim().ToLower();
        }
        if (!string.IsNullOrWhiteSpace(request.Source))
        {
            entity.Source = request.Source.Trim().ToLower();
        }
    }

    public static PublicQuestionDto MapToPublicDto(Question question)
    {
        IReadOnlyList<string>? options = null;
        if (!string.IsNullOrWhiteSpace(question.Options))
        {
            try
            {
                options = JsonSerializer.Deserialize<List<string>>(question.Options, JsonOptions);
            }
            catch
            {
                options = null;
            }
        }

        IReadOnlyList<CodingTestCaseDto>? sanitizedTestCases = null;
        if (!string.IsNullOrWhiteSpace(question.TestCases))
        {
            try
            {
                var allCases = JsonSerializer.Deserialize<List<CodingTestCaseDto>>(question.TestCases, JsonOptions);
                sanitizedTestCases = allCases?
                    .Where(tc => tc.IsSample)
                    .ToList();
            }
            catch
            {
                sanitizedTestCases = null;
            }
        }

        IReadOnlyList<string>? expectedPoints = null;
        if (!string.IsNullOrWhiteSpace(question.ExpectedPoints))
        {
            try
            {
                expectedPoints = JsonSerializer.Deserialize<List<string>>(question.ExpectedPoints, JsonOptions);
            }
            catch
            {
                expectedPoints = null;
            }
        }

        return new PublicQuestionDto(
            Id: question.Id,
            Title: question.Title,
            Type: question.Type,
            Topic: question.Topic,
            Difficulty: question.Difficulty,
            Statement: question.Statement,
            Options: options,
            Language: question.Language,
            StarterCode: question.StarterCode,
            TestCases: sanitizedTestCases,
            ExpectedPoints: expectedPoints,
            Status: question.Status,
            CreatedAt: question.CreatedAt
        );
    }

    public static AdminQuestionDto MapToAdminDto(Question question)
    {
        IReadOnlyList<string>? options = null;
        if (!string.IsNullOrWhiteSpace(question.Options))
        {
            try
            {
                options = JsonSerializer.Deserialize<List<string>>(question.Options, JsonOptions);
            }
            catch
            {
                options = null;
            }
        }

        IReadOnlyList<CodingTestCaseDto>? allTestCases = null;
        if (!string.IsNullOrWhiteSpace(question.TestCases))
        {
            try
            {
                allTestCases = JsonSerializer.Deserialize<List<CodingTestCaseDto>>(question.TestCases, JsonOptions);
            }
            catch
            {
                allTestCases = null;
            }
        }

        IReadOnlyList<string>? expectedPoints = null;
        if (!string.IsNullOrWhiteSpace(question.ExpectedPoints))
        {
            try
            {
                expectedPoints = JsonSerializer.Deserialize<List<string>>(question.ExpectedPoints, JsonOptions);
            }
            catch
            {
                expectedPoints = null;
            }
        }

        return new AdminQuestionDto(
            Id: question.Id,
            Title: question.Title,
            Type: question.Type,
            Topic: question.Topic,
            Difficulty: question.Difficulty,
            Statement: question.Statement,
            Options: options,
            CorrectOptionIndex: question.CorrectOptionIndex,
            Language: question.Language,
            StarterCode: question.StarterCode,
            TestCases: allTestCases,
            ExpectedPoints: expectedPoints,
            Explanation: question.Explanation,
            Status: question.Status,
            Source: question.Source,
            CreatedAt: question.CreatedAt,
            UpdatedAt: question.UpdatedAt
        );
    }
}
