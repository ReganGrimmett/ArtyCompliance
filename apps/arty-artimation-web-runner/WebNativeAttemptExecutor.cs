using Arty.Application.Artimation.Workflow;
using Arty.Infrastructure.Artimation.Runner;

namespace Arty.Artimation.WebRunner;

public sealed class WebNativeAttemptExecutorFactory : IArtimationNativeAttemptExecutorFactory
{
    public Task<IArtimationNativeAttemptExecutor> CreateAsync(ArtimationRunnerClaimControl lease, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IArtimationNativeAttemptExecutor>(new Executor(new PlaywrightWorkflowSession()));
    }
    private sealed class Executor(PlaywrightWorkflowSession session) : IArtimationNativeAttemptExecutor
    {
        public Task<ArtimationNativeActionResult> ExecuteAsync(ArtimationNativeActionRequest request, CancellationToken cancellationToken = default) =>
            session.ExecuteAsync(request, cancellationToken);
        public ValueTask DisposeAsync() => session.DisposeAsync();
    }
}