namespace IEWorkbench.Core.Models;

public sealed record FilePickerRequest(
    string Title,
    string? InitialDirectory,
    IReadOnlyList<FilePickerFilter> Filters);
