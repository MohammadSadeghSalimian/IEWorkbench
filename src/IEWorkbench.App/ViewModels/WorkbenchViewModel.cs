using IEWorkbench.Core.Interfaces;
using IEWorkbench.Core.Models;
using IEWorkbench.Core.Requests;
using IEWorkbench.Core.Services;
using Mediator;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using System.Diagnostics;
using System.IO;
using System.Reactive.Linq;
using RxUnit = System.Reactive.Unit;

namespace IEWorkbench.App.ViewModels;

public partial class WorkbenchViewModel : ReactiveObject
{
    private const string DefaultInspectorArguments = "ai-batch --format json --codeeditor-only true --ai true --clipboard true";
    private const string DefaultCodeEditorArguments = "ai-preview --stdin --output json --clipboard";

    private readonly IMediator _mediator;
    private readonly ToolCommandRequestFactory _requestFactory;
    private readonly CommandTemplateService _commandTemplateService;
    private readonly IFileDialogService _fileDialogService;
    private readonly IUserSettingsService _userSettingsService;
    private readonly SemaphoreSlim _settingsSaveLock = new(1, 1);
    private bool _settingsLoaded;

    public WorkbenchViewModel(
        WorkspaceState workspace,
        IMediator mediator,
        ToolCommandRequestFactory requestFactory,
        CommandTemplateService commandTemplateService,
        IFileDialogService fileDialogService,
        IUserSettingsService userSettingsService)
    {
        Workspace = workspace;
        _mediator = mediator;
        _requestFactory = requestFactory;
        _commandTemplateService = commandTemplateService;
        _fileDialogService = fileDialogService;
        _userSettingsService = userSettingsService;

        var canRunInspector = this.WhenAnyValue(
                viewModel => viewModel.Workspace.InspectorExecutablePath,
                viewModel => viewModel.InspectorArguments,
                (path, arguments) => !string.IsNullOrWhiteSpace(path) && !string.IsNullOrWhiteSpace(arguments))
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canRunCodeEditor = this.WhenAnyValue(
                viewModel => viewModel.Workspace.CodeEditorExecutablePath,
                viewModel => viewModel.CodeEditorArguments,
                viewModel => viewModel.CodeEditorStandardInput,
                (path, arguments, standardInput) =>
                    !string.IsNullOrWhiteSpace(path) &&
                    !string.IsNullOrWhiteSpace(arguments) &&
                    (!RequiresStdinPlan(arguments) || !string.IsNullOrWhiteSpace(standardInput)))
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canRunCodeEditorApplyPreview = this.WhenAnyValue(
                viewModel => viewModel.Workspace.CodeEditorExecutablePath,
                viewModel => viewModel.DetectedRequestId,
                WorkbenchCommandAvailability.CanRunApplyPreview)
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canRunDotNetBuild = this.WhenAnyValue(
                viewModel => viewModel.Workspace.DotNetExecutablePath,
                viewModel => viewModel.BuildTarget,
                (path, buildTarget) => !string.IsNullOrWhiteSpace(path) && !string.IsNullOrWhiteSpace(buildTarget))
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canRunCodeEditorTest = this.WhenAnyValue(
                viewModel => viewModel.Workspace.CodeEditorExecutablePath,
                viewModel => viewModel.BuildTarget,
                viewModel => viewModel.Workspace.SolutionPath,
                (path, buildTarget, solutionPath) =>
                    !string.IsNullOrWhiteSpace(path) &&
                    (!string.IsNullOrWhiteSpace(buildTarget) || !string.IsNullOrWhiteSpace(solutionPath)))
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canCopyLatestStdout = this.WhenAnyValue(viewModel => viewModel.LatestStdout)
            .Select(text => !string.IsNullOrWhiteSpace(text))
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canCopyLatestStderr = this.WhenAnyValue(viewModel => viewModel.LatestStderr)
            .Select(text => !string.IsNullOrWhiteSpace(text))
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canCopyLatestFullResult = this.WhenAnyValue(viewModel => viewModel.LatestFullResult)
            .Select(text => !string.IsNullOrWhiteSpace(text))
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canCopyInspectorStdout = this.WhenAnyValue(viewModel => viewModel.LastInspectorStdout)
            .Select(text => !string.IsNullOrWhiteSpace(text))
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canCopyCodeEditorStdout = this.WhenAnyValue(viewModel => viewModel.LastCodeEditorStdout)
            .Select(text => !string.IsNullOrWhiteSpace(text))
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canCopyInspectorStdin = this.WhenAnyValue(viewModel => viewModel.InspectorStandardInput)
            .Select(text => !string.IsNullOrWhiteSpace(text))
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canCopyCodeEditorStdin = this.WhenAnyValue(viewModel => viewModel.CodeEditorStandardInput)
            .Select(text => !string.IsNullOrWhiteSpace(text))
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canCopyInspectorCommand = this.WhenAnyValue(viewModel => viewModel.InspectorGeneratedCommandLine)
            .Select(text => !string.IsNullOrWhiteSpace(text))
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canCopyCodeEditorCommand = this.WhenAnyValue(viewModel => viewModel.CodeEditorGeneratedCommandLine)
            .Select(text => !string.IsNullOrWhiteSpace(text))
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canClearLatestResult = this.WhenAnyValue(
                viewModel => viewModel.LatestCommandLine,
                viewModel => viewModel.LatestStdout,
                viewModel => viewModel.LatestStderr,
                viewModel => viewModel.LatestFullResult,
                (commandLine, stdout, stderr, fullResult) =>
                    !string.IsNullOrWhiteSpace(commandLine) ||
                    !string.IsNullOrWhiteSpace(stdout) ||
                    !string.IsNullOrWhiteSpace(stderr) ||
                    !string.IsNullOrWhiteSpace(fullResult))
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canClearInspectorStdin = this.WhenAnyValue(viewModel => viewModel.InspectorStandardInput)
            .Select(text => !string.IsNullOrWhiteSpace(text))
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canClearCodeEditorStdin = this.WhenAnyValue(viewModel => viewModel.CodeEditorStandardInput)
            .Select(text => !string.IsNullOrWhiteSpace(text))
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canRunGit = this.WhenAnyValue(viewModel => viewModel.Workspace.RepoRoot)
            .Select(repoRoot => !string.IsNullOrWhiteSpace(repoRoot))
            .ObserveOn(RxSchedulers.MainThreadScheduler);
        var canCommitGit = this.WhenAnyValue(
                viewModel => viewModel.Workspace.RepoRoot,
                viewModel => viewModel.GitCommitMessage,
                (repoRoot, commitMessage) => !string.IsNullOrWhiteSpace(repoRoot) && !string.IsNullOrWhiteSpace(commitMessage))
            .ObserveOn(RxSchedulers.MainThreadScheduler);

        RunInspectorCommand = ReactiveCommand.CreateFromTask(RunInspectorAsync, canRunInspector, outputScheduler: RxSchedulers.MainThreadScheduler);
        RunCodeEditorCommand = ReactiveCommand.CreateFromTask(RunCodeEditorAsync, canRunCodeEditor, outputScheduler: RxSchedulers.MainThreadScheduler);
        RunCodeEditorApplyPreviewCommand = ReactiveCommand.CreateFromTask(RunCodeEditorApplyPreviewAsync, canRunCodeEditorApplyPreview, outputScheduler: RxSchedulers.MainThreadScheduler);
        RunDotNetBuildCommand = ReactiveCommand.CreateFromTask(RunDotNetBuildAsync, canRunDotNetBuild, outputScheduler: RxSchedulers.MainThreadScheduler);
        RunCodeEditorTestCommand = ReactiveCommand.CreateFromTask(RunCodeEditorTestAsync, canRunCodeEditorTest, outputScheduler: RxSchedulers.MainThreadScheduler);
        RunGitStatusCommand = ReactiveCommand.CreateFromTask(RunGitStatusAsync, canRunGit, outputScheduler: RxSchedulers.MainThreadScheduler);
        RunGitCommitCommand = ReactiveCommand.CreateFromTask(RunGitCommitAsync, canCommitGit, outputScheduler: RxSchedulers.MainThreadScheduler);
        RunGitPushCommand = ReactiveCommand.CreateFromTask(RunGitPushAsync, canRunGit, outputScheduler: RxSchedulers.MainThreadScheduler);
        RunGitCommitAndPushCommand = ReactiveCommand.CreateFromTask(RunGitCommitAndPushAsync, canCommitGit, outputScheduler: RxSchedulers.MainThreadScheduler);

        BrowseRepoRootCommand = ReactiveCommand.CreateFromTask(BrowseRepoRootAsync, outputScheduler: RxSchedulers.MainThreadScheduler);
        BrowseSolutionPathCommand = ReactiveCommand.CreateFromTask(BrowseSolutionPathAsync, outputScheduler: RxSchedulers.MainThreadScheduler);
        BrowseInspectorExecutablePathCommand = ReactiveCommand.CreateFromTask(BrowseInspectorExecutablePathAsync, outputScheduler: RxSchedulers.MainThreadScheduler);
        BrowseCodeEditorExecutablePathCommand = ReactiveCommand.CreateFromTask(BrowseCodeEditorExecutablePathAsync, outputScheduler: RxSchedulers.MainThreadScheduler);
        BrowseDotNetExecutablePathCommand = ReactiveCommand.CreateFromTask(BrowseDotNetExecutablePathAsync, outputScheduler: RxSchedulers.MainThreadScheduler);
        BrowseBuildTargetCommand = ReactiveCommand.CreateFromTask(BrowseBuildTargetAsync, outputScheduler: RxSchedulers.MainThreadScheduler);

        UseInspectorAiBatchTemplateCommand = ReactiveCommand.Create(UseInspectorAiBatchTemplate, outputScheduler: RxSchedulers.MainThreadScheduler);
        UseInspectorAiReportTemplateCommand = ReactiveCommand.Create(UseInspectorAiReportTemplate, outputScheduler: RxSchedulers.MainThreadScheduler);
        UseInspectorVersionTemplateCommand = ReactiveCommand.Create(UseInspectorVersionTemplate, outputScheduler: RxSchedulers.MainThreadScheduler);
        UseInspectorSearchTemplateCommand = ReactiveCommand.Create(UseInspectorSearchTemplate, outputScheduler: RxSchedulers.MainThreadScheduler);
        UseInspectorQueryTextTemplateCommand = ReactiveCommand.Create(UseInspectorQueryTextTemplate, outputScheduler: RxSchedulers.MainThreadScheduler);

        UseCodeEditorAiPreviewTemplateCommand = ReactiveCommand.Create(UseCodeEditorAiPreviewTemplate, outputScheduler: RxSchedulers.MainThreadScheduler);
        UseCodeEditorTestTemplateCommand = ReactiveCommand.Create(UseCodeEditorTestTemplate, outputScheduler: RxSchedulers.MainThreadScheduler);
        UseCodeEditorApplyPreviewTemplateCommand = ReactiveCommand.Create(UseCodeEditorApplyPreviewTemplate, outputScheduler: RxSchedulers.MainThreadScheduler);
        UseCodeEditorPreviewCacheListTemplateCommand = ReactiveCommand.Create(UseCodeEditorPreviewCacheListTemplate, outputScheduler: RxSchedulers.MainThreadScheduler);
        UseCodeEditorPreviewCacheClearSelectedTemplateCommand = ReactiveCommand.Create(UseCodeEditorPreviewCacheClearSelectedTemplate, outputScheduler: RxSchedulers.MainThreadScheduler);
        UseCodeEditorPreviewCacheClearAllTemplateCommand = ReactiveCommand.Create(UseCodeEditorPreviewCacheClearAllTemplate, outputScheduler: RxSchedulers.MainThreadScheduler);
        UseCodeEditorVersionTemplateCommand = ReactiveCommand.Create(UseCodeEditorVersionTemplate, outputScheduler: RxSchedulers.MainThreadScheduler);

        PasteClipboardToInspectorArgumentsCommand = ReactiveCommand.CreateFromTask(PasteClipboardToInspectorArgumentsAsync, outputScheduler: RxSchedulers.MainThreadScheduler);
        PasteClipboardToCodeEditorArgumentsCommand = ReactiveCommand.CreateFromTask(PasteClipboardToCodeEditorArgumentsAsync, outputScheduler: RxSchedulers.MainThreadScheduler);
        PasteClipboardToInspectorStdinCommand = ReactiveCommand.CreateFromTask(PasteClipboardToInspectorStdinAsync, outputScheduler: RxSchedulers.MainThreadScheduler);
        PasteClipboardToCodeEditorStdinCommand = ReactiveCommand.CreateFromTask(PasteClipboardToCodeEditorStdinAsync, outputScheduler: RxSchedulers.MainThreadScheduler);
        CopyLatestStdoutCommand = ReactiveCommand.CreateFromTask(() => CopyAsync(LatestStdout), canCopyLatestStdout, outputScheduler: RxSchedulers.MainThreadScheduler);
        CopyLatestStderrCommand = ReactiveCommand.CreateFromTask(() => CopyAsync(LatestStderr), canCopyLatestStderr, outputScheduler: RxSchedulers.MainThreadScheduler);
        CopyLatestFullResultCommand = ReactiveCommand.CreateFromTask(() => CopyAsync(LatestFullResult), canCopyLatestFullResult, outputScheduler: RxSchedulers.MainThreadScheduler);
        CopyInspectorStdoutCommand = ReactiveCommand.CreateFromTask(() => CopyAsync(LastInspectorStdout), canCopyInspectorStdout, outputScheduler: RxSchedulers.MainThreadScheduler);
        CopyCodeEditorStdoutCommand = ReactiveCommand.CreateFromTask(() => CopyAsync(LastCodeEditorStdout), canCopyCodeEditorStdout, outputScheduler: RxSchedulers.MainThreadScheduler);
        CopyInspectorStdinCommand = ReactiveCommand.CreateFromTask(() => CopyAsync(InspectorStandardInput), canCopyInspectorStdin, outputScheduler: RxSchedulers.MainThreadScheduler);
        CopyCodeEditorStdinCommand = ReactiveCommand.CreateFromTask(() => CopyAsync(CodeEditorStandardInput), canCopyCodeEditorStdin, outputScheduler: RxSchedulers.MainThreadScheduler);
        CopyInspectorGeneratedCommandLineCommand = ReactiveCommand.CreateFromTask(() => CopyAsync(InspectorGeneratedCommandLine), canCopyInspectorCommand, outputScheduler: RxSchedulers.MainThreadScheduler);
        CopyCodeEditorGeneratedCommandLineCommand = ReactiveCommand.CreateFromTask(() => CopyAsync(CodeEditorGeneratedCommandLine), canCopyCodeEditorCommand, outputScheduler: RxSchedulers.MainThreadScheduler);
        ClearInspectorStdinCommand = ReactiveCommand.Create(() => { InspectorStandardInput = string.Empty; }, canClearInspectorStdin, outputScheduler: RxSchedulers.MainThreadScheduler);
        ClearCodeEditorStdinCommand = ReactiveCommand.Create(() => { CodeEditorStandardInput = string.Empty; }, canClearCodeEditorStdin, outputScheduler: RxSchedulers.MainThreadScheduler);
        ClearLatestResultCommand = ReactiveCommand.Create(ClearLatestResult, canClearLatestResult, outputScheduler: RxSchedulers.MainThreadScheduler);

        SubscribeToErrors(
            BrowseRepoRootCommand.ThrownExceptions,
            BrowseSolutionPathCommand.ThrownExceptions,
            BrowseInspectorExecutablePathCommand.ThrownExceptions,
            BrowseCodeEditorExecutablePathCommand.ThrownExceptions,
            BrowseDotNetExecutablePathCommand.ThrownExceptions,
            BrowseBuildTargetCommand.ThrownExceptions,
            RunInspectorCommand.ThrownExceptions,
            RunCodeEditorCommand.ThrownExceptions,
            RunCodeEditorApplyPreviewCommand.ThrownExceptions,
            RunDotNetBuildCommand.ThrownExceptions,
            RunCodeEditorTestCommand.ThrownExceptions,
            RunGitStatusCommand.ThrownExceptions,
            RunGitCommitCommand.ThrownExceptions,
            RunGitPushCommand.ThrownExceptions,
            RunGitCommitAndPushCommand.ThrownExceptions,
            PasteClipboardToInspectorArgumentsCommand.ThrownExceptions,
            PasteClipboardToCodeEditorArgumentsCommand.ThrownExceptions,
            PasteClipboardToInspectorStdinCommand.ThrownExceptions,
            PasteClipboardToCodeEditorStdinCommand.ThrownExceptions,
            CopyLatestStdoutCommand.ThrownExceptions,
            CopyLatestStderrCommand.ThrownExceptions,
            CopyLatestFullResultCommand.ThrownExceptions,
            CopyInspectorStdoutCommand.ThrownExceptions,
            CopyCodeEditorStdoutCommand.ThrownExceptions,
            CopyInspectorStdinCommand.ThrownExceptions,
            CopyCodeEditorStdinCommand.ThrownExceptions,
            CopyInspectorGeneratedCommandLineCommand.ThrownExceptions,
            CopyCodeEditorGeneratedCommandLineCommand.ThrownExceptions);

        this.WhenAnyValue(viewModel => viewModel.Workspace.SolutionPath)
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Where(solutionPath => !string.IsNullOrWhiteSpace(solutionPath) && string.IsNullOrWhiteSpace(BuildTarget))
            .Subscribe(solutionPath => BuildTarget = solutionPath);

        Observable.Merge(
                this.WhenAnyValue(viewModel => viewModel.Workspace.RepoRoot).Select(_ => RxUnit.Default),
                this.WhenAnyValue(viewModel => viewModel.Workspace.SolutionPath).Select(_ => RxUnit.Default),
                this.WhenAnyValue(viewModel => viewModel.Workspace.InspectorExecutablePath).Select(_ => RxUnit.Default),
                this.WhenAnyValue(viewModel => viewModel.Workspace.CodeEditorExecutablePath).Select(_ => RxUnit.Default),
                this.WhenAnyValue(viewModel => viewModel.Workspace.DotNetExecutablePath).Select(_ => RxUnit.Default),
                this.WhenAnyValue(viewModel => viewModel.BuildTarget).Select(_ => RxUnit.Default),
                this.WhenAnyValue(viewModel => viewModel.InspectorArguments).Select(_ => RxUnit.Default),
                this.WhenAnyValue(viewModel => viewModel.CodeEditorArguments).Select(_ => RxUnit.Default),
                this.WhenAnyValue(viewModel => viewModel.InspectorTypeNames).Select(_ => RxUnit.Default),
                this.WhenAnyValue(viewModel => viewModel.InspectorQueryText).Select(_ => RxUnit.Default))
            .ObserveOn(RxSchedulers.MainThreadScheduler)
            .Subscribe(_ => RefreshDerivedState());

        Observable.Merge(
                this.WhenAnyValue(viewModel => viewModel.Workspace.RepoRoot).Select(_ => RxUnit.Default),
                this.WhenAnyValue(viewModel => viewModel.Workspace.SolutionPath).Select(_ => RxUnit.Default),
                this.WhenAnyValue(viewModel => viewModel.Workspace.InspectorExecutablePath).Select(_ => RxUnit.Default),
                this.WhenAnyValue(viewModel => viewModel.Workspace.CodeEditorExecutablePath).Select(_ => RxUnit.Default),
                this.WhenAnyValue(viewModel => viewModel.Workspace.DotNetExecutablePath).Select(_ => RxUnit.Default),
                this.WhenAnyValue(viewModel => viewModel.BuildTarget).Select(_ => RxUnit.Default),
                this.WhenAnyValue(viewModel => viewModel.InspectorArguments).Select(_ => RxUnit.Default),
                this.WhenAnyValue(viewModel => viewModel.CodeEditorArguments).Select(_ => RxUnit.Default))
            .Where(_ => _settingsLoaded)
            .Throttle(TimeSpan.FromMilliseconds(500), RxSchedulers.MainThreadScheduler)
            .Select(_ => Observable.FromAsync(ct => SaveSettingsNowAsync(ct)))
            .Concat()
            .Subscribe(_ => { }, LogSettingsError);

        RefreshDerivedState();
    }

