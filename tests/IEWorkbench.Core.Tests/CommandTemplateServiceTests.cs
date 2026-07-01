using FluentAssertions;
using IEWorkbench.Core.Models;
using IEWorkbench.Core.Services;

namespace IEWorkbench.Core.Tests;

public sealed class CommandTemplateServiceTests
{
    private readonly CommandTemplateService _service = new();

    [Fact]
    public void BuildInspectorAiBatch_RepeatsTypeArgumentsForEachLine()
    {
        var command = _service.BuildInspectorAiBatch(
            @"C:\Repos\MatrixAnalysis\MatrixAnalysis.sln",
            "MatrixAnalysis.FemCore.A\n\nMatrixAnalysis.FemCore.B\r\nMatrixAnalysis.FemCore.C");

        command.Should().Be("ai-batch --solution \"C:\\Repos\\MatrixAnalysis\\MatrixAnalysis.sln\" --type \"MatrixAnalysis.FemCore.A\" --type \"MatrixAnalysis.FemCore.B\" --type \"MatrixAnalysis.FemCore.C\" --format json --codeeditor-only true --ai true --clipboard true");
    }

    [Fact]
    public void BuildCodeEditorAiPreview_UsesRepoRootAndSolution()
    {
        var settings = new CommandWorkspaceSettings(
            RepoRoot: @"C:\Repos\MatrixAnalysis",
            SolutionPath: @"C:\Repos\MatrixAnalysis\MatrixAnalysis.sln",
            InspectorExecutablePath: "inspector",
            CodeEditorExecutablePath: "CodeEditor.Cli",
            DotNetExecutablePath: "dotnet");

        var command = _service.BuildCodeEditorAiPreview(settings);

        command.Should().Be("ai-preview --root \"C:\\Repos\\MatrixAnalysis\" --solution \"C:\\Repos\\MatrixAnalysis\\MatrixAnalysis.sln\" --stdin --output json --clipboard");
    }

    [Fact]
    public void BuildCodeEditorTest_UsesRepoRootAndTarget()
    {
        var settings = new CommandWorkspaceSettings(
            RepoRoot: @"C:\Repos\MatrixAnalysis",
            SolutionPath: @"C:\Repos\MatrixAnalysis\MatrixAnalysis.sln",
            InspectorExecutablePath: "inspector",
            CodeEditorExecutablePath: "CodeEditor.Cli",
            DotNetExecutablePath: "dotnet");

        var command = _service.BuildCodeEditorTest(settings, @"C:\Repos\MatrixAnalysis\MatrixAnalysis.sln");

        command.Should().Be("test --root \"C:\\Repos\\MatrixAnalysis\" --target \"C:\\Repos\\MatrixAnalysis\\MatrixAnalysis.sln\" --output markdown --clipboard");
    }

    [Fact]
    public void BuildCodeEditorTest_MatrixAnalysisExample_MatchesExactExpectedCommand()
    {
        var settings = new CommandWorkspaceSettings(
            RepoRoot: @"C:\Users\Sadegh\source\repos\MatrixAnalysis",
            SolutionPath: @"C:\Users\Sadegh\source\repos\MatrixAnalysis\MatrixAnalysis.sln",
            InspectorExecutablePath: "inspector",
            CodeEditorExecutablePath: "CodeEditor.Cli",
            DotNetExecutablePath: "dotnet");

        var command = _service.BuildCodeEditorTest(settings, @"C:\Users\Sadegh\source\repos\MatrixAnalysis\MatrixAnalysis.sln");

        command.Should().Be(
            "test --root \"C:\\Users\\Sadegh\\source\\repos\\MatrixAnalysis\" " +
            "--target \"C:\\Users\\Sadegh\\source\\repos\\MatrixAnalysis\\MatrixAnalysis.sln\" " +
            "--output markdown --clipboard");
    }

    [Fact]
    public void BuildCodeEditorTest_NoTargetGiven_FallsBackToSolutionPath()
    {
        var settings = new CommandWorkspaceSettings(
            RepoRoot: @"C:\Repos\MatrixAnalysis",
            SolutionPath: @"C:\Repos\MatrixAnalysis\MatrixAnalysis.sln",
            InspectorExecutablePath: "inspector",
            CodeEditorExecutablePath: "CodeEditor.Cli",
            DotNetExecutablePath: "dotnet");

        var command = _service.BuildCodeEditorTest(settings, target: null);

        command.Should().Be("test --root \"C:\\Repos\\MatrixAnalysis\" --target \"C:\\Repos\\MatrixAnalysis\\MatrixAnalysis.sln\" --output markdown --clipboard");
    }

    [Fact]
    public void BuildCodeEditorApplyPreview_UsesQuotedRequestId()
    {
        var settings = new CommandWorkspaceSettings(
            RepoRoot: @"C:\Repos\MatrixAnalysis",
            SolutionPath: @"C:\Repos\MatrixAnalysis\MatrixAnalysis.sln",
            InspectorExecutablePath: "inspector",
            CodeEditorExecutablePath: "CodeEditor.Cli",
            DotNetExecutablePath: "dotnet");

        var command = _service.BuildCodeEditorApplyPreview(settings, "req-42");

        command.Should().Be("apply-preview --root \"C:\\Repos\\MatrixAnalysis\" --request-id \"req-42\" --output json --clipboard");
    }
}
