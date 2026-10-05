using System.Text.RegularExpressions;

namespace PlacementPortal.Api.Services;

public static class NicknameValidator
{
    public const int MinLength = 3;
    public const int MaxLength = 32;

    private static readonly Regex Pattern = new("^[A-Za-z0-9_]{3,32}\\z", RegexOptions.Compiled);

    public static bool IsValid(string? nickname) => Pattern.IsMatch(nickname ?? string.Empty);

    public static string? Validate(string? nickname)
    {
        if (string.IsNullOrWhiteSpace(nickname))
        {
            return "A nickname is required.";
        }

        if (!Pattern.IsMatch(nickname))
        {
            return $"A nickname must be {MinLength} to {MaxLength} characters and may contain only letters, digits, or underscores.";
        }

        return null;
    }
}
