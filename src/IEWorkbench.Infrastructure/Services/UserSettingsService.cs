using System.Text.Json;
using System.IO;
using IEWorkbench.Core.Interfaces;
using IEWorkbench.Core.Models;

namespace IEWorkbench.Infrastructure.Services;

public sealed class UserSettingsService(IUserSettingsDefaultsProvider? defaultsProvider = null, string? settingsDirectory = null) : IUserSettingsService
{
    private const string SettingsFileName = "settings.json";
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _settingsDirectory = string.IsNullOrWhiteSpace(settingsDirectory)
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "IEWorkbench")
        : settingsDirectory;
    private readonly IUserSettingsDefaultsProvider _defaultsProvider = defaultsProvider ?? new UserSettingsDefaultsProvider();

    public async Task<UserSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        var settingsPath = GetSettingsPath();
        if (!File.Exists(settingsPath))
        {
            return _defaultsProvider.CreateDefaults();
        }

        try
        {
            await using var stream = File.OpenRead(settingsPath);
            var settings = await JsonSerializer.DeserializeAsync<UserSettings>(stream, JsonOptions, cancellationToken);
            return Normalize(settings ?? _defaultsProvider.CreateDefaults(), _defaultsProvider.CreateDefaults());
        }
        catch (JsonException)
        {
            BackupCorruptSettings(settingsPath);
            return _defaultsProvider.CreateDefaults();
        }
        catch (IOException)
        {
            return _defaultsProvider.CreateDefaults();
        }
        catch (UnauthorizedAccessException)
        {
            return _defaultsProvider.CreateDefaults();
        }
    }

    public async Task SaveAsync(UserSettings settings, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(_settingsDirectory);
        var settingsPath = GetSettingsPath();
        await using var stream = File.Create(settingsPath);
        await JsonSerializer.SerializeAsync(stream, Normalize(settings, _defaultsProvider.CreateDefaults()), JsonOptions, cancellationToken);
    }

    private string GetSettingsPath()
    {
        return Path.Combine(_settingsDirectory, SettingsFileName);
    }

    private static UserSettings Normalize(UserSettings settings, UserSettings defaults)
    {
        var normalizedSolutionPath = Trim(settings.SolutionPath);
        return settings with
        {
            RepoRoot = string.IsNullOrWhiteSpace(settings.RepoRoot) ? defaults.RepoRoot : Trim(settings.RepoRoot),
            SolutionPath = string.IsNullOrWhiteSpace(normalizedSolutionPath) ? defaults.SolutionPath : normalizedSolutionPath,
            InspectorExecutablePath = string.IsNullOrWhiteSpace(settings.InspectorExecutablePath) ? defaults.InspectorExecutablePath : Trim(settings.InspectorExecutablePath),
            CodeEditorExecutablePath = string.IsNullOrWhiteSpace(settings.CodeEditorExecutablePath) ? defaults.CodeEditorExecutablePath : Trim(settings.CodeEditorExecutablePath),
            DotNetExecutablePath = string.IsNullOrWhiteSpace(settings.DotNetExecutablePath) ? defaults.DotNetExecutablePath : settings.DotNetExecutablePath.Trim(),
            BuildTarget = string.IsNullOrWhiteSpace(settings.BuildTarget)
                ? (string.IsNullOrWhiteSpace(normalizedSolutionPath) ? defaults.BuildTarget : normalizedSolutionPath)
                : settings.BuildTarget.Trim(),
            InspectorArguments = string.IsNullOrWhiteSpace(settings.InspectorArguments)
                ? defaults.InspectorArguments
                : settings.InspectorArguments.Trim(),
            CodeEditorArguments = string.IsNullOrWhiteSpace(settings.CodeEditorArguments)
                ? defaults.CodeEditorArguments
                : settings.CodeEditorArguments.Trim()
        };
    }

    private static string Trim(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
    }

    private static void BackupCorruptSettings(string settingsPath)
    {
        try
        {
            var backupPath = settingsPath + ".bad";
            File.Copy(settingsPath, backupPath, overwrite: true);
        }
        catch
        {
            // Corrupt settings should never block app startup.
        }
    }
}
