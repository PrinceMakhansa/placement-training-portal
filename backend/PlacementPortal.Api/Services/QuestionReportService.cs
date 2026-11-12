using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Dtos;

namespace PlacementPortal.Api.Services;

public class QuestionReportService(PlacementPortalDbContext db)
{
    public async Task<QuestionReportCreatedDto> CreateAsync(
        int questionId,
        int userId,
        CreateQuestionReportRequest request,
        CancellationToken ct = default)
    {
        var reason = (request.Reason ?? string.Empty).Trim().ToLowerInvariant();
        if (!ReportReason.IsValid(reason))
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                ErrorCodes.ValidationError,
                $"Reason must be one of: {string.Join(", ", ReportReason.All)}.");
        }

        var details = string.IsNullOrWhiteSpace(request.Details) ? null : request.Details.Trim();
        if (details is { Length: > 500 })
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                ErrorCodes.ValidationError,
                "Details must be 500 characters or fewer.");
        }

        var questionExists = await db.Questions.AnyAsync(q => q.Id == questionId, ct);
        if (!questionExists)
        {
            throw new ApiException(
                StatusCodes.Status404NotFound,
                ErrorCodes.QuestionNotFound,
                "Question not found.");
        }

        var duplicate = await db.QuestionReports
            .AnyAsync(r => r.QuestionId == questionId && r.ReportedById == userId, ct);

        if (duplicate)
        {
            throw DuplicateReport();
        }

        var report = new QuestionReport
        {
            QuestionId = questionId,
            ReportedById = userId,
            Reason = reason,
            Details = details,
            Status = ReportStatus.Open,
            CreatedAt = DateTime.UtcNow
        };

        db.QuestionReports.Add(report);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw DuplicateReport();
        }

        return new QuestionReportCreatedDto(report.Id, report.Status);
    }

    public async Task<(IReadOnlyList<AdminQuestionReportDto> Items, int Total)> GetAdminReportsAsync(
        string? status,
        string? reason,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var normalizedStatus = string.IsNullOrWhiteSpace(status)
            ? ReportStatus.Open
            : status.Trim().ToLowerInvariant();

        if (normalizedStatus != "all" && !ReportStatus.IsValid(normalizedStatus))
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                ErrorCodes.ValidationError,
                "Status must be one of: open, resolved, dismissed, all.");
        }

        var normalizedReason = string.IsNullOrWhiteSpace(reason)
            ? null
            : reason.Trim().ToLowerInvariant();
        if (normalizedReason is not null && (normalizedReason != "all" && !ReportReason.IsValid(normalizedReason)))
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                ErrorCodes.ValidationError,
                $"Reason must be one of: {string.Join(", ", ReportReason.All)}, all.");
        }

        var query = db.QuestionReports
            .AsNoTracking()
            .Include(report => report.Question)
            .Include(report => report.ReportedBy)
            .AsQueryable();

        if (normalizedStatus != "all")
        {
            query = query.Where(report => report.Status == normalizedStatus);
        }

        if (normalizedReason is not null && normalizedReason != "all")
        {
            query = query.Where(report => report.Reason == normalizedReason);
        }

        var total = await query.CountAsync(ct);

        var pageItems = await query
            .OrderByDescending(report => report.CreatedAt)
            .ThenByDescending(report => report.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var questionIds = pageItems.Select(report => report.QuestionId).Distinct().ToList();
        var openCounts = questionIds.Count == 0
            ? new Dictionary<int, int>()
            : await db.QuestionReports
                .AsNoTracking()
                .Where(report => questionIds.Contains(report.QuestionId) && report.Status == ReportStatus.Open)
                .GroupBy(report => report.QuestionId)
                .Select(group => new { QuestionId = group.Key, Count = group.Count() })
                .ToDictionaryAsync(group => group.QuestionId, group => group.Count, ct);

        var items = pageItems.Select(report => new AdminQuestionReportDto(
                report.Id,
                report.QuestionId,
                report.Question != null ? report.Question.Title : "Deleted question",
                report.Question != null ? report.Question.Topic : string.Empty,
                report.Question != null ? report.Question.Status : "deleted",
                report.Reason,
                report.Details,
                report.Status,
                report.ReportedBy != null ? report.ReportedBy.Nickname : "unknown",
                report.CreatedAt,
                report.ResolvedAt,
                report.Question?.Statement,
                openCounts.GetValueOrDefault(report.QuestionId)))
            .ToList();

        return (items, total);
    }

    public async Task UpdateStatusAsync(
        int reportId,
        UpdateQuestionReportRequest request,
        CancellationToken ct = default)
    {
        var status = (request.Status ?? string.Empty).Trim().ToLowerInvariant();
        if (!ReportStatus.Reviewable.Contains(status))
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                ErrorCodes.ValidationError,
                "Status must be 'resolved' or 'dismissed'.");
        }

        var report = await db.QuestionReports.FirstOrDefaultAsync(r => r.Id == reportId, ct);
        if (report is null)
        {
            throw new ApiException(
                StatusCodes.Status404NotFound,
                ErrorCodes.NotFound,
                "Report not found.");
        }

        report.Status = status;
        report.ResolvedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<MyQuestionReportDto>> GetMineAsync(
        int userId,
        CancellationToken ct = default)
    {
        return await db.QuestionReports
            .AsNoTracking()
            .Where(report => report.ReportedById == userId)
            .OrderByDescending(report => report.CreatedAt)
            .Select(report => new MyQuestionReportDto(report.QuestionId, report.Reason, report.Status))
            .ToListAsync(ct);
    }

    private static ApiException DuplicateReport() =>
        new(
            StatusCodes.Status409Conflict,
            ErrorCodes.DuplicateReport,
            "You already reported this question.");
}
