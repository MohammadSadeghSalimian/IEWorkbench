using FluentAssertions;
using IEWorkbench.Core.Services;

namespace IEWorkbench.Core.Tests;

public sealed class CodeEditorMarkdownResultParserTests
{
    private const string SuccessfulDryRunReport = """
        # CodeEditor Report

        **Status:** SUCCESS — preview validated. Dry run only. No files were written.

        Request id: matrix-truss-001
        Mode: dry run (preview)
        Files written: NO. Dry run only. No files were written.

        ## Operations

        | # | Id | Kind | Status | Target(s) | Notes |
        |---|---|---|---|---|---|
        | 1 | op-1 | replace-csharp-body | Staged | src/Foo.cs | - |

        ## Changed files
        - src/Foo.cs
        - src/Bar.cs

        ## Skipped files
        (none)

        ## Next action
        - Safe to apply: yes
        - Stop and inspect: no
        - Run apply-preview (or ai-apply) to apply this plan, then run test, then commit + push.
        """;

    private const string PartialFailureReport = """
        # CodeEditor Report

        **Status:** PARTIAL SUCCESS — 1 operation(s) staged/applied, 1 failed. Useful output is still included below.

        Request id: matrix-spring-007
        Mode: dry run (preview)
        Files written: NO. Dry run only. No files were written.

        ## Operations

        | # | Id | Kind | Status | Target(s) | Notes |
        |---|---|---|---|---|---|
        | 1 | op-1 | replace-csharp-body | Staged | src/Foo.cs | - |
        | 2 | op-2 | create-file | Failed | tests/SpringTests.cs | File already exists. |

        ## Changed files
        - src/Foo.cs

        ## Failed operations

        ### op-2 (create-file)
        - Error code: FILE_ALREADY_EXISTS
        - Message: File already exists.
        - Suggested fix: Use insert-member to add to the existing file, or a safe upsert/create-file-if-missing operation instead of create-file.

        ## Next action
        - Safe to apply: no — fix failed operations first
        - Stop and inspect: no
        - Fix the failed operations listed above (see suggested fixes), then re-run only those operations. Do not re-run the whole plan if writes already occurred.
        """;

    [Fact]
    public void LooksLikeCodeEditorMarkdown_RecognizesCodeEditorReportHeading()
    {
        CodeEditorMarkdownResultParser.LooksLikeCodeEditorMarkdown(SuccessfulDryRunReport).Should().BeTrue();
        CodeEditorMarkdownResultParser.LooksLikeCodeEditorMarkdown("just some random text").Should().BeFalse();
        CodeEditorMarkdownResultParser.LooksLikeCodeEditorMarkdown(null).Should().BeFalse();
    }

    [Fact]
    public void Parse_SuccessfulDryRun_ExtractsStatusSafeToApplyRequestIdAndChangedFiles()
    {
        var summary = CodeEditorMarkdownResultParser.Parse(SuccessfulDryRunReport);

        summary.Success.Should().BeTrue();
        summary.SafeToApply.Should().BeTrue();
        summary.FilesWritten.Should().BeFalse();
        summary.RequestId.Should().Be("matrix-truss-001");
        summary.ChangedFiles.Should().BeEquivalentTo(["src/Foo.cs", "src/Bar.cs"]);
        summary.FailedOperations.Should().BeEmpty();
    }

    [Fact]
    public void Parse_PartialFailure_ExtractsFailedOperationsAndSafeToApplyNo()
    {
        var summary = CodeEditorMarkdownResultParser.Parse(PartialFailureReport);

        summary.Success.Should().BeFalse();
        summary.SafeToApply.Should().BeFalse();
        summary.RequestId.Should().Be("matrix-spring-007");
        summary.ChangedFiles.Should().BeEquivalentTo(["src/Foo.cs"]);
        summary.FailedOperations.Should().ContainSingle(id => id.Contains("op-2", StringComparison.Ordinal));
    }

    [Fact]
    public void RequestIdExtractor_FindsRequestId_InMarkdownReport()
    {
        // The Workbench must not require JSON output to detect a request id for apply-preview.
        var requestId = RequestIdExtractor.TryExtract(SuccessfulDryRunReport);

        requestId.Should().Be("matrix-truss-001");
    }
}
