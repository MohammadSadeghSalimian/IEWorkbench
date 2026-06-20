using System.Collections.ObjectModel;
using System.Diagnostics;
using IEWorkbench.Core.Interfaces;
using IEWorkbench.Core.Models;
using IEWorkbench.Core.Requests;
using Mediator;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using System.Reactive.Linq;
using RxUnit = System.Reactive.Unit;

namespace IEWorkbench.App.ViewModels;

public partial class CommandHistoryViewModel : ReactiveObject
{
    private readonly IMediator _mediator;

    public CommandHistoryViewModel(ICommandHistoryStore historyStore, IMediator mediator)
    {
        _mediator = mediator;
        HistoryEntries = historyStore.Entries;
        var hasSelectedEntry = this.WhenAnyValue(viewModel => viewModel.SelectedEntry)
            .Select(entry => entry is not null)
            .ObserveOn(RxSchedulers.MainThreadScheduler);

        CopyCommandCommand = ReactiveCommand.CreateFromTask(
            () => CopySelectedAsync(SelectedCommandLine),
            hasSelectedEntry,
            outputScheduler: RxSchedulers.MainThreadScheduler);
        CopyStandardInputCommand = ReactiveCommand.CreateFromTask(
            () => CopySelectedAsync(SelectedStandardInput),
            hasSelectedEntry,
            outputScheduler: RxSchedulers.MainThreadScheduler);
        CopyStandardOutputCommand = ReactiveCommand.CreateFromTask(
            () => CopySelectedAsync(SelectedStandardOutput),
            hasSelectedEntry,
            outputScheduler: RxSchedulers.MainThreadScheduler);
        CopyStandardErrorCommand = ReactiveCommand.CreateFromTask(
            () => CopySelectedAsync(SelectedStandardError),
            hasSelectedEntry,
            outputScheduler: RxSchedulers.MainThreadScheduler);

        CopyCommandCommand.ThrownExceptions
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(LogCommandError);
        CopyStandardInputCommand.ThrownExceptions
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(LogCommandError);
        CopyStandardOutputCommand.ThrownExceptions
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(LogCommandError);
        CopyStandardErrorCommand.ThrownExceptions
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(LogCommandError);

        this.WhenAnyValue(viewModel => viewModel.SelectedEntry)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(_ =>
            {
                this.RaisePropertyChanged(nameof(SelectedCommandLine));
                this.RaisePropertyChanged(nameof(SelectedStandardInput));
                this.RaisePropertyChanged(nameof(SelectedStandardOutput));
                this.RaisePropertyChanged(nameof(SelectedStandardError));
                this.RaisePropertyChanged(nameof(SelectedRequestId));
            });
    }

    public ReadOnlyObservableCollection<CommandHistoryEntry> HistoryEntries { get; }

    [Reactive] public partial CommandHistoryEntry? SelectedEntry { get; set; }

    public string SelectedCommandLine => SelectedEntry?.Result.CommandLine ?? string.Empty;

    public string SelectedStandardInput => SelectedEntry?.Result.StandardInput ?? string.Empty;

    public string SelectedStandardOutput => SelectedEntry?.Result.StandardOutput ?? string.Empty;

    public string SelectedStandardError => SelectedEntry?.Result.StandardError ?? string.Empty;

    public string SelectedRequestId => SelectedEntry?.RequestId ?? string.Empty;

    public ReactiveCommand<RxUnit, RxUnit> CopyCommandCommand { get; }

    public ReactiveCommand<RxUnit, RxUnit> CopyStandardInputCommand { get; }

    public ReactiveCommand<RxUnit, RxUnit> CopyStandardOutputCommand { get; }

    public ReactiveCommand<RxUnit, RxUnit> CopyStandardErrorCommand { get; }

    private async Task CopySelectedAsync(string text)
    {
        await _mediator.Send(new CopyTextRequest(text));
    }

    private static void LogCommandError(Exception exception)
    {
        Trace.TraceError(exception.ToString());
    }
}
