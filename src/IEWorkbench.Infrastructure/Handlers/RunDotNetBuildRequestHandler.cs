using IEWorkbench.Core.Interfaces;
using IEWorkbench.Core.Models;
using IEWorkbench.Core.Requests;
using Mediator;

namespace IEWorkbench.Infrastructure.Handlers;

public sealed class RunDotNetBuildRequestHandler(IProcessRunner processRunner, ICommandHistoryStore historyStore)
    : IRequestHandler<RunDotNetBuildRequest, ToolCommandResult>
{
    public async ValueTask<ToolCommandResult> Handle(RunDotNetBuildRequest request, CancellationToken cancellationToken)
    {
        var result = await processRunner.RunAsync(request.Command, cancellationToken);
        HistoryHelper.Add(historyStore, request.Command, result);
        return result;
    }
}
