using IEWorkbench.Core.Interfaces;
using IEWorkbench.Core.Models;
using IEWorkbench.Core.Requests;
using IEWorkbench.Core.Services;
using Mediator;

namespace IEWorkbench.Infrastructure.Handlers;

public sealed class CheckToolVersionRequestHandler(IProcessRunner processRunner, ICommandHistoryStore historyStore)
    : IRequestHandler<CheckToolVersionRequest, ToolVersionInfo>
{
    public async ValueTask<ToolVersionInfo> Handle(CheckToolVersionRequest request, CancellationToken cancellationToken)
    {
        var result = await processRunner.RunAsync(request.Command, cancellationToken);
        HistoryHelper.Add(historyStore, request.Command, result);
        return ToolVersionParser.Parse(result.StandardOutput);
    }
}
