using IEWorkbench.Core.Models;

namespace IEWorkbench.Core.Interfaces;

public interface IFileDialogService
{
    Task<string?> PickFileAsync(FilePickerRequest request, CancellationToken cancellationToken = default);

    Task<string?> PickFolderAsync(FolderPickerRequest request, CancellationToken cancellationToken = default);
}
