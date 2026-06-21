using IEWorkbench.Core.Models;
using IEWorkbench.Core.Requests;
using IEWorkbench.Core.Services;
using Mediator;

namespace IEWorkbench.Infrastructure.Handlers;

public sealed class RunGitWorkflowRequestHandler(GitWorkflowService gitWorkflowService)
    : IRequestHandler<RunGitWorkflowRequest, GitWorkflowResult>
{
    public async ValueTask<GitWorkflowResult> Handle(RunGitWorkflowRequest request, CancellationToken cancellationToken)
    {
        return await gitWorkflowService.RunAsync(
            request.RepositoryRoot,
            request.Mode,
            request.CommitMessage,
            cancellationToken);
    }
}
