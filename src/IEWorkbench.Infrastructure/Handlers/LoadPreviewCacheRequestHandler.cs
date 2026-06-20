using IEWorkbench.Core.Interfaces;
using IEWorkbench.Core.Models;
using IEWorkbench.Core.Requests;
using IEWorkbench.Core.Services;
using Mediator;

namespace IEWorkbench.Infrastructure.Handlers;

public sealed class LoadPreviewCacheRequestHandler(IProcessRunner processRunner, ICommandHistoryStore historyStore)
    : IRequestHandler<LoadPreviewCacheRequest, IReadOnlyList<PreviewCacheEntry>>
{
    public async ValueTask<IReadOnlyList<PreviewCacheEntry>> Handle(LoadPreviewCacheRequest request, CancellationToken cancellationToken)
    {
        var result = await processRunner.RunAsync(request.Command, cancellationToken);
        HistoryHelper.Add(historyStore, request.Command, result);
        return PreviewCacheParser.Parse(result.StandardOutput);
    }
}
