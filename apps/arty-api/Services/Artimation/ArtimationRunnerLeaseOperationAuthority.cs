using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Api.Services.Authentication;
using System.Text.Json;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

public sealed record ArtimationRunnerLeaseRequest(Guid LeaseToken, int ProtocolVersion, string ApplicationVersion, string BuildSha256);

/// <summary>Canonical Target selection follows authenticated central runner scope. Route identifiers are selectors only.</summary>
public sealed class ArtimationRunnerLeaseOperationAuthority(
    ArtimationRunnerWorkloadIdentityResolver identities, IArtimationConnectionControlPlaneScopeFactory controlPlanes,
    IArtimationConnectionRuntimeTenantScopeFactory runtimeTenants)
{
    internal async Task<ArtimationRunnerLeaseOperationScope> OpenAsync(HttpContext request, Guid targetOrganizationId,
        Guid jobId, Guid attemptId, ArtimationRunnerLeaseRequest envelope, bool requireCapacity, CancellationToken cancellationToken)
    {
        if (targetOrganizationId == Guid.Empty || jobId == Guid.Empty || attemptId == Guid.Empty || envelope.LeaseToken == Guid.Empty)
            throw Denied();
        var principal = ArtimationRunnerPrincipalValidator.FromRequest(request) ?? throw Denied();
        var pin = await ArtimationRunnerWorkloadClaimPin.CreateAsync(request, identities, controlPlanes, cancellationToken);
        await RequireTargetScopeAsync(pin.Registration, targetOrganizationId, cancellationToken);
        var fence = await pin.AcquireAsync(cancellationToken);
        ArtimationConnectionRuntimeTenantScope? tenant = null;
        try
        {
            // No connection string, database name, owner or tenant factory locator is accepted from transport.
            tenant = await runtimeTenants.OpenAsync(targetOrganizationId, cancellationToken);
            var scope = new ArtimationRunnerLeaseOperationScope(this, pin, fence, tenant,
                principal, targetOrganizationId, jobId, attemptId, envelope);
            await scope.RequireCurrentAsync(requireCapacity, false, cancellationToken);
            return scope;
        }
        catch { if (tenant is not null) await tenant.DisposeAsync(); await fence.DisposeAsync(); throw; }
    }

    internal async Task RequireTargetScopeAsync(ArtimationRunnerDescriptor runner, Guid target, CancellationToken cancellationToken)
    {
        await using var central = await controlPlanes.OpenAsync(cancellationToken);
        var now = DateTime.UtcNow;
        var relationships = central.Db.OrganizationRelationships.AsNoTracking().Where(value =>
            value.SourceOrganizationId == runner.ScopeOrganizationId && value.TargetOrganizationId == target &&
            value.RelationshipType == OrganizationRelationshipType.ProviderClient && value.IsActive &&
            value.RevokedAtUtc == null && value.EffectiveFromUtc <= now && (value.ExpiresAtUtc == null || value.ExpiresAtUtc > now));
        // One final statement selects active Target and exact current scope relationship together.
        // A Provider relationship await must never outlive an earlier separate Target-active observation.
        var selected = await central.Db.Organizations.AsNoTracking().Where(value => value.Id == target && value.IsActive &&
            (runner.ScopeType == ArtimationRunnerScopes.Hosted && runner.ScopeOrganizationId == null ||
                runner.ScopeType == ArtimationRunnerScopes.Organization && runner.ScopeOrganizationId == target ||
                runner.ScopeType == ArtimationRunnerScopes.Provider && runner.ScopeOrganizationId != null && runner.ScopeOrganizationId != target &&
                    central.Db.Organizations.Any(owner => owner.Id == runner.ScopeOrganizationId && owner.IsActive) && relationships.Any()))
            .Select(value => new { value.Id, RelationshipExpiresAtUtc = runner.ScopeType == ArtimationRunnerScopes.Provider
                ? relationships.Select(relationship => relationship.ExpiresAtUtc).Min() : null })
            .SingleOrDefaultAsync(cancellationToken);
        if (selected is null || selected.RelationshipExpiresAtUtc is DateTime expiry &&
            (expiry.Kind != DateTimeKind.Utc || expiry <= DateTime.UtcNow)) throw Denied();
        cancellationToken.ThrowIfCancellationRequested();
    }
    internal async Task<(ArtimationJob Job, ArtimationJobAttempt Attempt)> ReadAsync(
        ArtimationRunnerWorkloadClaimPin pin, ArtimationRunnerWorkloadPrincipal principal, TenantDbContext db, Guid target, Guid jobId, Guid attemptId,
        ArtimationRunnerLeaseRequest envelope, bool requireCapacity, bool requireRunning, Guid? privateSourceOwner, CancellationToken cancellationToken)
    {
        var job = await db.ArtimationJobs.AsNoTracking().Include(value => value.ExecutionBinding)
            .SingleOrDefaultAsync(value => value.Id == jobId && value.TargetOrganizationId == target, cancellationToken) ?? throw Denied();
        var attempt = await db.ArtimationJobAttempts.AsNoTracking().SingleOrDefaultAsync(value => value.Id == attemptId &&
            value.JobId == jobId, cancellationToken) ?? throw Denied();
        var binding = job.ExecutionBinding; var runner = pin.Registration; var now = DateTime.UtcNow;
        if (binding is null || binding.TargetOrganizationId != target || binding.Id != job.ExecutionBindingId ||
            binding.ExecutionId != job.ExecutionId || binding.CorrelationId != job.CorrelationId || binding.AssessmentId != job.AssessmentId ||
            binding.BindingFingerprint != job.BindingFingerprint || ArtimationExecutionBindingFingerprint.Compute(binding) != binding.BindingFingerprint ||
            binding.RunnerType != job.RunnerType || binding.CloudEnvironment != job.CloudEnvironment ||
            binding.ExecutablePlanFingerprint != job.ExecutablePlanFingerprint || binding.ExecutablePlanSchemaVersion != job.ExecutablePlanSchemaVersion ||
            binding.WorkflowCompatibilityMode != job.WorkflowCompatibilityMode ||
            attempt.WorkloadBindingId != pin.BindingId || attempt.WorkloadIdentityFingerprint != pin.IdentityFingerprint ||
            attempt.RunnerInstanceId != runner.RunnerInstanceId || attempt.LeaseToken != envelope.LeaseToken ||
            attempt.AttemptNumber != job.AttemptCount || attempt.LeaseExpiresAtUtc <= now ||
            envelope.ProtocolVersion != ArtimationProtocol.CurrentVersion || runner.ProtocolVersion != envelope.ProtocolVersion ||
            envelope.ApplicationVersion != attempt.RunnerApplicationVersion || envelope.BuildSha256 != attempt.RunnerBuildSha256 ||
            runner.ApplicationVersion != attempt.RunnerApplicationVersion || runner.BuildSha256 != attempt.RunnerBuildSha256 ||
            !ArtimationOrchestrationRules.IsRunnerEligible(runner, binding.ActorOrganizationId, target, binding.AccessPath,
                binding.RunnerType, binding.CloudEnvironment, now)) throw Denied();
        if (requireRunning && (job.State != ArtimationJobStates.Running || attempt.State != ArtimationAttemptStates.Running ||
            job.CancellationRequestedAtUtc.HasValue || !attempt.StartedAtUtc.HasValue ||
            attempt.StartedAtUtc.Value.AddSeconds(job.TimeoutSeconds) <= now)) throw Denied();

        await RequireCentralAuthorityAsync(pin, principal, binding, jobId, attemptId, envelope,
            requireCapacity, privateSourceOwner, cancellationToken);
        // Pure checks only after the joined central statement. No saved permission set or before-await descriptor authorizes return.
        now = DateTime.UtcNow;
        if (attempt.LeaseExpiresAtUtc <= now || requireRunning && attempt.StartedAtUtc!.Value.AddSeconds(job.TimeoutSeconds) <= now) throw Denied();
        cancellationToken.ThrowIfCancellationRequested();
        return (job, attempt);
    }

    // Shared by persisted lease operations and the unsaved server-owned claim candidate.
    // The caller verifies the immutable Target/Binding/Attempt pins before this one final central statement.
    private async Task RequireCentralAuthorityAsync(ArtimationRunnerWorkloadClaimPin pin,
        ArtimationRunnerWorkloadPrincipal principal, ArtimationExecutionBinding binding, Guid jobId, Guid attemptId,
        ArtimationRunnerLeaseRequest envelope, bool requireCapacity, Guid? privateSourceOwner, CancellationToken cancellationToken)
    {
        var runner = pin.Registration; var target = binding.TargetOrganizationId; var now = DateTime.UtcNow;
        // This preliminary policy reload may await. The final statement below rereads Actor, role, Target,
        // workload registration/IdP and capacity together, so revocation during these awaits cannot survive it.
        try { await pin.RequireCurrentAsync(runner, cancellationToken); }
        catch (ArtimationRunnerWorkloadException) { throw Denied(); }
        await using var central = await controlPlanes.OpenAsync(cancellationToken);
        now = DateTime.UtcNow;
        var clouds = JsonSerializer.Serialize(runner.AllowedCloudEnvironments);
        var directoryTenant = principal.TenantId.ToString("D");
        var authorityBindings = central.Db.ArtimationRunnerWorkloadBindings.AsNoTracking().Where(value =>
            value.Id == pin.BindingId && value.IsEnabled && value.DisabledAtUtc == null &&
            value.AuthorityProfileKey == principal.AuthorityProfileKey && value.Issuer == principal.Issuer &&
            value.TenantId == principal.TenantId && value.ServicePrincipalObjectId == principal.ServicePrincipalObjectId &&
            value.ApplicationId == principal.ApplicationId && value.RunnerRegistrationId == runner.Id &&
            value.RunnerRegistration.IsEnabled && value.RunnerRegistration.RunnerInstanceId == runner.RunnerInstanceId &&
            value.RunnerRegistration.RunnerType == runner.RunnerType && value.RunnerRegistration.ScopeType == runner.ScopeType &&
            value.RunnerRegistration.ScopeOrganizationId == runner.ScopeOrganizationId &&
            value.RunnerRegistration.ApplicationVersion == runner.ApplicationVersion && value.RunnerRegistration.BuildSha256 == runner.BuildSha256 &&
            value.RunnerRegistration.ProtocolVersion == envelope.ProtocolVersion && value.RunnerRegistration.MaxConcurrentJobs == runner.MaxConcurrentJobs &&
            value.RunnerRegistration.AllowedCloudEnvironmentsJson == clouds && value.RunnerRegistration.LastHeartbeatAtUtc >= now.AddMinutes(-2) &&
            (runner.ScopeType == ArtimationRunnerScopes.Hosted
                ? value.OrganizationIdentityProviderId == null && value.RunnerRegistration.ScopeOrganizationId == null
                : value.OrganizationIdentityProvider != null && value.OrganizationIdentityProvider.IsEnabled &&
                    value.OrganizationIdentityProvider.Organization.IsActive &&
                    value.OrganizationIdentityProvider.OrganizationId == runner.ScopeOrganizationId &&
                    value.OrganizationIdentityProvider.ProviderType == IdentityProviderType.MicrosoftEntra &&
                    value.OrganizationIdentityProvider.ExternalTenantId == directoryTenant && value.OrganizationIdentityProvider.Issuer == principal.Issuer) &&
            central.Db.Organizations.Any(organization => organization.Id == target && organization.IsActive) &&
            (privateSourceOwner == null || central.Db.Organizations.Any(organization => organization.Id == privateSourceOwner && organization.IsActive)) &&
            (runner.ScopeType == ArtimationRunnerScopes.Hosted ||
                runner.ScopeType == ArtimationRunnerScopes.Organization && runner.ScopeOrganizationId == target ||
                runner.ScopeType == ArtimationRunnerScopes.Provider && runner.ScopeOrganizationId == binding.ActorOrganizationId &&
                    central.Db.OrganizationRelationships.Any(relationship => relationship.SourceOrganizationId == runner.ScopeOrganizationId &&
                        relationship.TargetOrganizationId == target && relationship.RelationshipType == OrganizationRelationshipType.ProviderClient &&
                        relationship.IsActive && relationship.RevokedAtUtc == null && relationship.EffectiveFromUtc <= now &&
                        (relationship.ExpiresAtUtc == null || relationship.ExpiresAtUtc > now))) &&
            (!requireCapacity || central.Db.ArtimationRunnerCapacityLeases.Any(capacity =>
                capacity.RunnerRegistrationId == runner.Id && capacity.RunnerInstanceId == runner.RunnerInstanceId &&
                capacity.TargetOrganizationId == target && capacity.JobId == jobId && capacity.AttemptId == attemptId &&
                capacity.LeaseToken == envelope.LeaseToken && capacity.ReleasedAtUtc == null && capacity.ExpiresAtUtc > now)));
        var authorityIds = authorityBindings.Select(value => value.Id);
        IQueryable<DateTime> deadlines = authorityBindings.Select(value => value.RunnerRegistration.LastHeartbeatAtUtc.AddMinutes(2));
        if (requireCapacity) deadlines = deadlines.Concat(central.Db.ArtimationRunnerCapacityLeases.AsNoTracking().Where(capacity =>
            capacity.RunnerRegistrationId == runner.Id && capacity.RunnerInstanceId == runner.RunnerInstanceId &&
            capacity.TargetOrganizationId == target && capacity.JobId == jobId && capacity.AttemptId == attemptId &&
            capacity.LeaseToken == envelope.LeaseToken && capacity.ReleasedAtUtc == null && capacity.ExpiresAtUtc > now)
            .Select(capacity => capacity.ExpiresAtUtc));
        await RequireActorAsync(central.Db, binding, runner, now, authorityIds, deadlines, cancellationToken);
    }

    internal async Task RequireClaimAdmissionAsync(ArtimationRunnerWorkloadClaimPin pin,
        ArtimationRunnerWorkloadPrincipal principal, ArtimationJob job, ArtimationJobAttempt attempt,
        ArtimationRunnerDescriptor eligibleRunner, ArtimationRunnerClaimRequestEnvelope request,
        bool requireCapacity, CancellationToken cancellationToken)
    {
        var binding = job.ExecutionBinding; var runner = pin.Registration; var now = DateTime.UtcNow;
        if (binding is null || binding.TargetOrganizationId != job.TargetOrganizationId || binding.Id != job.ExecutionBindingId ||
            binding.ExecutionId != job.ExecutionId || binding.CorrelationId != job.CorrelationId || binding.AssessmentId != job.AssessmentId ||
            binding.BindingFingerprint != job.BindingFingerprint || ArtimationExecutionBindingFingerprint.Compute(binding) != binding.BindingFingerprint ||
            binding.RunnerType != job.RunnerType || binding.CloudEnvironment != job.CloudEnvironment ||
            binding.ExecutablePlanFingerprint != job.ExecutablePlanFingerprint || binding.ExecutablePlanSchemaVersion != job.ExecutablePlanSchemaVersion ||
            binding.WorkflowCompatibilityMode != job.WorkflowCompatibilityMode || attempt.JobId != job.Id ||
            attempt.WorkloadBindingId != pin.BindingId || attempt.WorkloadIdentityFingerprint != pin.IdentityFingerprint ||
            attempt.RunnerInstanceId != runner.RunnerInstanceId || attempt.RunnerInstanceId != eligibleRunner.RunnerInstanceId ||
            attempt.LeaseToken == Guid.Empty || attempt.LeaseExpiresAtUtc <= now ||
            request.ProtocolVersion != runner.ProtocolVersion || request.ApplicationVersion != attempt.RunnerApplicationVersion ||
            request.BuildSha256 != attempt.RunnerBuildSha256 || runner.ApplicationVersion != attempt.RunnerApplicationVersion ||
            runner.BuildSha256 != attempt.RunnerBuildSha256 || job.CancellationRequestedAtUtc.HasValue ||
            !ArtimationOrchestrationRules.IsRunnerEligible(runner, binding.ActorOrganizationId, job.TargetOrganizationId,
                binding.AccessPath, binding.RunnerType, binding.CloudEnvironment, now)) throw Denied();
        ArtimationRunnerClaimRequestFingerprint.RequireReceipt(attempt, job.TargetOrganizationId, pin.BindingId, pin.IdentityFingerprint, request);
        var envelope = new ArtimationRunnerLeaseRequest(attempt.LeaseToken, request.ProtocolVersion, request.ApplicationVersion, request.BuildSha256);
        await RequireCentralAuthorityAsync(pin, principal, binding, job.Id, attempt.Id, envelope, requireCapacity, null, cancellationToken);
        // No asynchronous work or expensive plan validation follows the final joined query/deadline checks.
        now = DateTime.UtcNow;
        if (attempt.LeaseExpiresAtUtc <= now || attempt.StartedAtUtc is DateTime started && started.AddSeconds(job.TimeoutSeconds) <= now) throw Denied();
        cancellationToken.ThrowIfCancellationRequested();
    }
    private static async Task RequireActorAsync(ArtyDbContext db, ArtimationExecutionBinding binding,
        ArtimationRunnerDescriptor runner, DateTime now, IQueryable<Guid> authorityIds, IQueryable<DateTime> authorityDeadlines, CancellationToken cancellationToken)
    {
        if (binding.RequestedByUserId is not Guid userId || userId == Guid.Empty ||
            (runner.ScopeType == ArtimationRunnerScopes.Provider && runner.ScopeOrganizationId != binding.ActorOrganizationId)) throw Denied();
        // Only verified immutable Binding pins select this shared identifier-only reader. No transport Actor, role,
        // saved permission set or synthetic HTTP human CurrentSecurityContext participates in workload authority.
        bool requiresScript;
        try { requiresScript = RequiresScript(binding); }
        catch (ArtimationValidationException) { throw Denied(); }
        var snapshot = await ArtimationPersistedActorAuthorityReader.ReadBoundedGuardedAtAsync(db,
            new(userId, binding.ActorOrganizationId, binding.TargetOrganizationId, binding.AssessmentId,
                binding.AccessPath, binding.Designation, binding.AccessGrantId), now, authorityIds, authorityDeadlines, cancellationToken);
        if (snapshot is null) throw Denied();
        try { ArtimationRunAdmissionAuthority.Require(snapshot.Context, binding.TargetOrganizationId, binding.AssessmentId, requiresScript); }
        catch (UnauthorizedAccessException) { throw Denied(); }
        var returnedAt = DateTime.UtcNow;
        if (snapshot.AuthorityExpiresAtUtc <= returnedAt ||
            snapshot.GrantExpiresAtUtc is DateTime grantExpiry && grantExpiry <= returnedAt ||
            snapshot.RelationshipExpiresAtUtc is DateTime relationshipExpiry && relationshipExpiry <= returnedAt) throw Denied();
    }
    private static bool RequiresScript(ArtimationExecutionBinding binding)
    {
        if (binding.ExecutablePlanJson is null || binding.ExecutablePlanFingerprint is null) throw Denied();
        var plan = ArtimationWorkflowCompiler.ValidateCompiledPlan(binding.ExecutablePlanJson,
            binding.ExecutablePlanFingerprint, binding.RunnerType, binding.ServiceType);
        foreach (var node in plan.Nodes)
        {
            using var configuration = JsonDocument.Parse(node.ConfigurationJson);
            if (node.Type == ArtimationWorkflowNodeTypes.Action &&
                configuration.RootElement.TryGetProperty("actionType", out var action) &&
                action.ValueKind == JsonValueKind.String && action.GetString() == "script.powershell") return true;
            if (node.Type == ArtimationWorkflowNodeTypes.Legacy && LegacyContainsScript(configuration.RootElement)) return true;
        }
        return false;
    }
    private static bool LegacyContainsScript(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            if (element.TryGetProperty("actionType", out var action) && action.ValueKind == JsonValueKind.String &&
                action.GetString() == "script.powershell") return true;
            return element.EnumerateObject().Any(value => LegacyContainsScript(value.Value));
        }
        return element.ValueKind == JsonValueKind.Array && element.EnumerateArray().Any(LegacyContainsScript);
    }
    internal static ArtimationRunnerWorkloadException Denied() => new(StatusCodes.Status403Forbidden,
        "artimation.runner.operation.denied", "Current original runner lease authority is required.");
}

