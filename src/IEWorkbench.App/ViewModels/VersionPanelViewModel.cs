using IEWorkbench.Core.Models;
using IEWorkbench.Core.Requests;
using IEWorkbench.Core.Services;
using Mediator;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using System.Reactive.Linq;
using RxUnit = System.Reactive.Unit;

namespace IEWorkbench.App.ViewModels;

public partial class VersionPanelViewModel : ReactiveObject
{
    private readonly IMediator _mediator;
    private readonly ToolCommandRequestFactory _requestFactory;

    public VersionPanelViewModel(WorkspaceState workspace, IMediator mediator, ToolCommandRequestFactory requestFactory)
    {
        Workspace = workspace;
        _mediator = mediator;
        _requestFactory = requestFactory;

        var canCheckInspectorVersion = this.WhenAnyValue(
                viewModel => viewModel.Workspace.InspectorExecutablePath,
                path => !string.IsNullOrWhiteSpace(path))
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canCheckCodeEditorVersion = this.WhenAnyValue(
                viewModel => viewModel.Workspace.CodeEditorExecutablePath,
                path => !string.IsNullOrWhiteSpace(path))
            .ObserveOn(RxSchedulers.MainThreadScheduler);

        CheckInspectorVersionCommand = ReactiveCommand.CreateFromTask(
            CheckInspectorVersionAsync,
            canCheckInspectorVersion,
            outputScheduler: RxSchedulers.MainThreadScheduler);
        CheckCodeEditorVersionCommand = ReactiveCommand.CreateFromTask(
            CheckCodeEditorVersionAsync,
            canCheckCodeEditorVersion,
            outputScheduler: RxSchedulers.MainThreadScheduler);

        CheckInspectorVersionCommand.ThrownExceptions
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(SetInspectorError);
        CheckCodeEditorVersionCommand.ThrownExceptions
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(SetCodeEditorError);
    }

    public WorkspaceState Workspace { get; }

    [Reactive] public partial ToolVersionInfo? InspectorVersion { get; set; }
    [Reactive] public partial ToolVersionInfo? CodeEditorVersion { get; set; }

    public string InspectorSummary => InspectorVersion is null
        ? "Not checked yet."
        : $"{InspectorVersion.Version} | {InspectorVersion.GitCommit} | {InspectorVersion.BuildDateUtc}";

    public string CodeEditorSummary => CodeEditorVersion is null
        ? "Not checked yet."
        : $"{CodeEditorVersion.Version} | {CodeEditorVersion.GitCommit} | {CodeEditorVersion.BuildDateUtc}";

    public string InspectorExecutablePath => InspectorVersion?.ExecutablePath ?? Workspace.InspectorExecutablePath;

    public string CodeEditorExecutablePath => CodeEditorVersion?.ExecutablePath ?? Workspace.CodeEditorExecutablePath;

    public ReactiveCommand<RxUnit, RxUnit> CheckInspectorVersionCommand { get; }

    public ReactiveCommand<RxUnit, RxUnit> CheckCodeEditorVersionCommand { get; }

    private async Task CheckInspectorVersionAsync()
    {
        InspectorVersion = await _mediator.Send(new CheckToolVersionRequest(
            _requestFactory.CreateVersionRequest("Inspector", Workspace.InspectorExecutablePath)));
        this.RaisePropertyChanged(nameof(InspectorSummary));
        this.RaisePropertyChanged(nameof(InspectorExecutablePath));
    }

    private async Task CheckCodeEditorVersionAsync()
    {
        CodeEditorVersion = await _mediator.Send(new CheckToolVersionRequest(
            _requestFactory.CreateVersionRequest("CodeEditor", Workspace.CodeEditorExecutablePath)));
        this.RaisePropertyChanged(nameof(CodeEditorSummary));
        this.RaisePropertyChanged(nameof(CodeEditorExecutablePath));
    }

    private void SetInspectorError(Exception exception)
    {
        InspectorVersion = new ToolVersionInfo(
            "Inspector",
            "Error",
            exception.GetType().Name,
            exception.Message,
            "-",
            "-",
            Workspace.InspectorExecutablePath,
            AppContext.BaseDirectory);
        this.RaisePropertyChanged(nameof(InspectorSummary));
        this.RaisePropertyChanged(nameof(InspectorExecutablePath));
    }

    private void SetCodeEditorError(Exception exception)
    {
        CodeEditorVersion = new ToolVersionInfo(
            "CodeEditor",
            "Error",
            exception.GetType().Name,
            exception.Message,
            "-",
            "-",
            Workspace.CodeEditorExecutablePath,
            AppContext.BaseDirectory);
        this.RaisePropertyChanged(nameof(CodeEditorSummary));
        this.RaisePropertyChanged(nameof(CodeEditorExecutablePath));
    }
}
