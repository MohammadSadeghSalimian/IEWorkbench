using IEWorkbench.Core.Interfaces;
using IEWorkbench.Core.Models;
using IEWorkbench.Core.Services;

namespace IEWorkbench.Infrastructure.Handlers;

internal static class HistoryHelper
{
    public static void Add(ICommandHistoryStore historyStore, ToolCommandRequest request, ToolCommandResult result)
    {
        historyStore.Add(new CommandHistoryEntry(
            Result: result,
            ExecutablePath: request.ExecutablePath,
            Arguments: request.Arguments,
            RequestId: RequestIdExtractor.TryExtract(result.StandardOutput, result.StandardInput)));
    }
}
