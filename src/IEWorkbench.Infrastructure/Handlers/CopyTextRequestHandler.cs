using IEWorkbench.Core.Interfaces;
using IEWorkbench.Core.Requests;
using Mediator;

namespace IEWorkbench.Infrastructure.Handlers;

public sealed class CopyTextRequestHandler(IClipboardService clipboardService) : IRequestHandler<CopyTextRequest>
{
    public async ValueTask<Unit> Handle(CopyTextRequest request, CancellationToken cancellationToken)
    {
        await clipboardService.CopyAsync(request.Text, cancellationToken);
        return Unit.Value;
    }
}
