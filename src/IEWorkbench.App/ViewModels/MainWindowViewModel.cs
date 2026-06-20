using ReactiveUI;
using System.Reactive.Linq;

namespace IEWorkbench.App.ViewModels;

public sealed class MainWindowViewModel : ReactiveObject
{
    public MainWindowViewModel(
        WorkbenchViewModel workbench,
        CommandHistoryViewModel commandHistory,
        PreviewCacheViewModel previewCache,
        VersionPanelViewModel versionPanel)
    {
        Workbench = workbench;
        CommandHistory = commandHistory;
        PreviewCache = previewCache;
        VersionPanel = versionPanel;

        Workbench.WhenAnyValue(viewModel => viewModel.DetectedRequestId)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Where(requestId => !string.IsNullOrWhiteSpace(requestId))
            .Subscribe(requestId => PreviewCache.SelectedRequestId = requestId);
    }

    public WorkbenchViewModel Workbench { get; }

    public CommandHistoryViewModel CommandHistory { get; }

    public PreviewCacheViewModel PreviewCache { get; }

    public VersionPanelViewModel VersionPanel { get; }
}
