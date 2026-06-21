using FluentAssertions;
using IEWorkbench.Core.Models;
using IEWorkbench.Core.Services;

namespace IEWorkbench.Core.Tests;

public sealed class ToolCommandRequestFactoryTests
{
    private readonly ToolCommandRequestFactory _factory = new();

    private static readonly CommandWorkspaceSettings Settings = new(
        RepoRoot: @"C:\Repos\MatrixAnalysis",
        SolutionPath: @"C:\Repos\MatrixAnalysis\MatrixAnalysis.sln",
        InspectorExecutablePath: @"C:\Tools\inspector.exe",
        CodeEditorExecutablePath: @"C:\Tools\CodeEditor.Cli.exe",
        DotNetExecutablePath: "dotnet");

    [Fact]
    public void CreateInspectorRequest_UsesWorkspaceRootAndTrimmedArguments()
    {
        var request = _factory.CreateInspectorRequest(Settings, " ai-batch --ai true ", "{ }");

        request.ToolName.Should().Be("Inspector");
        request.ExecutablePath.Should().Be(Settings.InspectorExecutablePath);
        request.Arguments.Should().Be("ai-batch --ai true");
        request.WorkingDirectory.Should().Be(Settings.RepoRoot);
        request.StandardInput.Should().Be("{ }");
    }

    [Fact]
    public void CreateCodeEditorRequest_UsesFullArgumentsVerbatim()
    {
        var request = _factory.CreateCodeEditorRequest(
            Settings,
            "ai-preview --root \"C:\\Repos\\MatrixAnalysis\" --solution \"C:\\Repos\\MatrixAnalysis\\MatrixAnalysis.sln\" --stdin --output json --clipboard",
            "{\"x\":1}");

        request.ToolName.Should().Be("CodeEditor");
        request.Arguments.Should().Be("ai-preview --root \"C:\\Repos\\MatrixAnalysis\" --solution \"C:\\Repos\\MatrixAnalysis\\MatrixAnalysis.sln\" --stdin --output json --clipboard");
    }

    [Fact]
    public void CreatePreviewCacheListRequest_BuildsExpectedCommand()
    {
        var request = _factory.CreatePreviewCacheListRequest(Settings);

        request.Arguments.Should().Be($"preview-cache list --root \"{Settings.RepoRoot}\" --output json");
    }

    [Fact]
    public void CreateCodeEditorApplyPreviewRequest_QuotesRequestId()
    {
        var request = _factory.CreateCodeEditorApplyPreviewRequest(Settings, "preview-123");

        request.Arguments.Should().Be($"apply-preview --root \"{Settings.RepoRoot}\" --request-id \"preview-123\" --output json --clipboard");
    }

    [Fact]
    public void CreateCodeEditorRequest_EmptyStandardInput_StaysEmptyNotNull()
    {
        // Regression: an empty (but non-null) StandardInput must be preserved so ProcessRunner
        // redirects and immediately closes stdin (clean EOF), instead of collapsing to null and
        // leaving stdin unredirected, which can hang a --stdin command forever in a GUI process
        // with no console attached.
        var request = _factory.CreateCodeEditorRequest(Settings, "ai-preview --stdin --output json", string.Empty);

        request.StandardInput.Should().NotBeNull();
        request.StandardInput.Should().BeEmpty();
    }

    [Fact]
    public void CreateInspectorRequest_NullStandardInput_StaysNull()
    {
        var request = _factory.CreateInspectorRequest(Settings, "ai-batch --ai true", null);

        request.StandardInput.Should().BeNull();
    }
}
