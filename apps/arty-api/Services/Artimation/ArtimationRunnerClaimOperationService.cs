using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation.Orchestration;

namespace Arty.Api.Services.Artimation;

public sealed record ArtimationRunnerClaimControl(Guid RequestId, Guid TargetOrganizationId, Guid JobId,
    Guid AttemptId, Guid ExecutionId, Guid RunnerInstanceId, int AttemptNumber, string JobState, string AttemptState,
    Guid LeaseToken, DateTime LeaseExpiresAtUtc, int ProtocolVersion, string ApplicationVersion,
    string BuildSha256, int TimeoutSeconds, bool WasReplay);

public sealed class ArtimationRunnerClaimOperationService(ArtimationRunnerWorkloadIdentityResolver identities,
    IArtimationConnectionControlPlaneScopeFactory controlPlanes, IArtimationConnectionRuntimeTenantScopeFactory runtimeTenants,
    ArtimationRunnerLeaseOperationAuthority authority, ArtimationDispatcherTenantService dispatcher,
    IArtimationConnectionExecutionAuthority connections)
{
    internal async Task<ArtimationRunnerClaimControl?> ClaimAsync(HttpContext request, Guid target,
        ArtimationRunnerClaimRequestEnvelope envelope, CancellationToken cancellationToken = default)
    {
        var principal = ArtimationRunnerPrincipalValidator.FromRequest(request) ?? throw ArtimationRunnerLeaseOperationAuthority.Denied();
        var workload = await ArtimationRunnerWorkloadClaimPin.CreateAsync(request, identities, controlPlanes, cancellationToken);
        var proof = ArtimationRunnerWorkloadClaimRequestPin.Create(workload, target, envelope);
        // Target is a selector: actual workload/scope/active Target is checked before opening its canonical database.
        await authority.RequireTargetScopeAsync(workload.Registration, target, cancellationToken);
        ArtimationRunnerRequestDispatchResult claimed;
        await using (var tenant = await runtimeTenants.OpenAsync(target, cancellationToken))
        {
            claimed = await dispatcher.ClaimNextForRequestAsync(tenant.Db, proof,
                (job, attempt, eligible, capacity, token) => authority.RequireClaimAdmissionAsync(workload,
                    principal, job, attempt, eligible, envelope, capacity, token), cancellationToken);
        }
        if (claimed.Lease is null) return null; // No committed request: this NoWork observation is ephemeral.
        var lease = claimed.Lease;
        var transport = new ArtimationRunnerLeaseRequest(lease.LeaseToken, envelope.ProtocolVersion,
            envelope.ApplicationVersion, envelope.BuildSha256);
        // The first claim-owned binding/source transactions have ended. Reopen fresh exact original authority,
        // avoiding a duplicate SHARE lock behind a queued disable while keeping the handoff proof current.
        await using var operation = await authority.OpenAsync(request, target, lease.JobId, lease.AttemptId,
            transport, true, cancellationToken);
        await using var delivery = await ArtimationRunnerOperationConnectionDeliveryFence.AcquireAsync(operation.Db,
            operation.Job.ExecutionBinding, operation.Lease, connections, cancellationToken);
        await operation.RequireCurrentAsync(true, false, cancellationToken);
        ArtimationRunnerClaimRequestFingerprint.RequireReceipt(operation.Attempt, target,
            workload.BindingId, workload.IdentityFingerprint, envelope);
        if (operation.Job.CancellationRequestedAtUtc.HasValue || operation.Attempt.CompletedAtUtc.HasValue ||
            operation.Job.State is not (ArtimationJobStates.Dispatching or ArtimationJobStates.Running) ||
            operation.Attempt.State != operation.Job.State || operation.Attempt.LeaseExpiresAtUtc <= DateTime.UtcNow)
            throw new ArtimationDispatchException(409, "artimation.dispatch.claim_request.settled",
                "This original request already identifies a settled or unavailable lease.");
        // No post-commit denial resets an immutable attempt or releases a lease a simultaneous replay may own.
        // Preserve Dispatching and its bounded capacity for exact request replay/expired-lease recovery.
        cancellationToken.ThrowIfCancellationRequested();
        return new(envelope.RequestId, target, operation.Job.Id, operation.Attempt.Id, operation.Job.ExecutionId,
            operation.Attempt.RunnerInstanceId, operation.Attempt.AttemptNumber, operation.Job.State, operation.Attempt.State,
            operation.Attempt.LeaseToken, operation.Attempt.LeaseExpiresAtUtc, envelope.ProtocolVersion,
            operation.Attempt.RunnerApplicationVersion, operation.Attempt.RunnerBuildSha256, operation.Job.TimeoutSeconds, claimed.WasReplay);
    }
}