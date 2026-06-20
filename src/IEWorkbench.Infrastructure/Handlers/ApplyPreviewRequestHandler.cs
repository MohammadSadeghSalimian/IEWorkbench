using IEWorkbench.Core.Interfaces;
using IEWorkbench.Core.Models;
using IEWorkbench.Core.Requests;
using Mediator;

namespace IEWorkbench.Infrastructure.Handlers;

public sealed class ApplyPreviewRequestHandler(IProcessRunner processRunner, ICommandHistoryStore historyStore)
    : IRequestHandler<ApplyPreviewRequest, ToolCommandResult>
{
    public async ValueTask<ToolCommandResult> Handle(ApplyPreviewRequest request, CancellationToken cancellationToken)
    {
        var result = await processRunner.RunAsync(request.Command, cancellationToken);
        HistoryHelper.Add(historyStore, request.Command, result);
        return result;
    }
}
