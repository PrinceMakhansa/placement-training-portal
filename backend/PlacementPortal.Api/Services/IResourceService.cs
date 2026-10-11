using PlacementPortal.Api.Dtos;

namespace PlacementPortal.Api.Services;

public interface IResourceService
{
    Task<PagedResult<ResourceSummaryDto>> GetResourcesAsync(int currentUserId, ResourceFilter filter, CancellationToken ct = default);
    Task<ResourceDetailDto?> GetResourceByIdAsync(int id, int currentUserId, CancellationToken ct = default);
    Task<ResourceSummaryDto> CreateResourceAsync(int currentUserId, CreateResourceRequest request, CancellationToken ct = default);
    Task<VoteResultDto?> VoteAsync(int resourceId, int currentUserId, short value, CancellationToken ct = default);
    Task<VoteResultDto?> DeleteVoteAsync(int resourceId, int currentUserId, CancellationToken ct = default);
    Task<bool> SetBookmarkAsync(int resourceId, int currentUserId, bool isBookmarked, CancellationToken ct = default);
    Task<bool> UpdateProgressAsync(int resourceId, int currentUserId, int percentRead, CancellationToken ct = default);
    Task<PagedResult<ResourceSummaryDto>> GetMyBookmarksAsync(int currentUserId, int page, int pageSize, CancellationToken ct = default);
    Task<bool> DeleteResourceByAdminAsync(int id, CancellationToken ct = default);
}
