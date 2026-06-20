using IEWorkbench.Core.Models;
using Mediator;

namespace IEWorkbench.Core.Requests;

public sealed record RunCodeEditorCommandRequest(ToolCommandRequest Command) : IRequest<ToolCommandResult>;
