using IEWorkbench.Core.Interfaces;
using IEWorkbench.Core.Models;
using System.IO;
using Forms = System.Windows.Forms;

namespace IEWorkbench.Infrastructure.Services;

public sealed class WpfFileDialogService : IFileDialogService
{
    public Task<string?> PickFileAsync(FilePickerRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = request.Title,
            CheckFileExists = true,
            Multiselect = false,
            Filter = BuildFilter(request.Filters)
        };

        var initialDirectory = ResolveInitialDirectory(request.InitialDirectory);
        if (!string.IsNullOrWhiteSpace(initialDirectory))
        {
            dialog.InitialDirectory = initialDirectory;
        }

        var selectedPath = dialog.ShowDialog() == true
            ? dialog.FileName
            : null;

        return Task.FromResult(selectedPath);
    }

    public Task<string?> PickFolderAsync(FolderPickerRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var dialog = new Forms.FolderBrowserDialog
        {
            Description = request.Title,
            UseDescriptionForTitle = true,
            SelectedPath = ResolveInitialDirectory(request.InitialDirectory) ?? string.Empty,
            ShowNewFolderButton = true
        };

        var selectedPath = dialog.ShowDialog() == Forms.DialogResult.OK
            ? dialog.SelectedPath
            : null;

        return Task.FromResult(selectedPath);
    }

    private static string BuildFilter(IReadOnlyList<FilePickerFilter> filters)
    {
        if (filters.Count == 0)
        {
            return "All files (*.*)|*.*";
        }

        return string.Join("|", filters.Select(filter => $"{filter.Name} ({filter.Pattern})|{filter.Pattern}"));
    }

    private static string? ResolveInitialDirectory(string? initialDirectory)
    {
        if (string.IsNullOrWhiteSpace(initialDirectory))
        {
            return null;
        }

        if (Directory.Exists(initialDirectory))
        {
            return initialDirectory;
        }

        var directory = Path.GetDirectoryName(initialDirectory);
        return Directory.Exists(directory) ? directory : null;
    }
}
