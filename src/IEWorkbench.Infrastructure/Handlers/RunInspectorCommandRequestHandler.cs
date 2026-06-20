using IEWorkbench.Core.Interfaces;
using IEWorkbench.Core.Models;
using IEWorkbench.Core.Requests;
using Mediator;

namespace IEWorkbench.Infrastructure.Handlers;

public sealed class RunInspectorCommandRequestHandler(IProcessRunner processRunner, ICommandHistoryStore historyStore)
    : IRequestHandler<RunInspectorCommandRequest, ToolCommandResult>
{
    public async ValueTask<ToolCommandResult> Handle(RunInspectorCommandRequest request, CancellationToken cancellationToken)
    {
        var result = await processRunner.RunAsync(request.Command, cancellationToken);
        HistoryHelper.Add(historyStore, request.Command, result);
        return result;
    }
}
