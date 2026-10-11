namespace PlacementPortal.Api.Dtos;

public record ResourceSummaryDto(
    int Id,
    string Title,
    string Topic,
    string Format,
    string? Url,
    int CreatedById,
    string AuthorNickname,
    int UpvoteCount,
    short? MyVote,
    bool IsBookmarked,
    int? MyPercentRead,
    DateTime CreatedAt
);

public record ResourceDetailDto(
    int Id,
    string Title,
    string Topic,
    string Format,
    string? Content,
    string? Url,
    int CreatedById,
    string AuthorNickname,
    int UpvoteCount,
    short? MyVote,
    bool IsBookmarked,
    int? MyPercentRead,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

public record CreateResourceRequest(
    string Title,
    string Topic,
    string Format,
    string? Content = null,
    string? Url = null
);

public record VoteRequest(
    short Value
);

public record VoteResultDto(
    int UpvoteCount,
    short? MyVote
);

public record UpdateReadingProgressRequest(
    int PercentRead
);

public record ResourceFilter(
    string? Topic = null,
    string? Format = null,
    string? Q = null,
    string? Sort = "upvotes",
    int Page = 1,
    int PageSize = 20
);

public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Total,
    int Page,
    int PageSize
);
