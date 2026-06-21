using System.Text;
using IEWorkbench.Core.Models;

namespace IEWorkbench.Core.Services;

public static class GitWorkflowReportRenderer
{
    public static string Render(GitWorkflowResult result)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Git Report");
        builder.AppendLine();
        builder.AppendLine($"**Status:** {(result.Success ? "SUCCESS" : "FAILED")}");
        builder.AppendLine();
        builder.AppendLine($"Mode: {result.Mode}");
        if (!string.IsNullOrWhiteSpace(result.Branch))
        {
            builder.AppendLine($"Branch: {result.Branch}");
        }

        builder.AppendLine($"Changed files: {result.ChangedFiles.Count}");
        if (result.ChangedFiles.Count == 0)
        {
            builder.AppendLine("(none)");
        }
        else
        {
            foreach (var file in result.ChangedFiles)
            {
                builder.AppendLine($"- {file}");
            }
        }

        builder.AppendLine();
        if (!string.IsNullOrWhiteSpace(result.CommitMessage))
        {
            builder.AppendLine($"Commit message: {result.CommitMessage}");
        }

        if (!string.IsNullOrWhiteSpace(result.CommitHash))
        {
            builder.AppendLine($"Commit hash: {result.CommitHash}");
        }

        if (result.PushAttempted)
        {
            builder.AppendLine($"Push: {(result.PushSucceeded == true ? "SUCCESS" : "FAILED")}");
        }

        if (!result.Success && !string.IsNullOrWhiteSpace(result.ErrorMessage))
        {
            builder.AppendLine();
            builder.AppendLine($"Error: {result.ErrorMessage}");
        }

        if (result.Steps.Count > 0)
        {
            builder.AppendLine();
            builder.AppendLine("## Steps");
            foreach (var step in result.Steps)
            {
                builder.AppendLine($"- {step.Description}: {(step.Success ? "ok" : "FAILED")} (exit {step.ExitCode})");
            }
        }

        return builder.ToString().TrimEnd().Replace("\r\n", "\n", StringComparison.Ordinal);
    }
}
