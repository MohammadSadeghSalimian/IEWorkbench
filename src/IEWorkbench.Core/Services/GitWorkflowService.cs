using IEWorkbench.Core.Interfaces;
using IEWorkbench.Core.Models;

namespace IEWorkbench.Core.Services;

/// <summary>
/// Orchestrates git status/add/commit/push as a sequence of IProcessRunner calls, stopping at the
/// first failed step and applying the safety rules: never commit with an empty message, never
/// commit when there are no changes, never push after a failed commit.
/// </summary>
public sealed class GitWorkflowService(IProcessRunner processRunner)
{
    private const string GitExecutable = "git";

    public async Task<GitWorkflowResult> RunAsync(
        string repositoryRoot,
        GitWorkflowMode mode,
        string? commitMessage,
        CancellationToken cancellationToken = default)
    {
        var steps = new List<GitCommandStepResult>();

        if (mode == GitWorkflowMode.Status)
        {
            var status = await RunStepAsync(repositoryRoot, "status --short --branch", "git status", cancellationToken);
            steps.Add(status);
            var (branch, files) = ParseStatus(status.StandardOutput);
            return new GitWorkflowResult(
                mode, status.Success, branch, files, null, null, false, null, steps,
                status.Success ? null : FirstNonEmpty(status.StandardError, status.StandardOutput));
        }

        if (mode == GitWorkflowMode.Push)
        {
            var push = await RunStepAsync(repositoryRoot, "push", "git push", cancellationToken);
            steps.Add(push);
            return new GitWorkflowResult(
                mode, push.Success, null, [], null, null, true, push.Success, steps,
                push.Success ? null : FirstNonEmpty(push.StandardError, push.StandardOutput));
        }

        // Commit or CommitAndPush: both require a non-empty message and actual changes.
        if (string.IsNullOrWhiteSpace(commitMessage))
        {
            return new GitWorkflowResult(mode, false, null, [], null, null, false, null, steps,
                "Commit message is required.");
        }

        var statusStep = await RunStepAsync(repositoryRoot, "status --short --branch", "git status", cancellationToken);
        steps.Add(statusStep);
        if (!statusStep.Success)
        {
            return new GitWorkflowResult(mode, false, null, [], commitMessage, null, false, null, steps,
                FirstNonEmpty(statusStep.StandardError, statusStep.StandardOutput));
        }

        var (branchName, changedFiles) = ParseStatus(statusStep.StandardOutput);
        if (changedFiles.Count == 0)
        {
            return new GitWorkflowResult(mode, false, branchName, changedFiles, commitMessage, null, false, null, steps,
                "No changes to commit.");
        }

        var addStep = await RunStepAsync(repositoryRoot, "add .", "git add .", cancellationToken);
        steps.Add(addStep);
        if (!addStep.Success)
        {
            return new GitWorkflowResult(mode, false, branchName, changedFiles, commitMessage, null, false, null, steps,
                FirstNonEmpty(addStep.StandardError, addStep.StandardOutput));
        }

        var commitStep = await RunStepAsync(repositoryRoot, $"commit -m {EscapeArgument(commitMessage)}", "git commit", cancellationToken);
        steps.Add(commitStep);
        if (!commitStep.Success)
        {
            // Commit failed: stop here. Never push after a failed commit.
            return new GitWorkflowResult(mode, false, branchName, changedFiles, commitMessage, null, false, null, steps,
                FirstNonEmpty(commitStep.StandardError, commitStep.StandardOutput));
        }

        var hashStep = await RunStepAsync(repositoryRoot, "rev-parse --short HEAD", "git rev-parse", cancellationToken);
        steps.Add(hashStep);
        var commitHash = hashStep.Success ? hashStep.StandardOutput.Trim() : null;

        if (mode == GitWorkflowMode.Commit)
        {
            return new GitWorkflowResult(mode, true, branchName, changedFiles, commitMessage, commitHash, false, null, steps, null);
        }

        // CommitAndPush
        var pushStep = await RunStepAsync(repositoryRoot, "push", "git push", cancellationToken);
        steps.Add(pushStep);
        return new GitWorkflowResult(
            mode, pushStep.Success, branchName, changedFiles, commitMessage, commitHash, true, pushStep.Success, steps,
            pushStep.Success ? null : FirstNonEmpty(pushStep.StandardError, pushStep.StandardOutput));
    }

    private async Task<GitCommandStepResult> RunStepAsync(
        string repositoryRoot, string arguments, string description, CancellationToken cancellationToken)
    {
        var request = new ToolCommandRequest("Git", GitExecutable, arguments, repositoryRoot, null);
        var result = await processRunner.RunAsync(request, cancellationToken);
        return new GitCommandStepResult(
            description,
            $"git {arguments}",
            result.ExitCode,
            result.StandardOutput,
            result.StandardError,
            result.ExitCode == 0);
    }

    private static (string? Branch, List<string> ChangedFiles) ParseStatus(string output)
    {
        string? branch = null;
        var files = new List<string>();

        foreach (var rawLine in output.Split('\n'))
        {
            var line = rawLine.TrimEnd('\r');
            if (line.Length == 0)
                continue;

            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                var branchSegment = line[3..];
                var ellipsisIndex = branchSegment.IndexOf("...", StringComparison.Ordinal);
                var bracketIndex = branchSegment.IndexOf(" [", StringComparison.Ordinal);
                var end = ellipsisIndex >= 0
                    ? ellipsisIndex
                    : bracketIndex >= 0 ? bracketIndex : branchSegment.Length;
                branch = branchSegment[..end];
            }
            else if (line.Length > 3)
            {
                files.Add(line[3..].Trim());
            }
        }

        return (branch, files);
    }

    private static string EscapeArgument(string value)
    {
        return "\"" + value.Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
    }

    private static string? FirstNonEmpty(string? primary, string? fallback)
    {
        if (!string.IsNullOrWhiteSpace(primary))
            return primary;
        return string.IsNullOrWhiteSpace(fallback) ? null : fallback;
    }
}
