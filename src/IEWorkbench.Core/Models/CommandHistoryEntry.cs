namespace IEWorkbench.Core.Models;

public sealed record CommandHistoryEntry(
    ToolCommandResult Result,
    string ExecutablePath,
    string Arguments,
    string? RequestId);
