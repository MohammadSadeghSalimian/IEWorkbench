using IEWorkbench.Core.Models;
using Mediator;

namespace IEWorkbench.Core.Requests;

public sealed record ApplyPreviewRequest(ToolCommandRequest Command) : IRequest<ToolCommandResult>;
