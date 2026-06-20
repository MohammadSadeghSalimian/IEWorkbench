using IEWorkbench.Core.Models;
using Mediator;

namespace IEWorkbench.Core.Requests;

public sealed record RunInspectorCommandRequest(ToolCommandRequest Command) : IRequest<ToolCommandResult>;
