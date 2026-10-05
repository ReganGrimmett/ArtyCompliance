using Arty.Application.Artimation.Workflow;
using Arty.Infrastructure.Artimation.Runner;

namespace Arty.Artimation.WindowsRunner;

public sealed class WindowsNativeAttemptExecutorFactory(Guid targetMachineId) : IArtimationNativeAttemptExecutorFactory,IArtimationRecipeTestExecutorFactory
{
    public Task<IArtimationNativeAttemptExecutor> CreateAsync(ArtimationRunnerClaimControl lease, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (targetMachineId == Guid.Empty) throw new ArtimationRunnerHostException("artimation.runner.host.configuration_invalid");
        return Task.FromResult<IArtimationNativeAttemptExecutor>(new Executor(new WindowsWorkflowActionAdapter(), targetMachineId));
    }
    public Task<IArtimationNativeAttemptExecutor> CreateTestAsync(ArtimationRecipeTestLease lease,CancellationToken ct=default)
    {
        ct.ThrowIfCancellationRequested();if(targetMachineId==Guid.Empty||lease.TargetMachineId!=targetMachineId)throw new ArtimationRunnerHostException("artimation.runner.host.test_lease_invalid");
        return Task.FromResult<IArtimationNativeAttemptExecutor>(new Executor(new WindowsWorkflowActionAdapter(),targetMachineId));
    }
    private sealed class Executor(WindowsWorkflowActionAdapter adapter, Guid machine) : IArtimationNativeAttemptExecutor
    {
        public Task<ArtimationNativeActionResult> ExecuteAsync(ArtimationNativeActionRequest request, CancellationToken cancellationToken = default) =>
            adapter.ExecuteAsync(request, machine, cancellationToken);
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}