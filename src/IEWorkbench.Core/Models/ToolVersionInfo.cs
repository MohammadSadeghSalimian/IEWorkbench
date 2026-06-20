namespace IEWorkbench.Core.Models;

public sealed record ToolVersionInfo(
    string Tool,
    string Version,
    string GitCommit,
    string BuildDateUtc,
    string Configuration,
    string TargetFramework,
    string ExecutablePath,
    string BaseDirectory);