internal sealed class ArtimationRunnerLeaseOperationScope : IAsyncDisposable
{
    private readonly ArtimationRunnerLeaseOperationAuthority _authority;
    private readonly ArtimationRunnerWorkloadClaimPin _pin;
    private readonly ArtimationRunnerWorkloadPrincipal _principal;
    private readonly ArtimationRunnerWorkloadBindingFence _fence;
    private readonly ArtimationConnectionRuntimeTenantScope _tenant;
    private readonly ArtimationRunnerLeaseRequest _envelope;
    internal Guid Target { get; }
    internal TenantDbContext Db => _tenant.Db;
    internal ArtimationInvocationLease Lease { get; }
    internal ArtimationJob Job { get; private set; } = null!;
    internal ArtimationJobAttempt Attempt { get; private set; } = null!;

    internal ArtimationRunnerLeaseOperationScope(ArtimationRunnerLeaseOperationAuthority authority,
        ArtimationRunnerWorkloadClaimPin pin, ArtimationRunnerWorkloadBindingFence fence,
        ArtimationConnectionRuntimeTenantScope tenant, ArtimationRunnerWorkloadPrincipal principal, Guid target, Guid job, Guid attempt, ArtimationRunnerLeaseRequest envelope)
    {
        _authority = authority; _pin = pin; _principal = principal; _fence = fence; _tenant = tenant; _envelope = envelope; Target = target;
        Lease = new(job, attempt, pin.Registration.RunnerInstanceId, envelope.LeaseToken);
    }
    internal async Task RequireCurrentAsync(bool requireCapacity, bool requireRunning, CancellationToken cancellationToken)
    {
        (Job, Attempt) = await _authority.ReadAsync(_pin, _principal, Db, Target, Lease.JobId, Lease.AttemptId, _envelope,
            requireCapacity, requireRunning, null, cancellationToken);
    }
    internal async Task RequireCurrentForDeliveryAsync(Guid privateSourceOwner, CancellationToken cancellationToken)
    {
        (Job, Attempt) = await _authority.ReadAsync(_pin, _principal, Db, Target, Lease.JobId, Lease.AttemptId, _envelope,
            true, true, privateSourceOwner, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        try { await _tenant.DisposeAsync(); }
        finally { await _fence.DisposeAsync(); }
    }
}