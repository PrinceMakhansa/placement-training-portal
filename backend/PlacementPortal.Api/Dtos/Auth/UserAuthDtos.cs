namespace PlacementPortal.Api.Dtos.Auth;

public record UserRegisterRequest(string Username, string Password, string? Email = null);

public record UserLoginRequest(string Username, string Password);

public record UserUpgradeRequest(string Username, string Password, string? Email = null);
