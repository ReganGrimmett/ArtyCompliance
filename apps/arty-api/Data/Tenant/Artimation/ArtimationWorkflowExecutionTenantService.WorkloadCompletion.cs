using Arty.Application.Artimation.Workflow;
namespace Arty.Api.Data.Tenant.Artimation;
public sealed partial class ArtimationWorkflowExecutionTenantService
{
    internal Task<ArtimationPublishedScriptDeliveryFence> AcquirePreparedScriptDeliveriesAsync(TenantDbContext db,
        Guid target, ArtimationInvocationLease lease, IReadOnlyList<ArtimationNativeActionRequest> requests, CancellationToken ct)
    {
        if (_powerShellRuntimeBinder is null) throw new ArtimationJobTenantException(503,
            "artimation.script.runtime.source_authority_unavailable", "Governed Script source authority is temporarily unavailable.");
        return _powerShellRuntimeBinder.AcquirePreparedDeliveriesAsync(db, target, lease, requests, ct);
    }
    internal Task<ArtimationWorkflowAdmissionResult> AdmitNextForWorkloadAsync(TenantDbContext db, Guid target,
        ArtimationInvocationLease lease, Func<CancellationToken, Task> requireWorkload, Func<CancellationToken, Task> requireCommit, CancellationToken cancellationToken = default) =>
        AdmitNextCoreAsync(db, target, lease, requireWorkload, requireCommit, cancellationToken);
    internal Task<ArtimationWorkflowCompletionResult> CompleteForWorkloadAsync(TenantDbContext db, Guid target,
        ArtimationInvocationLease lease, ArtimationNativeActionResult result,
        Func<CancellationToken, Task> requireWorkload, Func<CancellationToken, Task> requireCommit, CancellationToken cancellationToken = default) =>
        CompleteCoreAsync(db, target, lease, result, requireWorkload, requireCommit, cancellationToken);
}