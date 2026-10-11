using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using PlacementPortal.Api.Common;
using PlacementPortal.Api.Data;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Domain.Enums;
using PlacementPortal.Api.Dtos;

namespace PlacementPortal.Api.Services;

public class ResourceService(PlacementPortalDbContext db) : IResourceService
{
    public async Task<PagedResult<ResourceSummaryDto>> GetResourcesAsync(
        int currentUserId,
        ResourceFilter filter,
        CancellationToken ct = default)
    {
        var page = filter.Page < 1 ? 1 : filter.Page;
        var pageSize = filter.PageSize switch
        {
            < 1 => 20,
            > 100 => 100,
            _ => filter.PageSize
        };

        var dbQuery = db.Resources
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Topic))
        {
            var topicLower = filter.Topic.Trim().ToLowerInvariant();
            dbQuery = dbQuery.Where(r => r.Topic.ToLower() == topicLower);
        }

        if (!string.IsNullOrWhiteSpace(filter.Format))
        {
            var formatTrimmed = filter.Format.Trim();
            if (Enum.TryParse<ResourceFormat>(formatTrimmed, true, out var parsedFormat))
            {
                dbQuery = dbQuery.Where(r => r.Format == parsedFormat);
            }
            else
            {
                dbQuery = dbQuery.Where(_ => false);
            }
        }

        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var searchLower = filter.Q.Trim().ToLower();
            dbQuery = dbQuery.Where(r => r.Title.ToLower().Contains(searchLower));
        }

        var sortLower = filter.Sort?.Trim().ToLowerInvariant();
        dbQuery = sortLower switch
        {
            "newest" => dbQuery.OrderByDescending(r => r.CreatedAt),
            _ => dbQuery.OrderByDescending(r => r.UpvoteCount).ThenByDescending(r => r.CreatedAt)
        };

        var total = await dbQuery.CountAsync(ct);

        var resources = await dbQuery
            .Include(r => r.CreatedBy)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var items = await EnrichResourceSummariesAsync(resources, currentUserId, ct);

        return new PagedResult<ResourceSummaryDto>(items, total, page, pageSize);
    }

    public async Task<ResourceDetailDto?> GetResourceByIdAsync(
        int id,
        int currentUserId,
        CancellationToken ct = default)
    {
        var resource = await db.Resources
            .AsNoTracking()
            .Include(r => r.CreatedBy)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

        if (resource is null)
        {
            return null;
        }

        short? myVote = null;
        var isBookmarked = false;
        int? myPercentRead = null;

        if (currentUserId > 0)
        {
            var vote = await db.ResourceVotes
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.ResourceId == id && v.UserId == currentUserId, ct);
            myVote = vote?.Value;

            isBookmarked = await db.Bookmarks
                .AsNoTracking()
                .AnyAsync(b => b.ResourceId == id && b.UserId == currentUserId, ct);

            var progress = await db.ReadingProgresses
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.ResourceId == id && p.UserId == currentUserId, ct);
            myPercentRead = progress?.PercentRead;
        }

        return new ResourceDetailDto(
            resource.Id,
            resource.Title,
            resource.Topic,
            resource.Format.ToString().ToLowerInvariant(),
            resource.Content,
            resource.Url,
            resource.CreatedById,
            resource.CreatedBy?.Nickname ?? "Unknown",
            resource.UpvoteCount,
            myVote,
            isBookmarked,
            myPercentRead,
            resource.CreatedAt,
            resource.UpdatedAt
        );
    }

    public async Task<ResourceSummaryDto> CreateResourceAsync(
        int currentUserId,
        CreateResourceRequest request,
        CancellationToken ct = default)
    {
        ValidateCreateRequest(request);

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == currentUserId, ct);
        if (user is null)
        {
            throw new ApiException(ErrorCodes.Unauthorized, "User session not found.", StatusCodes.Status401Unauthorized);
        }

        var formatEnum = Enum.Parse<ResourceFormat>(request.Format.Trim(), true);
        var now = DateTime.UtcNow;

        var resource = new Resource
        {
            Title = request.Title.Trim(),
            Topic = request.Topic.Trim().ToLowerInvariant(),
            Format = formatEnum,
            Content = formatEnum == ResourceFormat.Markdown ? request.Content : null,
            Url = formatEnum == ResourceFormat.Link ? request.Url?.Trim() : null,
            CreatedById = user.Id,
            UpvoteCount = 0,
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Resources.Add(resource);
        await db.SaveChangesAsync(ct);

        return new ResourceSummaryDto(
            resource.Id,
            resource.Title,
            resource.Topic,
            resource.Format.ToString().ToLowerInvariant(),
            resource.Url,
            resource.CreatedById,
            user.Nickname,
            resource.UpvoteCount,
            null,
            false,
            null,
            resource.CreatedAt
        );
    }

    public async Task<VoteResultDto?> VoteAsync(
        int resourceId,
        int currentUserId,
        short value,
        CancellationToken ct = default)
    {
        if (value != 1 && value != -1)
        {
            throw new ApiException(ErrorCodes.ValidationError, "Vote value must be 1 (upvote) or -1 (downvote).", StatusCodes.Status400BadRequest);
        }

        var userExists = await db.Users.AnyAsync(u => u.Id == currentUserId, ct);
        if (!userExists)
        {
            throw new ApiException(ErrorCodes.Unauthorized, "User session not found.", StatusCodes.Status401Unauthorized);
        }

        var resource = await db.Resources.FirstOrDefaultAsync(r => r.Id == resourceId, ct);
        if (resource is null)
        {
            return null;
        }

        await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;

        var existingVote = await db.ResourceVotes
            .FirstOrDefaultAsync(v => v.ResourceId == resourceId && v.UserId == currentUserId, ct);

        short? myVote;
        if (existingVote is null)
        {
            db.ResourceVotes.Add(new ResourceVote
            {
                ResourceId = resourceId,
                UserId = currentUserId,
                Value = value,
                CreatedAt = DateTime.UtcNow
            });
            myVote = value;
        }
        else if (existingVote.Value == value)
        {
            db.ResourceVotes.Remove(existingVote);
            myVote = null;
        }
        else
        {
            existingVote.Value = value;
            myVote = value;
        }

        await db.SaveChangesAsync(ct);

        var newSum = await db.ResourceVotes
            .Where(v => v.ResourceId == resourceId)
            .SumAsync(v => (int)v.Value, ct);

        resource.UpvoteCount = newSum;
        await db.SaveChangesAsync(ct);

        if (tx != null)
        {
            await tx.CommitAsync(ct);
        }

        return new VoteResultDto(resource.UpvoteCount, myVote);
    }

    public async Task<VoteResultDto?> DeleteVoteAsync(
        int resourceId,
        int currentUserId,
        CancellationToken ct = default)
    {
        var resource = await db.Resources.FirstOrDefaultAsync(r => r.Id == resourceId, ct);
        if (resource is null)
        {
            return null;
        }

        var existingVote = await db.ResourceVotes
            .FirstOrDefaultAsync(v => v.ResourceId == resourceId && v.UserId == currentUserId, ct);

        if (existingVote != null)
        {
            await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;

            db.ResourceVotes.Remove(existingVote);
            await db.SaveChangesAsync(ct);

            var newSum = await db.ResourceVotes
                .Where(v => v.ResourceId == resourceId)
                .SumAsync(v => (int)v.Value, ct);

            resource.UpvoteCount = newSum;
            await db.SaveChangesAsync(ct);

            if (tx != null)
            {
                await tx.CommitAsync(ct);
            }
        }

        return new VoteResultDto(resource.UpvoteCount, null);
    }

    public async Task<bool> SetBookmarkAsync(
        int resourceId,
        int currentUserId,
        bool isBookmarked,
        CancellationToken ct = default)
    {
        var userExists = await db.Users.AnyAsync(u => u.Id == currentUserId, ct);
        if (!userExists)
        {
            throw new ApiException(ErrorCodes.Unauthorized, "User session not found.", StatusCodes.Status401Unauthorized);
        }

        var resourceExists = await db.Resources.AnyAsync(r => r.Id == resourceId, ct);
        if (!resourceExists)
        {
            return false;
        }

        var existingBookmark = await db.Bookmarks
            .FirstOrDefaultAsync(b => b.ResourceId == resourceId && b.UserId == currentUserId, ct);

        if (isBookmarked)
        {
            if (existingBookmark is null)
            {
                db.Bookmarks.Add(new Bookmark
                {
                    ResourceId = resourceId,
                    UserId = currentUserId,
                    CreatedAt = DateTime.UtcNow
                });
                await db.SaveChangesAsync(ct);
            }
        }
        else
        {
            if (existingBookmark != null)
            {
                db.Bookmarks.Remove(existingBookmark);
                await db.SaveChangesAsync(ct);
            }
        }

        return true;
    }

    public async Task<bool> UpdateProgressAsync(
        int resourceId,
        int currentUserId,
        int percentRead,
        CancellationToken ct = default)
    {
        if (percentRead < 0 || percentRead > 100)
        {
            throw new ApiException(ErrorCodes.ValidationError, "Reading progress must be between 0 and 100 percent.", StatusCodes.Status400BadRequest);
        }

        var userExists = await db.Users.AnyAsync(u => u.Id == currentUserId, ct);
        if (!userExists)
        {
            throw new ApiException(ErrorCodes.Unauthorized, "User session not found.", StatusCodes.Status401Unauthorized);
        }

        var resourceExists = await db.Resources.AnyAsync(r => r.Id == resourceId, ct);
        if (!resourceExists)
        {
            return false;
        }

        var existingProgress = await db.ReadingProgresses
            .FirstOrDefaultAsync(p => p.ResourceId == resourceId && p.UserId == currentUserId, ct);

        if (existingProgress is null)
        {
            db.ReadingProgresses.Add(new ReadingProgress
            {
                ResourceId = resourceId,
                UserId = currentUserId,
                PercentRead = percentRead,
                UpdatedAt = DateTime.UtcNow
            });
        }
        else
        {
            existingProgress.PercentRead = percentRead;
            existingProgress.UpdatedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<PagedResult<ResourceSummaryDto>> GetMyBookmarksAsync(
        int currentUserId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var validPage = page < 1 ? 1 : page;
        var validPageSize = pageSize switch
        {
            < 1 => 20,
            > 100 => 100,
            _ => pageSize
        };

        var query = db.Bookmarks
            .AsNoTracking()
            .Where(b => b.UserId == currentUserId);

        var total = await query.CountAsync(ct);

        var bookmarks = await query
            .OrderByDescending(b => b.CreatedAt)
            .Skip((validPage - 1) * validPageSize)
            .Take(validPageSize)
            .ToListAsync(ct);

        if (bookmarks.Count == 0)
        {
            return new PagedResult<ResourceSummaryDto>([], total, validPage, validPageSize);
        }

        var resourceIds = bookmarks.Select(b => b.ResourceId).ToList();

        var resources = await db.Resources
            .AsNoTracking()
            .Include(r => r.CreatedBy)
            .Where(r => resourceIds.Contains(r.Id))
            .ToListAsync(ct);

        var resourceMap = resources.ToDictionary(r => r.Id);

        var votes = await db.ResourceVotes
            .AsNoTracking()
            .Where(v => v.UserId == currentUserId && resourceIds.Contains(v.ResourceId))
            .ToDictionaryAsync(v => v.ResourceId, v => (short?)v.Value, ct);

        var progresses = await db.ReadingProgresses
            .AsNoTracking()
            .Where(p => p.UserId == currentUserId && resourceIds.Contains(p.ResourceId))
            .ToDictionaryAsync(p => p.ResourceId, p => (int?)p.PercentRead, ct);

        var items = new List<ResourceSummaryDto>();
        foreach (var b in bookmarks)
        {
            if (resourceMap.TryGetValue(b.ResourceId, out var r))
            {
                items.Add(new ResourceSummaryDto(
                    r.Id,
                    r.Title,
                    r.Topic,
                    r.Format.ToString().ToLowerInvariant(),
                    r.Url,
                    r.CreatedById,
                    r.CreatedBy?.Nickname ?? "Unknown",
                    r.UpvoteCount,
                    votes.GetValueOrDefault(r.Id),
                    true,
                    progresses.GetValueOrDefault(r.Id),
                    r.CreatedAt
                ));
            }
        }

        return new PagedResult<ResourceSummaryDto>(items, total, validPage, validPageSize);
    }

    public async Task<bool> DeleteResourceByAdminAsync(int id, CancellationToken ct = default)
    {
        var resource = await db.Resources.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (resource is null)
        {
            return false;
        }

        db.Resources.Remove(resource);
        await db.SaveChangesAsync(ct);
        return true;
    }

    private static void ValidateCreateRequest(CreateResourceRequest? request)
    {
        if (request is null)
        {
            throw new ApiException(ErrorCodes.ValidationError, "Request body cannot be null.", StatusCodes.Status400BadRequest);
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ApiException(ErrorCodes.ValidationError, "Title is required.", StatusCodes.Status400BadRequest);
        }

        if (request.Title.Trim().Length > 200)
        {
            throw new ApiException(ErrorCodes.ValidationError, "Title cannot exceed 200 characters.", StatusCodes.Status400BadRequest);
        }

        if (string.IsNullOrWhiteSpace(request.Topic) || !TopicConstants.IsValidResourceTopic(request.Topic))
        {
            throw new ApiException(
                ErrorCodes.ValidationError,
                $"Topic is invalid. Must be one of: {string.Join(", ", TopicConstants.ResourceTopics)}.",
                StatusCodes.Status400BadRequest);
        }

        if (string.IsNullOrWhiteSpace(request.Format) || !ResourceFormats.IsValid(request.Format))
        {
            throw new ApiException(ErrorCodes.ValidationError, "Format must be either 'markdown' or 'link'.", StatusCodes.Status400BadRequest);
        }

        var formatEnum = Enum.Parse<ResourceFormat>(request.Format.Trim(), true);
        if (formatEnum == ResourceFormat.Markdown)
        {
            if (string.IsNullOrWhiteSpace(request.Content))
            {
                throw new ApiException(ErrorCodes.ValidationError, "Markdown resources require content.", StatusCodes.Status400BadRequest);
            }

            if (request.Content.Trim().Length < 10)
            {
                throw new ApiException(ErrorCodes.ValidationError, "Markdown content must be at least 10 characters.", StatusCodes.Status400BadRequest);
            }
        }
        else if (formatEnum == ResourceFormat.Link)
        {
            if (string.IsNullOrWhiteSpace(request.Url))
            {
                throw new ApiException(ErrorCodes.ValidationError, "Link resources require a URL.", StatusCodes.Status400BadRequest);
            }

            var trimmedUrl = request.Url.Trim();
            if (trimmedUrl.Length > 500)
            {
                throw new ApiException(ErrorCodes.ValidationError, "URL cannot exceed 500 characters.", StatusCodes.Status400BadRequest);
            }

            if (!Uri.TryCreate(trimmedUrl, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new ApiException(ErrorCodes.ValidationError, "URL must be a valid HTTP or HTTPS web address.", StatusCodes.Status400BadRequest);
            }
        }
    }

    private async Task<IReadOnlyList<ResourceSummaryDto>> EnrichResourceSummariesAsync(
        List<Resource> resources,
        int currentUserId,
        CancellationToken ct)
    {
        if (resources.Count == 0)
        {
            return [];
        }

        if (currentUserId <= 0)
        {
            return resources.Select(r => new ResourceSummaryDto(
                r.Id,
                r.Title,
                r.Topic,
                r.Format.ToString().ToLowerInvariant(),
                r.Url,
                r.CreatedById,
                r.CreatedBy?.Nickname ?? "Unknown",
                r.UpvoteCount,
                null,
                false,
                null,
                r.CreatedAt
            )).ToList();
        }

        var resourceIds = resources.Select(r => r.Id).ToList();

        var votes = await db.ResourceVotes
            .AsNoTracking()
            .Where(v => v.UserId == currentUserId && resourceIds.Contains(v.ResourceId))
            .ToDictionaryAsync(v => v.ResourceId, v => (short?)v.Value, ct);

        var bookmarks = (await db.Bookmarks
            .AsNoTracking()
            .Where(b => b.UserId == currentUserId && resourceIds.Contains(b.ResourceId))
            .Select(b => b.ResourceId)
            .ToListAsync(ct))
            .ToHashSet();

        var progresses = await db.ReadingProgresses
            .AsNoTracking()
            .Where(p => p.UserId == currentUserId && resourceIds.Contains(p.ResourceId))
            .ToDictionaryAsync(p => p.ResourceId, p => (int?)p.PercentRead, ct);

        return resources.Select(r => new ResourceSummaryDto(
            r.Id,
            r.Title,
            r.Topic,
            r.Format.ToString().ToLowerInvariant(),
            r.Url,
            r.CreatedById,
            r.CreatedBy?.Nickname ?? "Unknown",
            r.UpvoteCount,
            votes.GetValueOrDefault(r.Id),
            bookmarks.Contains(r.Id),
            progresses.GetValueOrDefault(r.Id),
            r.CreatedAt
        )).ToList();
    }
}
