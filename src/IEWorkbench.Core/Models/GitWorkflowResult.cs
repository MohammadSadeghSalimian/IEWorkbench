namespace IEWorkbench.Core.Models;

public sealed record GitWorkflowResult(
    GitWorkflowMode Mode,
    bool Success,
    string? Branch,
    IReadOnlyList<string> ChangedFiles,
    string? CommitMessage,
    string? CommitHash,
    bool PushAttempted,
    bool? PushSucceeded,
    IReadOnlyList<GitCommandStepResult> Steps,
    string? ErrorMessage);