    public WorkspaceState Workspace { get; }

    [Reactive] public partial string InspectorArguments { get; set; } = DefaultInspectorArguments;
    [Reactive] public partial string InspectorStandardInput { get; set; } = string.Empty;
    [Reactive] public partial string InspectorTypeNames { get; set; } = string.Empty;
    [Reactive] public partial string InspectorQueryText { get; set; } = string.Empty;
    [Reactive] public partial string CodeEditorArguments { get; set; } = DefaultCodeEditorArguments;
    [Reactive] public partial string CodeEditorStandardInput { get; set; } = string.Empty;
    [Reactive] public partial string BuildTarget { get; set; } = string.Empty;
    [Reactive] public partial string LatestCommandLine { get; set; } = string.Empty;
    [Reactive] public partial string LatestStartedAt { get; set; } = string.Empty;
    [Reactive] public partial string LatestDuration { get; set; } = string.Empty;
    [Reactive] public partial int LatestExitCode { get; set; }
    [Reactive] public partial string LatestStdout { get; set; } = string.Empty;
    [Reactive] public partial string LatestStdoutDisplay { get; set; } = string.Empty;
    [Reactive] public partial string LatestStdoutFormatLabel { get; set; } = "Stdout";
    [Reactive] public partial string LatestStderr { get; set; } = string.Empty;
    [Reactive] public partial string LatestFullResult { get; set; } = string.Empty;
    [Reactive] public partial string DetectedRequestId { get; set; } = string.Empty;
    [Reactive] public partial string LastInspectorStdout { get; set; } = string.Empty;
    [Reactive] public partial string LastCodeEditorStdout { get; set; } = string.Empty;
    [Reactive] public partial string InspectorGeneratedCommandLine { get; set; } = string.Empty;
    [Reactive] public partial string CodeEditorGeneratedCommandLine { get; set; } = string.Empty;
    [Reactive] public partial string GitCommitMessage { get; set; } = string.Empty;
    [Reactive] public partial bool? LatestSafeToApply { get; set; }
    [Reactive] public partial bool? LatestFilesWritten { get; set; }

