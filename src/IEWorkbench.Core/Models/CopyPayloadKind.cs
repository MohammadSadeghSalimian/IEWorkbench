namespace IEWorkbench.Core.Models;

public enum CopyPayloadKind
{
    Command,
    StandardInput,
    StandardOutput,
    StandardError,
    FullResult,
    RequestId,
    CachePath
}
