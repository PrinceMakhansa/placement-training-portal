namespace PlacementPortal.Api.Dtos;

public record ApiError(string Code, string Message);

public record ApiErrorResponse(ApiError Error);
