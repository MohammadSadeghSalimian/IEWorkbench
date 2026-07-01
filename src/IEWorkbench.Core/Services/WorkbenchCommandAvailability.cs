namespace IEWorkbench.Core.Services;

/// <summary>
/// Pure predicates for whether a Workbench command should be enabled, kept separate from
/// ReactiveUI wiring so they can be unit tested without constructing the full ViewModel.
/// </summary>
public static class WorkbenchCommandAvailability
{
    /// <summary>
    /// True when apply-preview should be enabled: a CodeEditor executable is configured and a
    /// request id is present, regardless of whether that id came from auto-detection after a
    /// successful preview or was typed/pasted in manually.
    /// </summary>
    public static bool CanRunApplyPreview(string? codeEditorExecutablePath, string? requestId)
    {
        return !string.IsNullOrWhiteSpace(codeEditorExecutablePath) && !string.IsNullOrWhiteSpace(requestId);
    }
}
