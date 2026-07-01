using IEWorkbench.Core.Models;
using System.Text;

namespace IEWorkbench.Core.Services;

public sealed class CommandTemplateService
{
    public string BuildInspectorAiBatch(string solutionPath, string? multiLineTypeNames)
    {
        var arguments = new StringBuilder();
        arguments.Append("ai-batch");
        arguments.Append(" --solution ");
        arguments.Append(Quote(solutionPath));

        foreach (var typeName in ParseLines(multiLineTypeNames))
        {
            arguments.Append(" --type ");
            arguments.Append(Quote(typeName));
        }

        arguments.Append(" --format json --codeeditor-only true --ai true --clipboard true");
        return arguments.ToString();
    }

    public string BuildInspectorAiReport(string solutionPath, string? typeName)
    {
        return $"ai-report --solution {Quote(solutionPath)} --type {Quote(typeName)} --include \"edit-target,source,impact\" --ai true --clipboard true";
    }

    public string BuildInspectorVersion()
    {
        return "version --format json";
    }

    public string BuildInspectorSearch(string solutionPath, string? searchText)
    {
        return $"search {Quote(searchText)} --solution {Quote(solutionPath)} --ai true --clipboard true";
    }

    public string BuildInspectorQueryText(string solutionPath, string? pattern)
    {
        return $"query text {Quote(pattern)} --solution {Quote(solutionPath)} --ai true --clipboard true";
    }

    public string BuildCodeEditorAiPreview(CommandWorkspaceSettings settings)
    {
        return $"ai-preview --root {Quote(settings.RepoRoot)} --solution {Quote(settings.SolutionPath)} --stdin --output json --clipboard";
    }

    public string BuildCodeEditorTest(CommandWorkspaceSettings settings, string? target)
    {
        var resolvedTarget = string.IsNullOrWhiteSpace(target) ? settings.SolutionPath : target;
        return $"test --root {Quote(settings.RepoRoot)} --target {Quote(resolvedTarget)} --output markdown --clipboard";
    }

    public string BuildCodeEditorApplyPreview(CommandWorkspaceSettings settings, string? requestId)
    {
        return $"apply-preview --root {Quote(settings.RepoRoot)} --request-id {Quote(requestId)} --output json --clipboard";
    }

    public string BuildCodeEditorPreviewCacheList(CommandWorkspaceSettings settings)
    {
        return $"preview-cache list --root {Quote(settings.RepoRoot)} --output json";
    }

    public string BuildCodeEditorPreviewCacheClearSelected(CommandWorkspaceSettings settings, string? requestId)
    {
        return $"preview-cache clear --root {Quote(settings.RepoRoot)} --request-id {Quote(requestId)}";
    }

    public string BuildCodeEditorPreviewCacheClearAll(CommandWorkspaceSettings settings)
    {
        return $"preview-cache clear --root {Quote(settings.RepoRoot)} --all";
    }

    public string BuildCodeEditorVersion()
    {
        return "version --output json";
    }

    public string BuildCommandLine(string executablePath, string? arguments)
    {
        return $"\"{Escape(executablePath)}\" {arguments?.Trim()}".Trim();
    }

    public static string? FirstNonEmptyLine(string? multiLineText)
    {
        return ParseLines(multiLineText).FirstOrDefault();
    }

    public static IReadOnlyList<string> ParseLines(string? multiLineText)
    {
        return string.IsNullOrWhiteSpace(multiLineText)
            ? []
            : multiLineText
                .Replace("\r\n", "\n", StringComparison.Ordinal)
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .ToArray();
    }

    private static string Quote(string? value)
    {
        return $"\"{Escape(value)}\"";
    }

    private static string Escape(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Replace("\"", "\\\"", StringComparison.Ordinal).Trim();
    }
}
