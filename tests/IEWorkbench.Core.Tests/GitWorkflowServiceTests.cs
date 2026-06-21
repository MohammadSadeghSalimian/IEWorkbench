using FluentAssertions;
using IEWorkbench.Core.Interfaces;
using IEWorkbench.Core.Models;
using IEWorkbench.Core.Services;

namespace IEWorkbench.Core.Tests;

public sealed class GitWorkflowServiceTests
{
    private const string RepoRoot = @"C:\Repos\MatrixAnalysis";

    [Fact]
    public async Task RunAsync_Commit_EmptyMessage_IsRejectedWithoutRunningAnyGitCommand()
    {
        var runner = new FakeProcessRunner();
        var service = new GitWorkflowService(runner);

        var result = await service.RunAsync(RepoRoot, GitWorkflowMode.Commit, "   ");

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Commit message is required.");
        result.Steps.Should().BeEmpty();
        runner.Invocations.Should().BeEmpty();
    }

    [Fact]
    public async Task RunAsync_Commit_NoChanges_DoesNotRunAddOrCommit()
    {
        var runner = new FakeProcessRunner();
        runner.Enqueue("status --short --branch", ExitCode: 0, StandardOutput: "## main...origin/main\n");
        var service = new GitWorkflowService(runner);

        var result = await service.RunAsync(RepoRoot, GitWorkflowMode.Commit, "fix bug");

        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("No changes to commit.");
        result.ChangedFiles.Should().BeEmpty();
        runner.Invocations.Should().ContainSingle();
        runner.Invocations.Should().NotContain(args => args.StartsWith("add", StringComparison.Ordinal));
        runner.Invocations.Should().NotContain(args => args.StartsWith("commit", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RunAsync_Commit_WithChanges_GeneratesExpectedCommandSequence()
    {
        var runner = new FakeProcessRunner();
        runner.Enqueue("status --short --branch", ExitCode: 0, StandardOutput: "## main...origin/main\n M src/Foo.cs\n?? New.cs\n");
        runner.Enqueue("add .", ExitCode: 0, StandardOutput: string.Empty);
        runner.Enqueue("commit -m \"fix bug\"", ExitCode: 0, StandardOutput: "[main abc1234] fix bug\n 1 file changed");
        runner.Enqueue("rev-parse --short HEAD", ExitCode: 0, StandardOutput: "abc1234\n");
        var service = new GitWorkflowService(runner);

        var result = await service.RunAsync(RepoRoot, GitWorkflowMode.Commit, "fix bug");

        result.Success.Should().BeTrue();
        result.Branch.Should().Be("main");
        result.ChangedFiles.Should().BeEquivalentTo(["src/Foo.cs", "New.cs"]);
        result.CommitMessage.Should().Be("fix bug");
        result.CommitHash.Should().Be("abc1234");
        result.PushAttempted.Should().BeFalse();

        runner.Invocations.Should().Equal(
            "status --short --branch",
            "add .",
            "commit -m \"fix bug\"",
            "rev-parse --short HEAD");
    }

    [Fact]
    public async Task RunAsync_CommitAndPush_CommitFails_StopsBeforePush()
    {
        var runner = new FakeProcessRunner();
        runner.Enqueue("status --short --branch", ExitCode: 0, StandardOutput: "## main...origin/main\n M src/Foo.cs\n");
        runner.Enqueue("add .", ExitCode: 0, StandardOutput: string.Empty);
        runner.Enqueue("commit -m \"fix bug\"", ExitCode: 1, StandardError: "nothing to commit, working tree clean");
        var service = new GitWorkflowService(runner);

        var result = await service.RunAsync(RepoRoot, GitWorkflowMode.CommitAndPush, "fix bug");

        result.Success.Should().BeFalse();
        result.PushAttempted.Should().BeFalse();
        result.PushSucceeded.Should().BeNull();
        result.ErrorMessage.Should().Be("nothing to commit, working tree clean");
        runner.Invocations.Should().NotContain("push");
        runner.Invocations.Should().Equal("status --short --branch", "add .", "commit -m \"fix bug\"");
    }

    [Fact]
    public async Task RunAsync_CommitAndPush_AllStepsSucceed_PushesAfterCommit()
    {
        var runner = new FakeProcessRunner();
        runner.Enqueue("status --short --branch", ExitCode: 0, StandardOutput: "## main...origin/main\n M src/Foo.cs\n");
        runner.Enqueue("add .", ExitCode: 0, StandardOutput: string.Empty);
        runner.Enqueue("commit -m \"fix bug\"", ExitCode: 0, StandardOutput: "[main abc1234] fix bug");
        runner.Enqueue("rev-parse --short HEAD", ExitCode: 0, StandardOutput: "abc1234\n");
        runner.Enqueue("push", ExitCode: 0, StandardOutput: "Everything up-to-date");
        var service = new GitWorkflowService(runner);

        var result = await service.RunAsync(RepoRoot, GitWorkflowMode.CommitAndPush, "fix bug");

        result.Success.Should().BeTrue();
        result.PushAttempted.Should().BeTrue();
        result.PushSucceeded.Should().BeTrue();
        result.CommitHash.Should().Be("abc1234");
    }

    [Fact]
    public async Task RunAsync_Status_ParsesBranchAndChangedFiles()
    {
        var runner = new FakeProcessRunner();
        runner.Enqueue("status --short --branch", ExitCode: 0, StandardOutput: "## feature/x...origin/feature/x [ahead 1]\n M a.cs\n D b.cs\n");
        var service = new GitWorkflowService(runner);

        var result = await service.RunAsync(RepoRoot, GitWorkflowMode.Status, null);

        result.Success.Should().BeTrue();
        result.Branch.Should().Be("feature/x");
        result.ChangedFiles.Should().BeEquivalentTo(["a.cs", "b.cs"]);
        result.PushAttempted.Should().BeFalse();
    }

    [Fact]
    public async Task RunAsync_Push_Failure_ReportsErrorAndDoesNotThrow()
    {
        var runner = new FakeProcessRunner();
        runner.Enqueue("push", ExitCode: 1, StandardError: "rejected (non-fast-forward)");
        var service = new GitWorkflowService(runner);

        var result = await service.RunAsync(RepoRoot, GitWorkflowMode.Push, null);

        result.Success.Should().BeFalse();
        result.PushAttempted.Should().BeTrue();
        result.PushSucceeded.Should().BeFalse();
        result.ErrorMessage.Should().Be("rejected (non-fast-forward)");
    }

    [Fact]
    public void Render_CommitAndPushSuccess_ContainsBranchFilesHashAndPushResult()
    {
        var result = new GitWorkflowResult(
            GitWorkflowMode.CommitAndPush,
            Success: true,
            Branch: "main",
            ChangedFiles: ["src/Foo.cs"],
            CommitMessage: "fix bug",
            CommitHash: "abc1234",
            PushAttempted: true,
            PushSucceeded: true,
            Steps: [],
            ErrorMessage: null);

        var markdown = GitWorkflowReportRenderer.Render(result);

        markdown.Should().Contain("Branch: main");
        markdown.Should().Contain("src/Foo.cs");
        markdown.Should().Contain("Commit message: fix bug");
        markdown.Should().Contain("Commit hash: abc1234");
        markdown.Should().Contain("Push: SUCCESS");
    }

    private sealed class FakeProcessRunner : IProcessRunner
    {
        private readonly Queue<(string Arguments, ToolCommandResult Result)> _queue = new();
        public List<string> Invocations { get; } = [];

        public void Enqueue(string arguments, int ExitCode, string StandardOutput = "", string StandardError = "")
        {
            _queue.Enqueue((arguments, new ToolCommandResult(
                ToolName: "Git",
                CommandLine: $"git {arguments}",
                WorkingDirectory: RepoRoot,
                ExitCode: ExitCode,
                Duration: TimeSpan.Zero,
                StandardOutput: StandardOutput,
                StandardError: StandardError,
                StandardInput: null,
                StartedAt: DateTimeOffset.Now,
                FinishedAt: DateTimeOffset.Now)));
        }

        public Task<ToolCommandResult> RunAsync(ToolCommandRequest request, CancellationToken cancellationToken = default)
        {
            Invocations.Add(request.Arguments);
            if (_queue.Count == 0)
            {
                throw new InvalidOperationException($"Unexpected git invocation: {request.Arguments}");
            }

            var (expectedArguments, result) = _queue.Dequeue();
            expectedArguments.Should().Be(request.Arguments, "git steps must run in the expected order with the expected arguments");
            return Task.FromResult(result);
        }
    }
}