    public bool LatestWasSuccessful => LatestExitCode == 0;

    public string LatestStatusText => LatestWasSuccessful ? "Success" : "Failure";

    public ReactiveCommand<RxUnit, RxUnit> BrowseRepoRootCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> BrowseSolutionPathCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> BrowseInspectorExecutablePathCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> BrowseCodeEditorExecutablePathCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> BrowseDotNetExecutablePathCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> BrowseBuildTargetCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> RunInspectorCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> RunCodeEditorCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> RunCodeEditorApplyPreviewCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> RunDotNetBuildCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> RunCodeEditorTestCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> RunGitStatusCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> RunGitCommitCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> RunGitPushCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> RunGitCommitAndPushCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> UseInspectorAiBatchTemplateCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> UseInspectorAiReportTemplateCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> UseInspectorVersionTemplateCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> UseInspectorSearchTemplateCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> UseInspectorQueryTextTemplateCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> UseCodeEditorAiPreviewTemplateCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> UseCodeEditorTestTemplateCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> UseCodeEditorApplyPreviewTemplateCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> UseCodeEditorPreviewCacheListTemplateCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> UseCodeEditorPreviewCacheClearSelectedTemplateCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> UseCodeEditorPreviewCacheClearAllTemplateCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> UseCodeEditorVersionTemplateCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> PasteClipboardToInspectorArgumentsCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> PasteClipboardToCodeEditorArgumentsCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> PasteClipboardToInspectorStdinCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> PasteClipboardToCodeEditorStdinCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> CopyLatestStdoutCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> CopyLatestStderrCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> CopyLatestFullResultCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> CopyInspectorStdoutCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> CopyCodeEditorStdoutCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> CopyInspectorStdinCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> CopyCodeEditorStdinCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> CopyInspectorGeneratedCommandLineCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> CopyCodeEditorGeneratedCommandLineCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> ClearInspectorStdinCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> ClearCodeEditorStdinCommand { get; }
    public ReactiveCommand<RxUnit, RxUnit> ClearLatestResultCommand { get; }

