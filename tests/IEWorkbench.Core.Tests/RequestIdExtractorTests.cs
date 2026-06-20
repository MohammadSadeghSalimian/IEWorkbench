using FluentAssertions;
using IEWorkbench.Core.Services;

namespace IEWorkbench.Core.Tests;

public sealed class RequestIdExtractorTests
{
    [Fact]
    public void TryExtract_FindsRequestIdInJsonPayload()
    {
        var requestId = RequestIdExtractor.TryExtract("""
            {
              "requestId": "preview-123",
              "operations": []
            }
            """);

        requestId.Should().Be("preview-123");
    }

    [Fact]
    public void TryExtract_FindsRequestIdAcrossStdoutOrStdin()
    {
        var requestId = RequestIdExtractor.TryExtract(
            "plain text",
            """
            {
              "schemaVersion": "1.0",
              "requestId": "preview-456"
            }
            """);

        requestId.Should().Be("preview-456");
    }
}
