using Arty.Application.Artimation.Workflow;
using Arty.Infrastructure.Artimation.Runner;

namespace Arty.Artimation.WebRunner;

public sealed class WebNativeAttemptExecutorFactory(bool allowInteractiveMicrosoftAuthentication = false) : IArtimationNativeAttemptExecutorFactory,IArtimationRecipeTestExecutorFactory,IArtimationLiveRecordingExecutorFactory
{
    public Task<IArtimationNativeAttemptExecutor> CreateAsync(ArtimationRunnerClaimControl lease, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IArtimationNativeAttemptExecutor>(new Executor(new PlaywrightWorkflowSession(allowInteractiveAuthentication:allowInteractiveMicrosoftAuthentication)));
    }
    public Task<IArtimationNativeAttemptExecutor> CreateTestAsync(ArtimationRecipeTestLease lease,CancellationToken ct=default)
    {
        ct.ThrowIfCancellationRequested();return Task.FromResult<IArtimationNativeAttemptExecutor>(new Executor(new PlaywrightWorkflowSession(allowInteractiveAuthentication:allowInteractiveMicrosoftAuthentication)));
    }
    public Task<IArtimationLiveRecordingExecutor> CreateRecordingAsync(Arty.Application.Artimation.Recording.ArtimationRecordingContext context,CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();return Task.FromResult<IArtimationLiveRecordingExecutor>(new PlaywrightLiveRecordingSession(context));
    }
    private sealed class Executor(PlaywrightWorkflowSession session) : IArtimationNativeAttemptExecutor
    {
        public Task<ArtimationNativeActionResult> ExecuteAsync(ArtimationNativeActionRequest request, CancellationToken cancellationToken = default) =>
            session.ExecuteAsync(request, cancellationToken);
        public ValueTask DisposeAsync() => session.DisposeAsync();
    }
}