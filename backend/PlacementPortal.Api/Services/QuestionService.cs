using System.Text.Json;
using Microsoft.EntityFrameworkCore;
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
}
