namespace IEWorkbench.Core.Models;

public sealed record UserSettings(
    string RepoRoot,
    string SolutionPath,
    string InspectorExecutablePath,
    string CodeEditorExecutablePath,
    string DotNetExecutablePath,
    string BuildTarget,
    string InspectorArguments,
    string CodeEditorArguments);
