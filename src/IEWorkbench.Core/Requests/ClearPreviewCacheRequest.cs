using IEWorkbench.Core.Models;
using Mediator;

namespace IEWorkbench.Core.Requests;

public sealed record ClearPreviewCacheRequest(ToolCommandRequest Command) : IRequest<ToolCommandResult>;
