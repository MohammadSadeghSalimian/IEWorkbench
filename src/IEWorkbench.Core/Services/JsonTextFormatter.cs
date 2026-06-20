using System.Text.Json;

namespace IEWorkbench.Core.Services;

public static class JsonTextFormatter
{
    public static bool TryFormat(string? text, out string formattedText)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            formattedText = string.Empty;
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(text);
            formattedText = JsonSerializer.Serialize(document.RootElement, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            return true;
        }
        catch (JsonException)
        {
            formattedText = text;
            return false;
        }
    }
}
