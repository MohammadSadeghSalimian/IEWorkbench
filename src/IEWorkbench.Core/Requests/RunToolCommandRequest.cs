using IEWorkbench.Core.Models;
using Mediator;

namespace IEWorkbench.Core.Requests;

public sealed record RunToolCommandRequest(ToolCommandRequest Command) : IRequest<ToolCommandResult>;
