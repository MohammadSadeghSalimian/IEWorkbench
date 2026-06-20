using FluentAssertions;
using IEWorkbench.Infrastructure.Services;

namespace IEWorkbench.Core.Tests;

public sealed class UserSettingsDefaultsProviderTests
{
    [Fact]
    public void CreateDefaults_UsesPathToolsAndMatrixAnalysisDefaultsWhenPresent()
    {
        var root = Path.Combine(Path.GetTempPath(), "IEWorkbench.Defaults", Guid.NewGuid().ToString("N"));
        var pathToolDir = Path.Combine(root, "tools");
        var inspectorOnPath = Path.Combine(pathToolDir, "inspector.exe");
        var codeEditorOnPath = Path.Combine(pathToolDir, "CodeEditor.Cli.exe");
        var dotnetOnPath = Path.Combine(pathToolDir, "dotnet.exe");
        var matrixRepo = Path.Combine(root, "source", "repos", "MatrixAnalysis");
        var matrixSolution = Path.Combine(matrixRepo, "MatrixAnalysis.sln");

        Directory.CreateDirectory(pathToolDir);
        Directory.CreateDirectory(matrixRepo);
        File.WriteAllText(inspectorOnPath, string.Empty);
        File.WriteAllText(codeEditorOnPath, string.Empty);
        File.WriteAllText(dotnetOnPath, string.Empty);
        File.WriteAllText(matrixSolution, string.Empty);

        var provider = new UserSettingsDefaultsProvider(
            userProfileDirectory: root,
            pathEnvironment: pathToolDir);

        var defaults = provider.CreateDefaults();

        defaults.RepoRoot.Should().Be(matrixRepo);
        defaults.SolutionPath.Should().Be(matrixSolution);
        defaults.BuildTarget.Should().Be(matrixSolution);
        defaults.InspectorExecutablePath.Should().Be(inspectorOnPath);
        defaults.CodeEditorExecutablePath.Should().Be(codeEditorOnPath);
        defaults.DotNetExecutablePath.Should().Be(dotnetOnPath);
    }
}
