using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Dtos;

namespace PlacementPortal.Api.Services;

public class ContributionService(PlacementPortalDbContext db)
{
    public const int MaxPendingContributions = 10;

    public async Task<ContributionCreatedDto> SubmitAsync(
        int userId,
        CreateQuestionRequest request,
        CancellationToken ct = default)
    {
        var validationError = QuestionService.ValidateCreateQuestion(request);
        if (validationError is not null)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, ErrorCodes.ValidationError, validationError);
        }

        var pendingCount = await db.Contributions
            .CountAsync(
                contribution => contribution.SubmittedById == userId &&
                                contribution.Status == ContributionStatus.Pending,
                ct);

        if (pendingCount >= MaxPendingContributions)
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                ErrorCodes.ValidationError,
                $"You can have at most {MaxPendingContributions} pending contributions. Wait for a review before submitting more.");
        }

        var now = DateTime.UtcNow;
        var question = QuestionService.MapCreateRequestToEntity(request);
        question.Status = QuestionStatus.Pending;
        question.Source = QuestionSource.Community;
        question.CreatedAt = now;
        question.UpdatedAt = now;

        var contribution = new Contribution
        {
            Question = question,
            SubmittedById = userId,
            Status = ContributionStatus.Pending,
            CreatedAt = now
        };

        db.Contributions.Add(contribution);
        await db.SaveChangesAsync(ct);

        return new ContributionCreatedDto(contribution.Id, question.Id, contribution.Status);
    }

    public async Task<(IReadOnlyList<MyContributionDto> Items, int Total)> GetMineAsync(
        int userId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = db.Contributions
            .AsNoTracking()
            .Include(contribution => contribution.Question)
            .Where(contribution => contribution.SubmittedById == userId);

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(contribution => contribution.CreatedAt)
            .ThenByDescending(contribution => contribution.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(contribution => new MyContributionDto(
                contribution.Id,
                contribution.QuestionId,
                contribution.Question != null ? contribution.Question.Title : "Deleted question",
                contribution.Question != null ? contribution.Question.Topic : string.Empty,
                contribution.Question != null ? contribution.Question.Type : string.Empty,
                contribution.Status,
                contribution.ReviewerNote,
                contribution.CreatedAt,
                contribution.ReviewedAt))
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<(IReadOnlyList<AdminContributionDto> Items, int Total)> GetAdminQueueAsync(
        string? status,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var normalizedStatus = string.IsNullOrWhiteSpace(status)
            ? ContributionStatus.Pending
            : status.Trim().ToLowerInvariant();

        if (normalizedStatus != "all" && !ContributionStatus.All.Contains(normalizedStatus))
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                ErrorCodes.ValidationError,
                "Status must be one of: pending, approved, rejected, all.");
        }

        var query = db.Contributions
            .AsNoTracking()
            .Include(contribution => contribution.Question)
            .Include(contribution => contribution.SubmittedBy)
            .AsQueryable();

        if (normalizedStatus != "all")
        {
            query = query.Where(contribution => contribution.Status == normalizedStatus);
        }

        var total = await query.CountAsync(ct);

        var entities = await query
            .OrderBy(contribution => contribution.CreatedAt)
            .ThenBy(contribution => contribution.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var items = entities.Select(contribution => new AdminContributionDto(
                contribution.Id,
                contribution.QuestionId,
                contribution.SubmittedBy != null ? contribution.SubmittedBy.Nickname : "unknown",
                contribution.Status,
                contribution.ReviewerNote,
                contribution.CreatedAt,
                contribution.ReviewedAt,
                contribution.Question is not null
                    ? QuestionService.MapToAdminDto(contribution.Question)
                    : new AdminQuestionDto(
                        0, "Deleted question", string.Empty, string.Empty, string.Empty, string.Empty,
                        null, null, null, null, null, null, null, "deleted", "community",
                        contribution.CreatedAt, contribution.CreatedAt)))
            .ToList();

        return (items, total);
    }

    public async Task ReviewAsync(
        int contributionId,
        ReviewContributionRequest request,
        CancellationToken ct = default)
    {
        var action = (request.Action ?? string.Empty).Trim().ToLowerInvariant();
        if (action is not ("approve" or "reject"))
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                ErrorCodes.ValidationError,
                "Action must be 'approve' or 'reject'.");
        }

        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (note is { Length: > 500 })
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                ErrorCodes.ValidationError,
                "Reviewer note must be 500 characters or fewer.");
        }

        if (action == "reject" && note is null)
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                ErrorCodes.ValidationError,
                "A reviewer note is required when rejecting a contribution.");
        }

        var contribution = await db.Contributions
            .Include(item => item.Question)
            .FirstOrDefaultAsync(item => item.Id == contributionId, ct);

        if (contribution is null)
        {
            throw new ApiException(
                StatusCodes.Status404NotFound,
                ErrorCodes.NotFound,
                "Contribution not found.");
        }

        if (contribution.Status != ContributionStatus.Pending)
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                ErrorCodes.Conflict,
                "This contribution has already been reviewed.");
        }

        var now = DateTime.UtcNow;
        var newStatus = action == "approve" ? ContributionStatus.Approved : ContributionStatus.Rejected;

        contribution.Status = newStatus;
        contribution.ReviewerNote = note;
        contribution.ReviewedAt = now;

        if (contribution.Question is not null)
        {
            contribution.Question.Status = newStatus;
            contribution.Question.UpdatedAt = now;
        }

        await db.SaveChangesAsync(ct);
    }
}
