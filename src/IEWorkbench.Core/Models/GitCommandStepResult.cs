namespace IEWorkbench.Core.Models;

public sealed record GitCommandStepResult(
    string Description,
    string CommandLine,
    int ExitCode,
    string StandardOutput,
    string StandardError,
    bool Success);
