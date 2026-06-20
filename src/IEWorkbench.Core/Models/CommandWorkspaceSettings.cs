namespace IEWorkbench.Core.Models;

public sealed record CommandWorkspaceSettings(
    string RepoRoot,
    string SolutionPath,
    string InspectorExecutablePath,
    string CodeEditorExecutablePath,
    string DotNetExecutablePath);
