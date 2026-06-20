using IEWorkbench.Core.Interfaces;
using IEWorkbench.Core.Models;
using IEWorkbench.Core.Requests;
using Mediator;

namespace IEWorkbench.Infrastructure.Handlers;

public sealed class RunCodeEditorCommandRequestHandler(IProcessRunner processRunner, ICommandHistoryStore historyStore)
    : IRequestHandler<RunCodeEditorCommandRequest, ToolCommandResult>
{
    public async ValueTask<ToolCommandResult> Handle(RunCodeEditorCommandRequest request, CancellationToken cancellationToken)
    {
        var result = await processRunner.RunAsync(request.Command, cancellationToken);
        HistoryHelper.Add(historyStore, request.Command, result);
        return result;
    }
}
