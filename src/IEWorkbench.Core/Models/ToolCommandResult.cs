namespace IEWorkbench.Core.Models;

public sealed record ToolCommandResult(
    string ToolName,
    string CommandLine,
    string WorkingDirectory,
    int ExitCode,
    TimeSpan Duration,
    string StandardOutput,
    string StandardError,
    string? StandardInput,
    DateTimeOffset StartedAt,
    DateTimeOffset FinishedAt);