    public void Apply(UserSettings settings)
    {
        _settingsLoaded = false;
        Workspace.Apply(settings);
        BuildTarget = string.IsNullOrWhiteSpace(settings.BuildTarget) ? settings.SolutionPath : settings.BuildTarget;
        InspectorArguments = ShouldReplaceWithTemplate(settings.InspectorArguments, DefaultInspectorArguments)
            ? _commandTemplateService.BuildInspectorAiBatch(Workspace.SolutionPath, InspectorTypeNames)
            : settings.InspectorArguments;
        CodeEditorArguments = ShouldReplaceWithTemplate(settings.CodeEditorArguments, DefaultCodeEditorArguments)
            ? _commandTemplateService.BuildCodeEditorAiPreview(ToSettings())
            : settings.CodeEditorArguments;
        _settingsLoaded = true;
        RefreshDerivedState();
    }

    public async Task SaveSettingsNowAsync(CancellationToken cancellationToken = default)
    {
        await _settingsSaveLock.WaitAsync(cancellationToken);
        try
        {
            await _userSettingsService.SaveAsync(CreateUserSettings(), cancellationToken);
        }
        finally
        {
            _settingsSaveLock.Release();
        }
    }

    private async Task BrowseRepoRootAsync()
    {
        var selectedPath = await _fileDialogService.PickFolderAsync(new FolderPickerRequest(
            "Select repository root",
            ResolveFolderStart(Workspace.RepoRoot, Workspace.SolutionPath)));
        if (!string.IsNullOrWhiteSpace(selectedPath))
        {
            Workspace.RepoRoot = selectedPath;
        }
    }

