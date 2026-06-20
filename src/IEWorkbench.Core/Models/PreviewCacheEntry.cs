namespace IEWorkbench.Core.Models;

public sealed record PreviewCacheEntry(
    string RequestId,
    DateTimeOffset? CreatedAtUtc,
    string SolutionPath,
    int OperationCount,
    string CachePath);
