namespace PlacementPortal.Api.Options;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string SecretKey { get; set; } = "placeprep_super_secret_jwt_key_for_development_at_least_32_bytes_long!";
    public string Issuer { get; set; } = "PlacePrepApi";
    public string Audience { get; set; } = "PlacePrepAdmin";
    public int ExpirationHours { get; set; } = 12;
}
