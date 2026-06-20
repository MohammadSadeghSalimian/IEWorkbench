using System.Diagnostics;
using System.Text;
using IEWorkbench.Core.Interfaces;
using IEWorkbench.Core.Models;

namespace IEWorkbench.Infrastructure.Services;

public sealed class ProcessRunner : IProcessRunner
{
    public async Task<ToolCommandResult> RunAsync(ToolCommandRequest request, CancellationToken cancellationToken = default)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = request.ExecutablePath,
            Arguments = request.Arguments,
            WorkingDirectory = request.WorkingDirectory,
            RedirectStandardInput = request.StandardInput is not null,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        using var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        var startedAt = DateTimeOffset.Now;
        process.Start();

        if (request.StandardInput is not null)
        {
            await process.StandardInput.WriteAsync(request.StandardInput.AsMemory(), cancellationToken);
            await process.StandardInput.FlushAsync(cancellationToken);
            process.StandardInput.Close();
        }

        var stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        var standardOutput = await stdoutTask;
        var standardError = await stderrTask;
        var finishedAt = DateTimeOffset.Now;

        return new ToolCommandResult(
            ToolName: request.ToolName,
            CommandLine: BuildCommandLine(request),
            WorkingDirectory: request.WorkingDirectory,
            ExitCode: process.ExitCode,
            Duration: finishedAt - startedAt,
            StandardOutput: standardOutput,
            StandardError: standardError,
            StandardInput: request.StandardInput,
            StartedAt: startedAt,
            FinishedAt: finishedAt);
    }

    private static string BuildCommandLine(ToolCommandRequest request)
    {
        return $"\"{request.ExecutablePath}\" {request.Arguments}".Trim();
    }
}
