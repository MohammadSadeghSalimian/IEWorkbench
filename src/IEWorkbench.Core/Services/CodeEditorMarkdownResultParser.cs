using System.Text.RegularExpressions;
using IEWorkbench.Core.Models;

namespace IEWorkbench.Core.Services;

/// <summary>
/// Understands enough of CodeEditor's `--output markdown` report shape (see
/// CodeEditor's MarkdownReportRenderer) to drive the Workbench UI without requiring JSON output
/// for the normal preview/apply/test workflow.
/// </summary>
public static class CodeEditorMarkdownResultParser
{
    private static readonly Regex StatusLineRegex = new(
        @"^\*\*Status:\*\*\s*(?<value>.+)$", RegexOptions.Compiled | RegexOptions.Multiline);
    private static readonly Regex SafeToApplyRegex = new(
        @"^-\s*Safe to apply:\s*(?<value>yes|no)", RegexOptions.Compiled | RegexOptions.Multiline | RegexOptions.IgnoreCase);
    private static readonly Regex FilesWrittenRegex = new(
        @"^Files written:\s*(?<value>YES|NO)", RegexOptions.Compiled | RegexOptions.Multiline | RegexOptions.IgnoreCase);
    private static readonly Regex RequestIdLineRegex = new(
        @"^Request id:\s*(?<value>\S+)", RegexOptions.Compiled | RegexOptions.Multiline | RegexOptions.IgnoreCase);

    public static bool LooksLikeCodeEditorMarkdown(string? text)
    {
        return !string.IsNullOrWhiteSpace(text) &&
            (text.Contains("# CodeEditor Report", StringComparison.Ordinal) ||
             text.Contains("# CodeEditor Test Report", StringComparison.Ordinal));
    }

    public static CodeEditorMarkdownSummary Parse(string text)
    {
        bool? success = null;
        var statusMatch = StatusLineRegex.Match(text);
        if (statusMatch.Success)
        {
            var statusValue = statusMatch.Groups["value"].Value;
            if (statusValue.StartsWith("SUCCESS", StringComparison.Ordinal) ||
                statusValue.StartsWith("PASSED", StringComparison.Ordinal))
            {
                success = true;
            }
            else if (statusValue.StartsWith("PARTIAL SUCCESS", StringComparison.Ordinal) ||
                     statusValue.StartsWith("FAILED", StringComparison.Ordinal))
            {
                success = false;
            }
        }

        bool? safeToApply = null;
        var safeMatch = SafeToApplyRegex.Match(text);
        if (safeMatch.Success)
        {
            safeToApply = string.Equals(safeMatch.Groups["value"].Value, "yes", StringComparison.OrdinalIgnoreCase);
        }

        bool? filesWritten = null;
        var filesWrittenMatch = FilesWrittenRegex.Match(text);
        if (filesWrittenMatch.Success)
        {
            filesWritten = string.Equals(filesWrittenMatch.Groups["value"].Value, "YES", StringComparison.OrdinalIgnoreCase);
        }

        var requestIdMatch = RequestIdLineRegex.Match(text);
        var requestId = requestIdMatch.Success ? requestIdMatch.Groups["value"].Value : null;

        return new CodeEditorMarkdownSummary(
            success,
            safeToApply,
            filesWritten,
            requestId,
            ExtractBulletSection(text, "## Changed files"),
            ExtractFailedOperationIds(text));
    }

    private static List<string> ExtractBulletSection(string text, string heading)
    {
        var section = ExtractSection(text, heading);
        if (section is null)
        {
            return [];
        }

        var items = new List<string>();
        foreach (var rawLine in section.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.StartsWith("- ", StringComparison.Ordinal))
            {
                items.Add(line[2..].Trim());
            }
        }

        return items;
    }

    private static List<string> ExtractFailedOperationIds(string text)
    {
        var section = ExtractSection(text, "## Failed operations");
        if (section is null)
        {
            return [];
        }

        var ids = new List<string>();
        foreach (Match match in Regex.Matches(section, @"^###\s*(?<id>.+)$", RegexOptions.Multiline))
        {
            ids.Add(match.Groups["id"].Value.Trim());
        }

        return ids;
    }

    private static string? ExtractSection(string text, string heading)
    {
        var startIndex = text.IndexOf(heading, StringComparison.Ordinal);
        if (startIndex < 0)
        {
            return null;
        }

        var contentStart = startIndex + heading.Length;
        var nextHeadingIndex = text.IndexOf("\n## ", contentStart, StringComparison.Ordinal);
        return nextHeadingIndex < 0
            ? text[contentStart..]
            : text[contentStart..nextHeadingIndex];
    }
}
