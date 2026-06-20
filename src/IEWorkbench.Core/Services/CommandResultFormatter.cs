using System.Text;
using IEWorkbench.Core.Models;

namespace IEWorkbench.Core.Services;

public static class CommandResultFormatter
{
    public static string Format(ToolCommandResult result)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"Tool: {result.ToolName}");
        builder.AppendLine($"CommandLine: {result.CommandLine}");
        builder.AppendLine($"WorkingDirectory: {result.WorkingDirectory}");
        builder.AppendLine($"StartedAt: {result.StartedAt:O}");
        builder.AppendLine($"FinishedAt: {result.FinishedAt:O}");
        builder.AppendLine($"Duration: {result.Duration}");
        builder.AppendLine($"ExitCode: {result.ExitCode}");
        builder.AppendLine();
        builder.AppendLine("STDIN:");
        builder.AppendLine(result.StandardInput ?? string.Empty);
        builder.AppendLine();
        builder.AppendLine("STDOUT:");
        builder.AppendLine(result.StandardOutput);
        builder.AppendLine();
        builder.AppendLine("STDERR:");
        builder.AppendLine(result.StandardError);
        return builder.ToString().TrimEnd();
    }
}
