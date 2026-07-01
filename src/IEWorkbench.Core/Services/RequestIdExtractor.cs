using System.Text.Json;
using System.Text.RegularExpressions;

namespace IEWorkbench.Core.Services;

public static class RequestIdExtractor
{
    private static readonly Regex RequestIdRegex = new("\"requestId\"\\s*:\\s*\"(?<value>[^\"]+)\"", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    // Matches CodeEditor's Markdown report line: "Request id: <value>" (see MarkdownReportRenderer).
    private static readonly Regex MarkdownRequestIdRegex = new(
        "^Request id:\\s*(?<value>\\S+)", RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.Multiline | RegexOptions.IgnoreCase);

    public static string? TryExtract(params string?[] texts)
    {
        foreach (var text in texts)
        {
            var requestId = TryExtractSingle(text);
            if (!string.IsNullOrWhiteSpace(requestId))
            {
                return requestId;
            }
        }

        return null;
    }

    private static string? TryExtractSingle(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(text);
            return TryFindRequestId(document.RootElement);
        }
        catch (JsonException)
        {
            var match = RequestIdRegex.Match(text);
            if (match.Success)
            {
                return match.Groups["value"].Value;
            }

            var markdownMatch = MarkdownRequestIdRegex.Match(text);
            return markdownMatch.Success ? markdownMatch.Groups["value"].Value : null;
        }
    }

    private static string? TryFindRequestId(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    if (string.Equals(property.Name, "requestId", StringComparison.OrdinalIgnoreCase)
                        && property.Value.ValueKind == JsonValueKind.String)
                    {
                        return property.Value.GetString();
                    }

                    var nestedValue = TryFindRequestId(property.Value);
                    if (!string.IsNullOrWhiteSpace(nestedValue))
                    {
                        return nestedValue;
                    }
                }

                break;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    var nestedValue = TryFindRequestId(item);
                    if (!string.IsNullOrWhiteSpace(nestedValue))
                    {
                        return nestedValue;
                    }
                }

                break;
        }

        return null;
    }
}
