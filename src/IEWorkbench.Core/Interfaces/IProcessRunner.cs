using IEWorkbench.Core.Models;

namespace IEWorkbench.Core.Interfaces;

public interface IProcessRunner
{
    Task<ToolCommandResult> RunAsync(ToolCommandRequest request, CancellationToken cancellationToken = default);
}
