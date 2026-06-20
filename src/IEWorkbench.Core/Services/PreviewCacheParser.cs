using System.Text.Json;
using IEWorkbench.Core.Models;

namespace IEWorkbench.Core.Services;

public static class PreviewCacheParser
{
    public static IReadOnlyList<PreviewCacheEntry> Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        using var document = JsonDocument.Parse(json);
        var items = new List<PreviewCacheEntry>();
        foreach (var element in document.RootElement.EnumerateArray())
        {
            items.Add(new PreviewCacheEntry(
                RequestId: element.GetProperty("requestId").GetString() ?? string.Empty,
                CreatedAtUtc: TryParseDateTime(element, "createdAtUtc"),
                SolutionPath: element.GetProperty("solutionPath").GetString() ?? string.Empty,
                OperationCount: element.GetProperty("operationCount").GetInt32(),
                CachePath: element.GetProperty("cachePath").GetString() ?? string.Empty));
        }

        return items;
    }

    private static DateTimeOffset? TryParseDateTime(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var property)
            && DateTimeOffset.TryParse(property.GetString(), out var value)
                ? value
                : null;
    }
}
