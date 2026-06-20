using IEWorkbench.Core.Models;
using ReactiveUI;
using ReactiveUI.SourceGenerators;

namespace IEWorkbench.App.ViewModels;

public partial class WorkspaceState : ReactiveObject
{
    [Reactive] public partial string RepoRoot { get; set; } = string.Empty;
    [Reactive] public partial string SolutionPath { get; set; } = string.Empty;
    [Reactive] public partial string InspectorExecutablePath { get; set; } = "inspector";
    [Reactive] public partial string CodeEditorExecutablePath { get; set; } = "CodeEditor.Cli";
    [Reactive] public partial string DotNetExecutablePath { get; set; } = "dotnet";

    public void Apply(UserSettings settings)
    {
        RepoRoot = settings.RepoRoot;
        SolutionPath = settings.SolutionPath;
        InspectorExecutablePath = settings.InspectorExecutablePath;
        CodeEditorExecutablePath = settings.CodeEditorExecutablePath;
        DotNetExecutablePath = settings.DotNetExecutablePath;
    }
}