    private async Task BrowseSolutionPathAsync()
    {
        var selectedPath = await _fileDialogService.PickFileAsync(new FilePickerRequest(
            "Select solution",
            ResolveFolderStart(Workspace.SolutionPath, Workspace.RepoRoot),
            [new FilePickerFilter("Solution files", "*.sln;*.slnx")]));
        if (!string.IsNullOrWhiteSpace(selectedPath))
        {
            Workspace.SolutionPath = selectedPath;
        }
    }

    private async Task BrowseInspectorExecutablePathAsync()
    {
        var selectedPath = await _fileDialogService.PickFileAsync(new FilePickerRequest(
            "Select inspector executable",
            ResolveFolderStart(Workspace.InspectorExecutablePath, Workspace.RepoRoot),
            [new FilePickerFilter("Executable files", "*.exe")]));
        if (!string.IsNullOrWhiteSpace(selectedPath))
        {
            Workspace.InspectorExecutablePath = selectedPath;
        }
    }

    private async Task BrowseCodeEditorExecutablePathAsync()
    {
        var selectedPath = await _fileDialogService.PickFileAsync(new FilePickerRequest(
            "Select CodeEditor executable",
            ResolveFolderStart(Workspace.CodeEditorExecutablePath, Workspace.RepoRoot),
            [new FilePickerFilter("Executable files", "*.exe")]));
        if (!string.IsNullOrWhiteSpace(selectedPath))
        {
            Workspace.CodeEditorExecutablePath = selectedPath;
        }
    }

