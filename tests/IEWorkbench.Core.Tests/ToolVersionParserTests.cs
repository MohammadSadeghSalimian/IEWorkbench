using FluentAssertions;
using IEWorkbench.Core.Services;

namespace IEWorkbench.Core.Tests;

public sealed class ToolVersionParserTests
{
    [Fact]
    public void Parse_ReturnsVersionInfo()
    {
        const string json = """
        {
          "tool": "Inspector",
          "version": "1.2.0",
          "gitCommit": "abc1234",
          "buildDateUtc": "2026-06-20T10:00:00Z",
          "configuration": "Release",
          "targetFramework": "net10.0",
          "executablePath": "C:\\Tools\\inspector.exe",
          "baseDirectory": "C:\\Tools\\"
        }
        """;

        var version = ToolVersionParser.Parse(json);

        version.Tool.Should().Be("Inspector");
        version.Version.Should().Be("1.2.0");
        version.GitCommit.Should().Be("abc1234");
    }
}


