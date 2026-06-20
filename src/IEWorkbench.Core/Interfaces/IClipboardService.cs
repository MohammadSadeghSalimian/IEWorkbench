namespace IEWorkbench.Core.Interfaces;

public interface IClipboardService
{
    Task CopyAsync(string text, CancellationToken cancellationToken = default);

    Task<string> ReadAsync(CancellationToken cancellationToken = default);
}
