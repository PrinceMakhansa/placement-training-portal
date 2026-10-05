namespace PlacementPortal.Api.Dtos;

public record ApiResponse<T>(T Data, PagedMeta? Meta = null);

public record PagedMeta(int Total, int Page, int PageSize);
