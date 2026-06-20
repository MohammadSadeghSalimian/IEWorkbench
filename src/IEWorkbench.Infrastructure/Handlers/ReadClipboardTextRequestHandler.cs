using IEWorkbench.Core.Interfaces;
using IEWorkbench.Core.Requests;
using Mediator;

namespace IEWorkbench.Infrastructure.Handlers;

public sealed class ReadClipboardTextRequestHandler(IClipboardService clipboardService) : IRequestHandler<ReadClipboardTextRequest, string>
{
    public async ValueTask<string> Handle(ReadClipboardTextRequest request, CancellationToken cancellationToken)
    {
        return await clipboardService.ReadAsync(cancellationToken);
    }
}
