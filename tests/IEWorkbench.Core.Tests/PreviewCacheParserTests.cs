using FluentAssertions;
using IEWorkbench.Core.Services;

namespace IEWorkbench.Core.Tests;

public sealed class PreviewCacheParserTests
{
    [Fact]
    public void Parse_ReturnsEntries()
    {
        const string json = """
        [
          {
            "requestId": "req-1",
            "createdAtUtc": "2026-06-20T00:00:00Z",
            "solutionPath": "MatrixAnalysis.sln",
            "operationCount": 2,
            "cachePath": "C:\\Repos\\MatrixAnalysis\\.codeeditor\\previews\\req-1.json"
          }
        ]
        """;

        var entries = PreviewCacheParser.Parse(json);

        entries.Should().HaveCount(1);
        entries[0].RequestId.Should().Be("req-1");
        entries[0].OperationCount.Should().Be(2);
    }
}
