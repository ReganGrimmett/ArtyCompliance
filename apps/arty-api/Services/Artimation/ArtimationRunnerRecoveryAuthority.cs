using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

internal sealed class ArtimationRunnerRecoveryAuthority(IArtimationConnectionControlPlaneScopeFactory controlPlanes)
{
    internal async Task RequireCurrentAsync(ArtimationRunnerWorkloadClaimPin pin, ArtimationRunnerWorkloadPrincipal principal,
        ArtimationJob job, ArtimationJobAttempt attempt, ArtimationRunnerRecoveryRequest envelope, CancellationToken ct, bool requireLatestAttempt = true)
    {
        var binding = job.ExecutionBinding; var runner = pin.Registration;
        if (binding is null || binding.TargetOrganizationId != job.TargetOrganizationId || binding.Id != job.ExecutionBindingId ||
            binding.ExecutionId != job.ExecutionId || binding.CorrelationId != job.CorrelationId || binding.AssessmentId != job.AssessmentId ||
            binding.BindingFingerprint != job.BindingFingerprint || ArtimationExecutionBindingFingerprint.Compute(binding) != binding.BindingFingerprint ||
            binding.RunnerType != job.RunnerType || binding.CloudEnvironment != job.CloudEnvironment ||
            binding.ExecutablePlanFingerprint != job.ExecutablePlanFingerprint || binding.ExecutablePlanSchemaVersion != job.ExecutablePlanSchemaVersion ||
            binding.WorkflowCompatibilityMode != job.WorkflowCompatibilityMode || attempt.JobId != job.Id ||
            (requireLatestAttempt ? attempt.AttemptNumber != job.AttemptCount : attempt.AttemptNumber < 1 || attempt.AttemptNumber > job.AttemptCount) || attempt.WorkloadBindingId != pin.BindingId ||
            attempt.WorkloadIdentityFingerprint != pin.IdentityFingerprint || attempt.RunnerInstanceId != runner.RunnerInstanceId ||
            attempt.LeaseToken == Guid.Empty || attempt.RunnerApplicationVersion != envelope.ApplicationVersion ||
            attempt.RunnerBuildSha256 != envelope.BuildSha256 || envelope.ProtocolVersion != runner.ProtocolVersion ||
            envelope.ApplicationVersion != runner.ApplicationVersion || envelope.BuildSha256 != runner.BuildSha256 ||
            !ArtimationOrchestrationRules.IsRunnerEligible(runner, binding.ActorOrganizationId, job.TargetOrganizationId,
                binding.AccessPath, binding.RunnerType, binding.CloudEnvironment, DateTime.UtcNow))
            throw ArtimationRunnerLeaseOperationAuthority.Denied();
        await pin.RequireCurrentAsync(runner, ct);
        await using var central = await controlPlanes.OpenAsync(ct);
        var now = DateTime.UtcNow;
        var lease = new ArtimationRunnerLeaseRequest(attempt.LeaseToken, envelope.ProtocolVersion, envelope.ApplicationVersion, envelope.BuildSha256);
        var allowed = ArtimationRunnerWorkloadAuthorityQuery.Select(central.Db, pin, principal, binding, job.Id, attempt.Id,
            lease, requireCapacity: false, privateSourceOwner: null, now);
        var relationships = central.Db.OrganizationRelationships.AsNoTracking().Where(value =>
            value.SourceOrganizationId == runner.ScopeOrganizationId && value.TargetOrganizationId == job.TargetOrganizationId &&
            value.RelationshipType == Arty.Domain.Security.OrganizationRelationshipType.ProviderClient && value.IsActive &&
            value.RevokedAtUtc == null && value.EffectiveFromUtc <= now && (value.ExpiresAtUtc == null || value.ExpiresAtUtc > now));
        // One final central statement retains current binding/registry/IdP/Target/scope
        // without original User/grant/source or active capacity. Expiration is the cleanup input.
        var snapshot = await allowed.Select(value => new
        {
            HeartbeatExpiresAtUtc = value.RunnerRegistration.LastHeartbeatAtUtc.AddMinutes(2),
            RelationshipExpiresAtUtc = runner.ScopeType == ArtimationRunnerScopes.Provider
                ? relationships.Select(relationship => relationship.ExpiresAtUtc).Min() : null
        }).SingleOrDefaultAsync(ct);
        var returnedAt = DateTime.UtcNow;
        if (snapshot is null || snapshot.HeartbeatExpiresAtUtc.Kind != DateTimeKind.Utc || snapshot.HeartbeatExpiresAtUtc <= returnedAt ||
            snapshot.RelationshipExpiresAtUtc is DateTime expiry && (expiry.Kind != DateTimeKind.Utc || expiry <= returnedAt))
            throw ArtimationRunnerLeaseOperationAuthority.Denied();
        ct.ThrowIfCancellationRequested();
    }
}