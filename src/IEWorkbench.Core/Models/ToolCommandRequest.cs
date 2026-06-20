namespace IEWorkbench.Core.Models;

public sealed record ToolCommandRequest(
    string ToolName,
    string ExecutablePath,
    string Arguments,
    string WorkingDirectory,
    string? StandardInput);
