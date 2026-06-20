using IEWorkbench.Core.Interfaces;

namespace IEWorkbench.Infrastructure.Services;

public sealed class WpfClipboardService : IClipboardService
{
    public async Task CopyAsync(string text, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            System.Windows.Clipboard.SetText(text ?? string.Empty);
            return;
        }

        await dispatcher.InvokeAsync(
            () => System.Windows.Clipboard.SetText(text ?? string.Empty),
            System.Windows.Threading.DispatcherPriority.Normal,
            cancellationToken);
    }

    public async Task<string> ReadAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            return System.Windows.Clipboard.ContainsText()
                ? System.Windows.Clipboard.GetText()
                : string.Empty;
        }

        return await dispatcher.InvokeAsync(
            () => System.Windows.Clipboard.ContainsText() ? System.Windows.Clipboard.GetText() : string.Empty,
            System.Windows.Threading.DispatcherPriority.Normal,
            cancellationToken);
    }
}
