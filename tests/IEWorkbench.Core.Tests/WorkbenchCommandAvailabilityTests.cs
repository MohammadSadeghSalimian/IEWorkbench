using FluentAssertions;
using IEWorkbench.Core.Services;

namespace IEWorkbench.Core.Tests;

public sealed class WorkbenchCommandAvailabilityTests
{
    [Fact]
    public void CanRunApplyPreview_RequestIdDetectedAfterSuccessfulPreview_IsEnabled()
    {
        // Simulates what happens after a successful CodeEditor ai-preview: the JSON response
        // contains a requestId, which RequestIdExtractor pulls out and stores as DetectedRequestId.
        const string previewStdout = """{"schemaVersion":"1.0","requestId":"matrix-truss-001","success":true}""";
        var detectedRequestId = RequestIdExtractor.TryExtract(previewStdout);

        var canRun = WorkbenchCommandAvailability.CanRunApplyPreview("CodeEditor.Cli.exe", detectedRequestId);

        canRun.Should().BeTrue();
    }

    [Fact]
    public void CanRunApplyPreview_RequestIdEnteredManually_IsEnabled()
    {
        var canRun = WorkbenchCommandAvailability.CanRunApplyPreview("CodeEditor.Cli.exe", "manually-pasted-id");

        canRun.Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void CanRunApplyPreview_NoRequestId_IsDisabled(string? requestId)
    {
        var canRun = WorkbenchCommandAvailability.CanRunApplyPreview("CodeEditor.Cli.exe", requestId);

        canRun.Should().BeFalse();
    }

    [Fact]
    public void CanRunApplyPreview_NoExecutablePath_IsDisabledEvenWithRequestId()
    {
        var canRun = WorkbenchCommandAvailability.CanRunApplyPreview(string.Empty, "some-id");

        canRun.Should().BeFalse();
    }
}
