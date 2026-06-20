using Mediator;

namespace IEWorkbench.Core.Requests;

public sealed record CopyTextRequest(string Text) : IRequest;
