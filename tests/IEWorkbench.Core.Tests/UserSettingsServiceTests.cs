using FluentAssertions;
using IEWorkbench.Core.Interfaces;
using IEWorkbench.Core.Models;
using IEWorkbench.Infrastructure.Services;
using System.Text.Json;

namespace IEWorkbench.Core.Tests;

public sealed class UserSettingsServiceTests : IDisposable
{
    private readonly string _settingsDirectory = Path.Combine(
        Path.GetTempPath(),
        "IEWorkbench.Tests",
        Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task LoadAsync_ReturnsDefaults_WhenSettingsFileDoesNotExist()
    {
        var service = CreateService();

        var settings = await service.LoadAsync();

        settings.RepoRoot.Should().BeEmpty();
        settings.SolutionPath.Should().BeEmpty();
        settings.DotNetExecutablePath.Should().Be("dotnet");
        settings.InspectorArguments.Should().Be("ai-batch --format json --codeeditor-only true --ai true --clipboard true");
        settings.CodeEditorArguments.Should().Be("ai-preview --stdin --output json --clipboard");
    }

    [Fact]
    public async Task SaveAsync_WritesJson()
    {
        var service = CreateService();
        var settings = CreateSettings();

        await service.SaveAsync(settings);

        var settingsPath = Path.Combine(_settingsDirectory, "settings.json");
        File.Exists(settingsPath).Should().BeTrue();
        var json = await File.ReadAllTextAsync(settingsPath);
        var saved = JsonSerializer.Deserialize<UserSettings>(json);
        saved.Should().Be(settings);
    }

    [Fact]
    public async Task LoadAsync_ReadsSavedValues()
    {
        var service = CreateService();
        var settings = CreateSettings();
        await service.SaveAsync(settings);

        var loaded = await service.LoadAsync();

        loaded.Should().Be(settings);
    }

    [Fact]
    public async Task LoadAsync_ReturnsDefaults_WhenSettingsFileIsCorrupt()
    {
        Directory.CreateDirectory(_settingsDirectory);
        await File.WriteAllTextAsync(Path.Combine(_settingsDirectory, "settings.json"), "{not-json");
        var service = CreateService();

        var settings = await service.LoadAsync();

        settings.RepoRoot.Should().BeEmpty();
        File.Exists(Path.Combine(_settingsDirectory, "settings.json.bad")).Should().BeTrue();
    }

    public void Dispose()
    {
        if (Directory.Exists(_settingsDirectory))
        {
            Directory.Delete(_settingsDirectory, recursive: true);
        }
    }

    private UserSettingsService CreateService()
    {
        return new UserSettingsService(new EmptyDefaultsProvider(), settingsDirectory: _settingsDirectory);
    }

    private static UserSettings CreateSettings()
    {
        return new UserSettings(
            RepoRoot: @"C:\Repos\Example",
            SolutionPath: @"C:\Repos\Example\Example.sln",
            InspectorExecutablePath: @"C:\Tools\inspector.exe",
            CodeEditorExecutablePath: @"C:\Tools\CodeEditor.Cli.exe",
            DotNetExecutablePath: "dotnet",
            BuildTarget: @"C:\Repos\Example\Example.sln",
            InspectorArguments: "ai-batch --format json",
            CodeEditorArguments: "--stdin --output json");
    }

    private sealed class EmptyDefaultsProvider : IUserSettingsDefaultsProvider
    {
        public UserSettings CreateDefaults()
        {
            return new UserSettings(
                RepoRoot: string.Empty,
                SolutionPath: string.Empty,
                InspectorExecutablePath: "inspector",
                CodeEditorExecutablePath: "CodeEditor.Cli",
                DotNetExecutablePath: "dotnet",
                BuildTarget: string.Empty,
                InspectorArguments: "ai-batch --format json --codeeditor-only true --ai true --clipboard true",
                CodeEditorArguments: "ai-preview --stdin --output json --clipboard");
        }
    }
}