    private async Task BrowseDotNetExecutablePathAsync()
    {
        var selectedPath = await _fileDialogService.PickFileAsync(new FilePickerRequest(
            "Select dotnet executable",
            ResolveFolderStart(Workspace.DotNetExecutablePath, Workspace.RepoRoot),
            [new FilePickerFilter("Executable files", "*.exe")]));
        if (!string.IsNullOrWhiteSpace(selectedPath))
        {
            Workspace.DotNetExecutablePath = selectedPath;
        }
    }

    private async Task BrowseBuildTargetAsync()
    {
        var selectedPath = await _fileDialogService.PickFileAsync(new FilePickerRequest(
            "Select build target",
            ResolveFolderStart(BuildTarget, Workspace.SolutionPath, Workspace.RepoRoot),
            [new FilePickerFilter("Build targets", "*.sln;*.slnx;*.csproj")]));
        if (!string.IsNullOrWhiteSpace(selectedPath))
        {
            BuildTarget = selectedPath;
        }
    }

    private async Task RunInspectorAsync()
    {
        var request = _requestFactory.CreateInspectorRequest(ToSettings(), InspectorArguments, InspectorStandardInput);
        var result = await _mediator.Send(new RunInspectorCommandRequest(request));
        ApplyLatestResult(result);
    }

    private async Task RunCodeEditorAsync()
    {
        var request = _requestFactory.CreateCodeEditorRequest(ToSettings(), CodeEditorArguments, CodeEditorStandardInput);
        var result = await _mediator.Send(new RunCodeEditorCommandRequest(request));
        ApplyLatestResult(result);
    }

    /// <summary>
    /// True when the given CLI arguments include --stdin, meaning the process will block reading
    /// a plan from standard input. Used to keep the Run button disabled until a plan is pasted,
    /// instead of launching a process that can hang waiting for input that never arrives.
    /// </summary>
    private static bool RequiresStdinPlan(string arguments)
    {
        return arguments
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Any(token => string.Equals(token, "--stdin", StringComparison.OrdinalIgnoreCase));
    }

    private async Task RunCodeEditorApplyPreviewAsync()
    {
        var requestId = ResolveRequestId();
        if (string.IsNullOrWhiteSpace(requestId))
        {
            LatestExitCode = -1;
            LatestStderr = "No request id available. Paste a compact plan or run ai-preview first.";
            LatestFullResult = LatestStderr;
            return;
        }

        var request = _requestFactory.CreateCodeEditorApplyPreviewRequest(ToSettings(), requestId);
        var result = await _mediator.Send(new ApplyPreviewRequest(request));
        ApplyLatestResult(result);
    }

    private async Task RunDotNetBuildAsync()
    {
        var request = _requestFactory.CreateDotNetBuildRequest(ToSettings(), BuildTarget);
        var result = await _mediator.Send(new RunDotNetBuildRequest(request));
        ApplyLatestResult(result);
    }

    private async Task RunCodeEditorTestAsync()
    {
        var settings = ToSettings();
        var arguments = _commandTemplateService.BuildCodeEditorTest(settings, BuildTarget);
        var request = _requestFactory.CreateCodeEditorRequest(settings, arguments, standardInput: null);
        var result = await _mediator.Send(new RunCodeEditorCommandRequest(request));
        ApplyLatestResult(result);
    }

