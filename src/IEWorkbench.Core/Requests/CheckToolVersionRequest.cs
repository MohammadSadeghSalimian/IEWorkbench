using IEWorkbench.Core.Models;
using Mediator;

namespace IEWorkbench.Core.Requests;

public sealed record CheckToolVersionRequest(ToolCommandRequest Command) : IRequest<ToolVersionInfo>;
