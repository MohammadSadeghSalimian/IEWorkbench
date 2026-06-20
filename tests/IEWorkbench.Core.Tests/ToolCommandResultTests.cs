using FluentAssertions;
using IEWorkbench.Core.Models;

namespace IEWorkbench.Core.Tests;

public sealed class ToolCommandResultTests
{
    [Fact]
    public void ResultRecord_RetainsGivenValues()
    {
        var startedAt = DateTimeOffset.Parse("2026-06-20T10:00:00+00:00");
        var finishedAt = startedAt.AddSeconds(2);
        var result = new ToolCommandResult(
            ToolName: "Inspector",
            CommandLine: "\"inspector\" version --format json",
            WorkingDirectory: @"C:\Repos\ProjectInspector",
            ExitCode: 0,
            Duration: finishedAt - startedAt,
            StandardOutput: "{\"tool\":\"Inspector\"}",
            StandardError: string.Empty,
            StandardInput: null,
            StartedAt: startedAt,
            FinishedAt: finishedAt);

        result.ToolName.Should().Be("Inspector");
        result.ExitCode.Should().Be(0);
        result.Duration.Should().Be(TimeSpan.FromSeconds(2));
        result.StandardOutput.Should().Contain("Inspector");
    }
}