    private async Task RunGitStatusAsync()
    {
        var result = await _mediator.Send(new RunGitWorkflowRequest(Workspace.RepoRoot, GitWorkflowMode.Status, null));
        ApplyGitResult(result);
    }

    private async Task RunGitCommitAsync()
    {
        var result = await _mediator.Send(new RunGitWorkflowRequest(Workspace.RepoRoot, GitWorkflowMode.Commit, GitCommitMessage));
        ApplyGitResult(result);
    }

    private async Task RunGitPushAsync()
    {
        var result = await _mediator.Send(new RunGitWorkflowRequest(Workspace.RepoRoot, GitWorkflowMode.Push, null));
        ApplyGitResult(result);
    }

    private async Task RunGitCommitAndPushAsync()
    {
        var result = await _mediator.Send(new RunGitWorkflowRequest(Workspace.RepoRoot, GitWorkflowMode.CommitAndPush, GitCommitMessage));
        ApplyGitResult(result);
    }

    private void ApplyGitResult(GitWorkflowResult result)
    {
        var markdown = GitWorkflowReportRenderer.Render(result);
        var synthetic = new ToolCommandResult(
            ToolName: "Git",
            CommandLine: $"git ({result.Mode})",
            WorkingDirectory: Workspace.RepoRoot,
            ExitCode: result.Success ? 0 : 1,
            Duration: TimeSpan.Zero,
            StandardOutput: markdown,
            StandardError: result.ErrorMessage ?? string.Empty,
            StandardInput: null,
            StartedAt: DateTimeOffset.Now,
            FinishedAt: DateTimeOffset.Now);
        ApplyLatestResult(synthetic);
    }

    private void UseInspectorAiBatchTemplate()
    {
        InspectorArguments = _commandTemplateService.BuildInspectorAiBatch(Workspace.SolutionPath, InspectorTypeNames);
    }

    private void UseInspectorAiReportTemplate()
    {
        InspectorArguments = _commandTemplateService.BuildInspectorAiReport(
            Workspace.SolutionPath,
            CommandTemplateService.FirstNonEmptyLine(InspectorTypeNames));
    }

    private void UseInspectorVersionTemplate()
    {
        InspectorArguments = _commandTemplateService.BuildInspectorVersion();
    }

    private void UseInspectorSearchTemplate()
    {
        InspectorArguments = _commandTemplateService.BuildInspectorSearch(Workspace.SolutionPath, InspectorQueryText);
    }

    private void UseInspectorQueryTextTemplate()
    {
        InspectorArguments = _commandTemplateService.BuildInspectorQueryText(Workspace.SolutionPath, InspectorQueryText);
    }

    private void UseCodeEditorAiPreviewTemplate()
    {
        CodeEditorArguments = _commandTemplateService.BuildCodeEditorAiPreview(ToSettings());
    }

    private void UseCodeEditorTestTemplate()
    {
        CodeEditorArguments = _commandTemplateService.BuildCodeEditorTest(ToSettings(), BuildTarget);
    }

    private void UseCodeEditorApplyPreviewTemplate()
    {
        CodeEditorArguments = _commandTemplateService.BuildCodeEditorApplyPreview(ToSettings(), ResolveRequestId());
    }

    private void UseCodeEditorPreviewCacheListTemplate()
    {
        CodeEditorArguments = _commandTemplateService.BuildCodeEditorPreviewCacheList(ToSettings());
    }

    private void UseCodeEditorPreviewCacheClearSelectedTemplate()
    {
        CodeEditorArguments = _commandTemplateService.BuildCodeEditorPreviewCacheClearSelected(ToSettings(), ResolveRequestId());
    }

    private void UseCodeEditorPreviewCacheClearAllTemplate()
    {
        CodeEditorArguments = _commandTemplateService.BuildCodeEditorPreviewCacheClearAll(ToSettings());
    }

    private void UseCodeEditorVersionTemplate()
    {
        CodeEditorArguments = _commandTemplateService.BuildCodeEditorVersion();
    }

    private async Task PasteClipboardToInspectorArgumentsAsync()
    {
        InspectorArguments = await _mediator.Send(new ReadClipboardTextRequest());
    }

    private async Task PasteClipboardToCodeEditorArgumentsAsync()
    {
        CodeEditorArguments = await _mediator.Send(new ReadClipboardTextRequest());
    }

    private async Task PasteClipboardToInspectorStdinAsync()
    {
        InspectorStandardInput = await _mediator.Send(new ReadClipboardTextRequest());
    }

    private async Task PasteClipboardToCodeEditorStdinAsync()
    {
        CodeEditorStandardInput = await _mediator.Send(new ReadClipboardTextRequest());
    }

    private async Task CopyAsync(string text)
    {
        await _mediator.Send(new CopyTextRequest(text ?? string.Empty));
    }

