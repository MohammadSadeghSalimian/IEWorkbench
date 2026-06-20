using FluentAssertions;
using IEWorkbench.Core.Models;
using IEWorkbench.Core.Requests;
using IEWorkbench.Core.Services;
using Xunit;

namespace IEWorkbench.Core.Tests;

public sealed class MediatorRegistrationTests
{
    [Fact]
    public void CheckToolVersionRequest_WrapsToolCommandRequest()
    {
        var command = new ToolCommandRequest(
            ToolName: "Inspector",
            ExecutablePath: @"C:\Users\Sadegh\source\repos\ProjectInspector\artifacts\publish\inspector\inspector.exe",
            Arguments: "version --format json",
            WorkingDirectory: @"C:\Users\Sadegh\source\repos\ProjectInspector",
            StandardInput: null);

        var request = new CheckToolVersionRequest(command);

        request.Command.Should().Be(command);
    }

    [Fact]
    public void ToolCommandRequestFactory_CreatesInspectorVersionRequest()
    {
        var factory = new ToolCommandRequestFactory();

        var request = factory.CreateVersionRequest(
            "Inspector",
            @"C:\Users\Sadegh\source\repos\ProjectInspector\artifacts\publish\inspector\inspector.exe");

        request.ToolName.Should().Be("Inspector");
        request.Arguments.Should().Be("version --format json");
        request.StandardInput.Should().BeNull();
    }

    [Fact]
    public void ToolCommandRequestFactory_CreatesCodeEditorVersionRequest()
    {
        var factory = new ToolCommandRequestFactory();

        var request = factory.CreateVersionRequest(
            "CodeEditor",
            @"C:\Users\Sadegh\source\repos\CodeEditor\artifacts\publish\codeeditor\CodeEditor.Cli.exe");

        request.ToolName.Should().Be("CodeEditor");
        request.Arguments.Should().Be("version --output json");
        request.StandardInput.Should().BeNull();
    }
}
