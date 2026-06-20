using Mediator;

namespace IEWorkbench.Core.Requests;

public sealed record ReadClipboardTextRequest() : IRequest<string>;
