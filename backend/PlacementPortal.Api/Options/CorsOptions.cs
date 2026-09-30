namespace PlacementPortal.Api.Options;

public class CorsOptions
{
    public const string SectionName = "Cors";
    public const string PolicyName = "FrontendOrigins";
    public List<string> AllowedOrigins { get; set; } = [];
}
