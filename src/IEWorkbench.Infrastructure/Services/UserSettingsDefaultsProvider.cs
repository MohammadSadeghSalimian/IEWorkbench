using IEWorkbench.Core.Interfaces;
using IEWorkbench.Core.Models;
using System.IO;

namespace IEWorkbench.Infrastructure.Services;

public sealed class UserSettingsDefaultsProvider(
    string? userProfileDirectory = null,
    string? pathEnvironment = null,
    Func<string, bool>? fileExists = null,
    Func<string, bool>? directoryExists = null)
    : IUserSettingsDefaultsProvider
{
    private readonly string _userProfileDirectory = string.IsNullOrWhiteSpace(userProfileDirectory)
        ? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
        : userProfileDirectory;
    private readonly string _pathEnvironment = pathEnvironment ?? Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
    private readonly Func<string, bool> _fileExists = fileExists ?? File.Exists;
    private readonly Func<string, bool> _directoryExists = directoryExists ?? Directory.Exists;

    public UserSettings CreateDefaults()
    {
        var matrixRepoRoot = Path.Combine(_userProfileDirectory, "source", "repos", "MatrixAnalysis");
        var matrixSolutionPath = Path.Combine(matrixRepoRoot, "MatrixAnalysis.sln");

        var repoRoot = _directoryExists(matrixRepoRoot) ? matrixRepoRoot : string.Empty;
        var solutionPath = _fileExists(matrixSolutionPath) ? matrixSolutionPath : string.Empty;

        return new UserSettings(
            RepoRoot: repoRoot,
            SolutionPath: solutionPath,
            InspectorExecutablePath: ResolveToolPath(
                "inspector",
                Path.Combine(_userProfileDirectory, "source", "repos", "ProjectInspector", "artifacts", "publish", "inspector", "inspector.exe")),
            CodeEditorExecutablePath: ResolveToolPath(
                "CodeEditor.Cli",
                Path.Combine(_userProfileDirectory, "source", "repos", "CodeEditor", "artifacts", "publish", "codeeditor", "CodeEditor.Cli.exe")),
            DotNetExecutablePath: ResolveToolPath("dotnet", null),
            BuildTarget: solutionPath,
            InspectorArguments: "ai-batch --format json --codeeditor-only true --ai true --clipboard true",
            CodeEditorArguments: "ai-preview --stdin --output json --clipboard");
    }

    private string ResolveToolPath(string commandName, string? knownPublishPath)
    {
        var onPath = TryResolveOnPath(commandName);
        if (!string.IsNullOrWhiteSpace(onPath))
        {
            return onPath;
        }

        if (!string.IsNullOrWhiteSpace(knownPublishPath) && _fileExists(knownPublishPath))
        {
            return knownPublishPath;
        }

        return commandName;
    }

    private string? TryResolveOnPath(string commandName)
    {
        foreach (var directory in _pathEnvironment.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var directCandidate = Path.Combine(directory, commandName);
            if (_fileExists(directCandidate))
            {
                return directCandidate;
            }

            var exeCandidate = directCandidate.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                ? directCandidate
                : directCandidate + ".exe";
            if (_fileExists(exeCandidate))
            {
                return exeCandidate;
            }
        }

        return null;
    }
}
