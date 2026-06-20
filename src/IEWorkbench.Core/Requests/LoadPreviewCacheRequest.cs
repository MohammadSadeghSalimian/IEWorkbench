using IEWorkbench.Core.Models;
using Mediator;

namespace IEWorkbench.Core.Requests;

public sealed record LoadPreviewCacheRequest(ToolCommandRequest Command) : IRequest<IReadOnlyList<PreviewCacheEntry>>;
