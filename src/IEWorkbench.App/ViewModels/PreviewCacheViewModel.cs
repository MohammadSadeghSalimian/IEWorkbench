using System.Collections.ObjectModel;
using System.Diagnostics;
using IEWorkbench.Core.Models;
using IEWorkbench.Core.Requests;
using IEWorkbench.Core.Services;
using Mediator;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using System.Reactive.Linq;
using RxUnit = System.Reactive.Unit;

namespace IEWorkbench.App.ViewModels;

public partial class PreviewCacheViewModel : ReactiveObject
{
    private readonly IMediator _mediator;
    private readonly ToolCommandRequestFactory _requestFactory;
    private readonly ObservableCollection<PreviewCacheEntry> _entries = [];

    public PreviewCacheViewModel(WorkspaceState workspace, IMediator mediator, ToolCommandRequestFactory requestFactory)
    {
        Workspace = workspace;
        _mediator = mediator;
        _requestFactory = requestFactory;
        Entries = new ReadOnlyObservableCollection<PreviewCacheEntry>(_entries);

        var canLoadPreviewCache = this.WhenAnyValue(
                viewModel => viewModel.Workspace.RepoRoot,
                viewModel => viewModel.Workspace.CodeEditorExecutablePath,
                (repoRoot, executablePath) =>
                    !string.IsNullOrWhiteSpace(repoRoot) && !string.IsNullOrWhiteSpace(executablePath))
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canUseSelectedPreview = this.WhenAnyValue(
                viewModel => viewModel.SelectedEntry,
                viewModel => viewModel.SelectedRequestId,
                (selectedEntry, selectedRequestId) =>
                    selectedEntry is not null || !string.IsNullOrWhiteSpace(selectedRequestId))
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canCopySelectedCachePath = this.WhenAnyValue(viewModel => viewModel.SelectedEntry)
            .Select(entry => !string.IsNullOrWhiteSpace(entry?.CachePath))
            .ObserveOn(RxSchedulers.MainThreadScheduler);

        LoadPreviewCacheCommand = ReactiveCommand.CreateFromTask(
            LoadPreviewCacheAsync,
            canLoadPreviewCache,
            outputScheduler: RxSchedulers.MainThreadScheduler);
        ApplySelectedPreviewCommand = ReactiveCommand.CreateFromTask(
            ApplySelectedPreviewAsync,
            canUseSelectedPreview,
            outputScheduler: RxSchedulers.MainThreadScheduler);
        ClearSelectedPreviewCommand = ReactiveCommand.CreateFromTask(
            ClearSelectedPreviewAsync,
            canUseSelectedPreview,
            outputScheduler: RxSchedulers.MainThreadScheduler);
        ClearAllPreviewsCommand = ReactiveCommand.CreateFromTask(
            ClearAllPreviewsAsync,
            canLoadPreviewCache,
            outputScheduler: RxSchedulers.MainThreadScheduler);
        CopySelectedRequestIdCommand = ReactiveCommand.CreateFromTask(
            () => CopyAsync(SelectedEntry?.RequestId ?? SelectedRequestId),
            canUseSelectedPreview,
            outputScheduler: RxSchedulers.MainThreadScheduler);
        CopySelectedCachePathCommand = ReactiveCommand.CreateFromTask(
            () => CopyAsync(SelectedEntry?.CachePath ?? string.Empty),
            canCopySelectedCachePath,
            outputScheduler: RxSchedulers.MainThreadScheduler);

        LoadPreviewCacheCommand.ThrownExceptions
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(LogCommandError);
        ApplySelectedPreviewCommand.ThrownExceptions
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(LogCommandError);
        ClearSelectedPreviewCommand.ThrownExceptions
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(LogCommandError);
        ClearAllPreviewsCommand.ThrownExceptions
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(LogCommandError);
        CopySelectedRequestIdCommand.ThrownExceptions
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(LogCommandError);
        CopySelectedCachePathCommand.ThrownExceptions
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(LogCommandError);
        this.WhenAnyValue(viewModel => viewModel.SelectedEntry)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Where(entry => entry is not null)
            .Subscribe(entry => SelectedRequestId = entry!.RequestId);
    }

    public WorkspaceState Workspace { get; }

    public ReadOnlyObservableCollection<PreviewCacheEntry> Entries { get; }

    [Reactive] public partial PreviewCacheEntry? SelectedEntry { get; set; }
    [Reactive] public partial string SelectedRequestId { get; set; } = string.Empty;

    public ReactiveCommand<RxUnit, RxUnit> LoadPreviewCacheCommand { get; }

    public ReactiveCommand<RxUnit, RxUnit> ApplySelectedPreviewCommand { get; }

    public ReactiveCommand<RxUnit, RxUnit> ClearSelectedPreviewCommand { get; }

    public ReactiveCommand<RxUnit, RxUnit> ClearAllPreviewsCommand { get; }

    public ReactiveCommand<RxUnit, RxUnit> CopySelectedRequestIdCommand { get; }

    public ReactiveCommand<RxUnit, RxUnit> CopySelectedCachePathCommand { get; }

    private async Task LoadPreviewCacheAsync()
    {
        var request = _requestFactory.CreatePreviewCacheListRequest(ToSettings());
        var results = await _mediator.Send(new LoadPreviewCacheRequest(request));
        _entries.Clear();
        foreach (var entry in results)
        {
            _entries.Add(entry);
        }
    }

    private async Task ApplySelectedPreviewAsync()
    {
        var requestId = ResolveRequestId();
        if (string.IsNullOrWhiteSpace(requestId))
        {
            return;
        }

        var request = _requestFactory.CreateCodeEditorApplyPreviewRequest(ToSettings(), requestId);
        await _mediator.Send(new ApplyPreviewRequest(request));
    }

    private async Task ClearSelectedPreviewAsync()
    {
        var requestId = ResolveRequestId();
        if (string.IsNullOrWhiteSpace(requestId))
        {
            return;
        }

        var request = _requestFactory.CreatePreviewCacheClearRequest(ToSettings(), requestId, clearAll: false);
        await _mediator.Send(new ClearPreviewCacheRequest(request));
        await LoadPreviewCacheAsync();
    }

    private async Task ClearAllPreviewsAsync()
    {
        var request = _requestFactory.CreatePreviewCacheClearRequest(ToSettings(), null, clearAll: true);
        await _mediator.Send(new ClearPreviewCacheRequest(request));
        await LoadPreviewCacheAsync();
    }

    private async Task CopyAsync(string text)
    {
        await _mediator.Send(new CopyTextRequest(text));
    }

    private CommandWorkspaceSettings ToSettings()
    {
        return new CommandWorkspaceSettings(
            Workspace.RepoRoot,
            Workspace.SolutionPath,
            Workspace.InspectorExecutablePath,
            Workspace.CodeEditorExecutablePath,
            Workspace.DotNetExecutablePath);
    }

    private string ResolveRequestId()
    {
        return SelectedEntry?.RequestId ?? SelectedRequestId;
    }

    private static void LogCommandError(Exception exception)
    {
        Trace.TraceError(exception.ToString());
    }
}
