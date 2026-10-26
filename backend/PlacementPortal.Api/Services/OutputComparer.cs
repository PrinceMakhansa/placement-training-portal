using System.Text.Json;

namespace PlacementPortal.Api.Services;

public static class OutputComparer
{
    public static bool Matches(string? actual, string? expected)
    {
        var left = (actual ?? string.Empty).Trim();
        var right = (expected ?? string.Empty).Trim();

        if (string.Equals(left, right, StringComparison.Ordinal))
        {
            return true;
        }

        if (left.Length == 0 || right.Length == 0)
        {
            return false;
        }

        try
        {
            using var actualDocument = JsonDocument.Parse(left);
            using var expectedDocument = JsonDocument.Parse(right);
            return JsonElement.DeepEquals(actualDocument.RootElement, expectedDocument.RootElement);
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
