using IEWorkbench.Core.Models;
using Mediator;

namespace IEWorkbench.Core.Requests;

public sealed record RunGitWorkflowRequest(
    string RepositoryRoot,
    GitWorkflowMode Mode,
    string? CommitMessage) : IRequest<GitWorkflowResult>;
