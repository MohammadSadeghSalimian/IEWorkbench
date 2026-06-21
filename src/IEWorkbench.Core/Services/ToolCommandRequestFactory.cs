using IEWorkbench.Core.Models;

namespace IEWorkbench.Core.Services;

public sealed class ToolCommandRequestFactory
{
    private readonly CommandTemplateService _templateService;

    public ToolCommandRequestFactory(CommandTemplateService? templateService = null)
    {
        _templateService = templateService ?? new CommandTemplateService();
    }

    public ToolCommandRequest CreateInspectorRequest(CommandWorkspaceSettings settings, string arguments, string? standardInput)
    {
        return new ToolCommandRequest(
            ToolName: "Inspector",
            ExecutablePath: settings.InspectorExecutablePath,
            Arguments: arguments.Trim(),
            WorkingDirectory: ResolveWorkingDirectory(settings.RepoRoot),
            StandardInput: NormalizeInput(standardInput));
    }

    public ToolCommandRequest CreateCodeEditorRequest(CommandWorkspaceSettings settings, string arguments, string? standardInput)
    {
        return new ToolCommandRequest(
            ToolName: "CodeEditor",
            ExecutablePath: settings.CodeEditorExecutablePath,
            Arguments: arguments.Trim(),
            WorkingDirectory: ResolveWorkingDirectory(settings.RepoRoot),
            StandardInput: NormalizeInput(standardInput));
    }

    public ToolCommandRequest CreateCodeEditorApplyPreviewRequest(CommandWorkspaceSettings settings, string requestId)
    {
        return new ToolCommandRequest(
            ToolName: "CodeEditor",
            ExecutablePath: settings.CodeEditorExecutablePath,
            Arguments: _templateService.BuildCodeEditorApplyPreview(settings, requestId),
            WorkingDirectory: ResolveWorkingDirectory(settings.RepoRoot),
            StandardInput: null);
    }

    public ToolCommandRequest CreateDotNetBuildRequest(CommandWorkspaceSettings settings, string buildTarget)
    {
        var target = string.IsNullOrWhiteSpace(buildTarget) ? settings.SolutionPath : buildTarget.Trim();
        return new ToolCommandRequest(
            ToolName: "dotnet",
            ExecutablePath: settings.DotNetExecutablePath,
            Arguments: $"build \"{target}\"",
            WorkingDirectory: ResolveWorkingDirectory(settings.RepoRoot),
            StandardInput: null);
    }

    public ToolCommandRequest CreatePreviewCacheListRequest(CommandWorkspaceSettings settings)
    {
        return new ToolCommandRequest(
            ToolName: "CodeEditor",
            ExecutablePath: settings.CodeEditorExecutablePath,
            Arguments: _templateService.BuildCodeEditorPreviewCacheList(settings),
            WorkingDirectory: ResolveWorkingDirectory(settings.RepoRoot),
            StandardInput: null);
    }

    public ToolCommandRequest CreatePreviewCacheClearRequest(CommandWorkspaceSettings settings, string? requestId, bool clearAll)
    {
        var arguments = clearAll
            ? _templateService.BuildCodeEditorPreviewCacheClearAll(settings)
            : _templateService.BuildCodeEditorPreviewCacheClearSelected(settings, requestId);

        return new ToolCommandRequest(
            ToolName: "CodeEditor",
            ExecutablePath: settings.CodeEditorExecutablePath,
            Arguments: arguments,
            WorkingDirectory: ResolveWorkingDirectory(settings.RepoRoot),
            StandardInput: null);
    }

    public ToolCommandRequest CreateVersionRequest(string toolName, string executablePath)
    {
        var arguments = string.Equals(toolName, "Inspector", StringComparison.OrdinalIgnoreCase)
            ? _templateService.BuildInspectorVersion()
            : _templateService.BuildCodeEditorVersion();

        return new ToolCommandRequest(
            ToolName: toolName,
            ExecutablePath: executablePath,
            Arguments: arguments,
            WorkingDirectory: ResolveWorkingDirectory(Path.GetDirectoryName(executablePath) ?? Environment.CurrentDirectory),
            StandardInput: null);
    }

    private static string ResolveWorkingDirectory(string candidate)
    {
        return string.IsNullOrWhiteSpace(candidate) ? Environment.CurrentDirectory : candidate.Trim();
    }

    // Preserve an empty (but non-null) string rather than collapsing it to null: a null
    // StandardInput tells ProcessRunner not to redirect stdin at all, which means a child process
    // invoked with --stdin inherits this (GUI, console-less) process's stdin handle and can hang
    // forever waiting for input that will never arrive. An empty, redirected stdin is closed
    // immediately (EOF), so a CLI reading from it fails fast instead of hanging.
    private static string? NormalizeInput(string? text)
    {
        return text?.Replace("\r\n", "\n", StringComparison.Ordinal);
    }
}
