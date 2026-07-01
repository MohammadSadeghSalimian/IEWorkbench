namespace IEWorkbench.Core.Models;

/// <summary>
/// What the Workbench can understand from a CodeEditor Markdown report (`--output markdown`)
/// without requiring JSON. Any field that could not be found in the text is left null/empty.
/// </summary>
public sealed record CodeEditorMarkdownSummary(
    bool? Success,
    bool? SafeToApply,
    bool? FilesWritten,
    string? RequestId,
    IReadOnlyList<string> ChangedFiles,
    IReadOnlyList<string> FailedOperations);
