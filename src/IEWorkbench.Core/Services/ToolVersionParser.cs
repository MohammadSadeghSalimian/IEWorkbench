using System.Text.Json;
using IEWorkbench.Core.Models;

namespace IEWorkbench.Core.Services;

public static class ToolVersionParser
{
    public static ToolVersionInfo Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        return new ToolVersionInfo(
            Tool: root.GetProperty("tool").GetString() ?? string.Empty,
            Version: root.GetProperty("version").GetString() ?? string.Empty,
            GitCommit: root.GetProperty("gitCommit").GetString() ?? string.Empty,
            BuildDateUtc: root.GetProperty("buildDateUtc").GetString() ?? string.Empty,
            Configuration: root.GetProperty("configuration").GetString() ?? string.Empty,
            TargetFramework: root.GetProperty("targetFramework").GetString() ?? string.Empty,
            ExecutablePath: root.GetProperty("executablePath").GetString() ?? string.Empty,
            BaseDirectory: root.GetProperty("baseDirectory").GetString() ?? string.Empty);
    }
}