    private void ApplyLatestResult(ToolCommandResult result)
    {
        LatestCommandLine = result.CommandLine;
        LatestStartedAt = result.StartedAt.ToString("O");
        LatestDuration = result.Duration.ToString();
        LatestExitCode = result.ExitCode;
        LatestStdout = result.StandardOutput;
        LatestStderr = result.StandardError;
        LatestFullResult = CommandResultFormatter.Format(result);

        if (JsonTextFormatter.TryFormat(result.StandardOutput, out var formattedStdout))
        {
            LatestStdoutDisplay = formattedStdout;
            LatestStdoutFormatLabel = "Stdout (formatted JSON)";
        }
        else
        {
            LatestStdoutDisplay = result.StandardOutput;
            LatestStdoutFormatLabel = "Stdout";
        }

        if (string.Equals(result.ToolName, "Inspector", StringComparison.OrdinalIgnoreCase))
        {
            LastInspectorStdout = result.StandardOutput;
        }
        else if (string.Equals(result.ToolName, "CodeEditor", StringComparison.OrdinalIgnoreCase))
        {
            LastCodeEditorStdout = result.StandardOutput;
        }

        UpdateDetectedRequestId(result.StandardOutput, result.StandardInput, CodeEditorStandardInput);
        ApplyMarkdownSummary(result.StandardOutput);
        this.RaisePropertyChanged(nameof(LatestWasSuccessful));
        this.RaisePropertyChanged(nameof(LatestStatusText));
    }

    /// <summary>
    /// Lets the Workbench understand a CodeEditor --output markdown report well enough to drive
    /// the UI without requiring JSON: safe-to-apply and files-written are parsed directly from
    /// the report text (see CodeEditorMarkdownResultParser).
    /// </summary>
    private void ApplyMarkdownSummary(string standardOutput)
    {
        if (!CodeEditorMarkdownResultParser.LooksLikeCodeEditorMarkdown(standardOutput))
        {
            LatestSafeToApply = null;
            LatestFilesWritten = null;
            return;
        }

        var summary = CodeEditorMarkdownResultParser.Parse(standardOutput);
        LatestSafeToApply = summary.SafeToApply;
        LatestFilesWritten = summary.FilesWritten;
    }

    private void ClearLatestResult()
    {
        LatestCommandLine = string.Empty;
        LatestStartedAt = string.Empty;
        LatestDuration = string.Empty;
        LatestExitCode = 0;
        LatestStdout = string.Empty;
        LatestStdoutDisplay = string.Empty;
        LatestStdoutFormatLabel = "Stdout";
        LatestStderr = string.Empty;
        LatestFullResult = string.Empty;
        LatestSafeToApply = null;
        LatestFilesWritten = null;
        this.RaisePropertyChanged(nameof(LatestWasSuccessful));
        this.RaisePropertyChanged(nameof(LatestStatusText));
    }

    private void HandleCommandError(Exception exception)
    {
        LatestExitCode = -1;
        LatestStdout = string.Empty;
        LatestStdoutDisplay = string.Empty;
        LatestStdoutFormatLabel = "Stdout";
        LatestStderr = exception.ToString();
        LatestFullResult = exception.ToString();
        LatestSafeToApply = null;
        LatestFilesWritten = null;
        this.RaisePropertyChanged(nameof(LatestWasSuccessful));
        this.RaisePropertyChanged(nameof(LatestStatusText));
    }

    private void RefreshDerivedState()
    {
        InspectorGeneratedCommandLine = _commandTemplateService.BuildCommandLine(Workspace.InspectorExecutablePath, InspectorArguments);
        CodeEditorGeneratedCommandLine = _commandTemplateService.BuildCommandLine(Workspace.CodeEditorExecutablePath, CodeEditorArguments);
        UpdateDetectedRequestId(CodeEditorStandardInput, LatestStdout);
    }

    private void UpdateDetectedRequestId(params string?[] texts)
    {
        DetectedRequestId = RequestIdExtractor.TryExtract(texts) ?? string.Empty;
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
        if (!string.IsNullOrWhiteSpace(DetectedRequestId))
        {
            return DetectedRequestId;
        }

        return RequestIdExtractor.TryExtract(CodeEditorStandardInput, LatestStdout) ?? string.Empty;
    }

    private UserSettings CreateUserSettings()
    {
        return new UserSettings(
            RepoRoot: Workspace.RepoRoot,
            SolutionPath: Workspace.SolutionPath,
            InspectorExecutablePath: Workspace.InspectorExecutablePath,
            CodeEditorExecutablePath: Workspace.CodeEditorExecutablePath,
            DotNetExecutablePath: Workspace.DotNetExecutablePath,
            BuildTarget: BuildTarget,
            InspectorArguments: InspectorArguments,
            CodeEditorArguments: CodeEditorArguments);
    }

    private void SubscribeToErrors(params IObservable<Exception>[] commands)
    {
        foreach (var command in commands)
        {
            command
                .ObserveOn(RxSchedulers.MainThreadScheduler)
                .Subscribe(HandleCommandError);
        }
    }

    private static void LogSettingsError(Exception exception)
    {
        Trace.TraceError(exception.ToString());
    }

    private static bool ShouldReplaceWithTemplate(string? value, string defaultValue)
    {
        return string.IsNullOrWhiteSpace(value) || string.Equals(value.Trim(), defaultValue, StringComparison.Ordinal);
    }

    private static string? ResolveFolderStart(params string?[] candidates)
    {
        foreach (var candidate in candidates)
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                continue;
            }

            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            var directory = Path.GetDirectoryName(candidate);
            if (Directory.Exists(directory))
            {
                return directory;
            }
        }

        return null;
    }
}
