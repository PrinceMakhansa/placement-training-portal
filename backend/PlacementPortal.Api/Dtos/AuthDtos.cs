namespace PlacementPortal.Api.Dtos;

public record AdminLoginRequest(string? Username, string? Password);

public record AdminLoginResponse(string Token, int ExpiresIn);
