using System.Data.Common;
using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

/// <summary>Private source delivery requires exact server-owned target journal and authenticated runner lease provenance.</summary>
public interface IArtimationPublishedScriptRuntimeSourceResolver
{
    Task<ArtimationScriptPublishedSourceState> ResolveAsync(TenantDbContext targetDb, Guid targetOrganizationId,
        ArtimationInvocationLease lease, ArtimationNativeActionRequest request, CancellationToken cancellationToken = default);
    Task RequireDeliveryAsync(TenantDbContext targetDb, Guid targetOrganizationId,
        ArtimationInvocationLease lease, ArtimationNativeActionRequest request, CancellationToken cancellationToken = default);
    async Task RequireDeliveriesAsync(TenantDbContext targetDb, Guid targetOrganizationId,
        ArtimationInvocationLease lease, IReadOnlyList<ArtimationNativeActionRequest> requests, CancellationToken cancellationToken = default)
    {
        foreach (var request in requests) await RequireDeliveryAsync(targetDb, targetOrganizationId, lease, request, cancellationToken);
    }
}

public sealed partial class ArtimationPublishedScriptRuntimeSourceResolver(
    IArtimationConnectionControlPlaneScopeFactory controlPlanes,
    IArtimationConnectionRuntimeTenantScopeFactory runtimeTenants,
    IArtimationScriptContentProtector protector,
    IArtimationConnectionExecutionAuthority connections,
    TimeProvider clock) : IArtimationPublishedScriptRuntimeSourceResolver
{
    private Task<ArtimationConnectionRuntimeTenantScope> OpenPreparedDeliveryOwnerAsync(Guid owner,
        CancellationToken cancellationToken) => runtimeTenants.OpenAsync(owner, cancellationToken);

    public async Task<ArtimationScriptPublishedSourceState> ResolveAsync(TenantDbContext targetDb, Guid targetOrganizationId,
        ArtimationInvocationLease lease, ArtimationNativeActionRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(targetDb);
        ArgumentNullException.ThrowIfNull(lease);
        ArgumentNullException.ThrowIfNull(request);
        try
        {
            var before = await ReadProvenanceAsync(targetDb, targetOrganizationId, lease, request, cancellationToken);
            await RequireOrganizationsAsync(targetOrganizationId, before.Owner, cancellationToken);
            // Canonical identifier-only tenant selection: never change the Target context or derive a database from caller inputs.
            await using var owner = await runtimeTenants.OpenAsync(before.Owner, cancellationToken);
            var source = await new ArtimationScriptTenantService(owner.Db, protector).GetVerifiedPublishedExecutionSourceAsync(
                before.Owner, before.Inputs.ScriptDefinitionId, before.Inputs.ScriptVersionId, cancellationToken);
            if (source.Version.OwnerOrganizationId != before.Owner || source.Version.SourceType != before.Binding.RecipeSourceType ||
                source.Version.ScriptDefinitionId != before.Inputs.ScriptDefinitionId || source.Version.ScriptVersionId != before.Inputs.ScriptVersionId)
                throw Invalid();
            // Canonical database resolution and content unprotect can await private dependency calls. Re-read all live authority afterward.
            var after = await ReadProvenanceAsync(targetDb, targetOrganizationId, lease, request, cancellationToken);
            if (before.Owner != after.Owner || before.Binding.BindingFingerprint != after.Binding.BindingFingerprint ||
                before.Inputs.ScriptDefinitionId != after.Inputs.ScriptDefinitionId || before.Inputs.ScriptVersionId != after.Inputs.ScriptVersionId)
                throw Invalid();
            await RequireOrganizationsAsync(targetOrganizationId, after.Owner, cancellationToken);
            await RequireLivePublicationsAsync(owner.Db, after.Owner, new[] { source.Version }, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            return source;
        }
        catch (OperationCanceledException) { throw; }
        catch (ArtimationJobTenantException) { throw; }
        catch (Exception exception) when (exception is DbException or ArtimationConnectionAuthorityUnavailableException)
        { throw Unavailable(); }
        catch (ArtimationScriptProtectionException exception) { throw exception.StatusCode >= 500 ? Unavailable() : Invalid(); }
        catch (Exception exception) when (exception is ArtimationNotFoundException or ArtimationPolicyException or
            ArtimationValidationException or JsonException or ArgumentException or FormatException or InvalidOperationException or KeyNotFoundException)
        { throw Invalid(); }
    }

    public Task RequireDeliveryAsync(TenantDbContext targetDb, Guid targetOrganizationId,
        ArtimationInvocationLease lease, ArtimationNativeActionRequest request, CancellationToken cancellationToken = default) =>
        RequireDeliveriesAsync(targetDb, targetOrganizationId, lease, new[] { request }, cancellationToken);

    public async Task RequireDeliveriesAsync(TenantDbContext targetDb, Guid targetOrganizationId,
        ArtimationInvocationLease lease, IReadOnlyList<ArtimationNativeActionRequest> requests, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(targetDb);
        ArgumentNullException.ThrowIfNull(lease);
        ArgumentNullException.ThrowIfNull(requests);
        try { await RequireDeliveryCoreAsync(targetDb, targetOrganizationId, lease, requests, cancellationToken); }
        catch (OperationCanceledException) { throw; }
        catch (ArtimationJobTenantException) { throw; }
        catch (Exception exception) when (exception is DbException or ArtimationConnectionAuthorityUnavailableException)
        { throw Unavailable(); }
        catch (ArtimationScriptProtectionException exception) { throw exception.StatusCode >= 500 ? Unavailable() : Invalid(); }
        catch (Exception exception) when (exception is ArtimationNotFoundException or ArtimationPolicyException or
            ArtimationValidationException or JsonException or ArgumentException or FormatException or InvalidOperationException or KeyNotFoundException)
        { throw Invalid(); }
    }

    private async Task RequireDeliveryCoreAsync(TenantDbContext targetDb, Guid targetOrganizationId,
        ArtimationInvocationLease lease, IReadOnlyList<ArtimationNativeActionRequest> requests, CancellationToken cancellationToken)
    {
        if (requests.Count is < 1 or > 128) throw Invalid();
        var provenances = new List<Provenance>();
        foreach (var request in requests)
        {
            if (request is null || request.PowerShell is null || string.IsNullOrEmpty(request.PowerShell.ScriptContentBase64) ||
                request.PowerShell.ScriptContentBase64.Length > 4 * ((ArtimationScriptRules.MaximumScriptBytes + 2) / 3)) throw Invalid();
            provenances.Add(await ReadProvenanceAsync(targetDb, targetOrganizationId, lease, request, cancellationToken));
        }
        var selectedOwner = provenances[0].Owner;
        if (provenances.Any(value => value.Owner != selectedOwner)) throw Invalid();
        await RequireOrganizationsAsync(targetOrganizationId, selectedOwner, cancellationToken);
        // Open the canonical owner once before the final metadata pass. Do not call content unprotect or secret resolution again.
        await using var owner = await runtimeTenants.OpenAsync(selectedOwner, cancellationToken);
        var scripts = new ArtimationScriptTenantService(owner.Db, protector);
        var verified = new Dictionary<Guid, ArtimationScriptPublishedVersionState>();
        for (var index = 0; index < requests.Count; index++)
        {
            var request = requests[index];
            var provenance = provenances[index];
            var bound = request.PowerShell!;
            var source = await scripts.RequireVerifiedPublishedBindingAsync(selectedOwner,
                provenance.Inputs.ScriptDefinitionId, provenance.Inputs.ScriptVersionId,
                new UTF8Encoding(false, true).GetString(Convert.FromBase64String(bound.ScriptContentBase64)), cancellationToken);
            if (source.Version.SourceType != provenance.Binding.RecipeSourceType || source.Version.OwnerOrganizationId != selectedOwner ||
                bound.ConnectionId != provenance.Binding.ConnectionId || bound.ConnectionVersionId != provenance.Binding.ConnectionVersionId ||
                bound.ConnectionFingerprint != provenance.Binding.ConnectionFingerprint || bound.ScriptOwnerOrganizationId != selectedOwner ||
                bound.ScriptDefinitionId != source.Version.ScriptDefinitionId || bound.ScriptVersionId != source.Version.ScriptVersionId ||
                bound.ScriptPublicationFingerprint != source.Version.PublicationFingerprint || bound.ScriptContentSha256 != source.Version.ContentSha256 ||
                bound.RuntimeEngine != source.Version.RuntimeEngine ||
                !SameValue(bound.Parameters, ArtimationPowerShellActionBindingRules.BindParameters(provenance.Inputs, source.Version.Parameters)) ||
                !SameValue(bound.Outputs, source.Version.Outputs) || !SameValue(bound.RequiredModules, source.Version.RequiredModules) ||
                !SameValue(bound.RequiredRunnerCapabilities, source.Version.RequiredRunnerCapabilities)) throw Invalid();
            if (verified.TryGetValue(source.Version.ScriptVersionId, out var previous) && !SameValue(previous, source.Version)) throw Invalid();
            verified[source.Version.ScriptVersionId] = source.Version;
        }
        foreach (var request in requests) _ = await ReadProvenanceAsync(targetDb, targetOrganizationId, lease, request, cancellationToken);
        await RequireOrganizationsAsync(targetOrganizationId, selectedOwner, cancellationToken);
        // All prepared actions are checked together after private dependency awaits, including an earlier Script retired during a later action's bind.
        await RequireLivePublicationsAsync(owner.Db, selectedOwner, verified.Values.ToArray(), cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
    }
    private static async Task RequireLivePublicationsAsync(TenantDbContext db, Guid owner,
        IReadOnlyList<ArtimationScriptPublishedVersionState> versions, CancellationToken cancellationToken)
    {
        var verified = versions.ToDictionary(value => value.ScriptVersionId);
        var ids = verified.Keys.ToArray();
        var live = await db.ArtimationScriptVersions.AsNoTracking().Where(value => ids.Contains(value.Id))
            .Join(db.ArtimationScriptDefinitions.AsNoTracking(), version => version.ScriptDefinitionId, definition => definition.Id,
                (version, definition) => new { Version = version, Definition = definition }).ToListAsync(cancellationToken);
        if (live.Count != ids.Length || live.Any(value =>
        {
            var expected = verified[value.Version.Id];
            return value.Definition.Id != expected.ScriptDefinitionId || value.Definition.OwnerOrganizationId != owner ||
                value.Definition.SourceType != expected.SourceType ||
                value.Definition.Status is not (ArtimationLifecycleStatuses.Draft or ArtimationLifecycleStatuses.Published) ||
                !value.Definition.CurrentPublishedVersionNumber.HasValue || value.Definition.CurrentPublishedVersionNumber < expected.VersionNumber ||
                value.Version.VersionNumber != expected.VersionNumber || value.Version.PublicationFingerprint != expected.PublicationFingerprint ||
                value.Version.ContentSha256 != expected.ContentSha256 || value.Version.ContractFingerprint != expected.ContractFingerprint ||
                value.Version.ValidationSnapshotId != expected.ValidationSnapshotId || value.Version.TestSnapshotId != expected.TestSnapshotId;
        })) throw Invalid();
    }

    private async Task<Provenance> ReadProvenanceAsync(TenantDbContext db, Guid target, ArtimationInvocationLease lease,
        ArtimationNativeActionRequest request, CancellationToken cancellationToken)
    {
        if (target == Guid.Empty || lease.JobId == Guid.Empty || lease.AttemptId == Guid.Empty || lease.RunnerInstanceId == Guid.Empty ||
            lease.LeaseToken == Guid.Empty || request.InvocationId == Guid.Empty || request.InvocationConcurrencyToken == Guid.Empty ||
            request.TargetOrganizationId != target || request.AttemptId != lease.AttemptId || request.RunnerInstanceId != lease.RunnerInstanceId ||
            request.ActionType != "script.powershell" || request.ActionVersion != 1 || request.WebDownload is not null) throw Invalid();
        var job = await db.ArtimationJobs.AsNoTracking().SingleOrDefaultAsync(value => value.Id == lease.JobId &&
            value.TargetOrganizationId == target, cancellationToken) ?? throw Invalid();
        var binding = await db.ArtimationExecutionBindings.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == job.ExecutionBindingId && value.TargetOrganizationId == target, cancellationToken) ?? throw Invalid();
        var attempt = await db.ArtimationJobAttempts.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == lease.AttemptId && value.JobId == job.Id, cancellationToken) ?? throw Invalid();
        var invocation = await db.ArtimationActionInvocations.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == request.InvocationId && value.JobId == job.Id && value.AttemptId == attempt.Id, cancellationToken) ?? throw Invalid();
        var now = clock.GetUtcNow().UtcDateTime;
        if (job.State != ArtimationJobStates.Running || job.CancellationRequestedAtUtc.HasValue || !job.StartedAtUtc.HasValue ||
            job.StartedAtUtc > now || attempt.State != ArtimationAttemptStates.Running || attempt.AttemptNumber != job.AttemptCount ||
            attempt.RunnerInstanceId != lease.RunnerInstanceId || attempt.LeaseToken != lease.LeaseToken ||
            attempt.LeaseExpiresAtUtc <= now || !attempt.StartedAtUtc.HasValue || attempt.StartedAtUtc > now ||
            attempt.StartedAtUtc.Value.AddSeconds(job.TimeoutSeconds) <= now || invocation.State != ArtimationInvocationStates.Running ||
            invocation.ConcurrencyToken != request.InvocationConcurrencyToken || invocation.StartedAtUtc > now ||
            invocation.CompletedAtUtc.HasValue || invocation.OutputsJson is not null || invocation.OutcomeFingerprint is not null ||
            invocation.FailureCode is not null || invocation.FailureMessage is not null ||
            invocation.ActionType != request.ActionType || invocation.ActionVersion != request.ActionVersion ||
            binding.ExecutionId != job.ExecutionId || binding.CorrelationId != job.CorrelationId || binding.AssessmentId != job.AssessmentId ||
            binding.BindingFingerprint != job.BindingFingerprint || ArtimationExecutionBindingFingerprint.Compute(binding) != binding.BindingFingerprint ||
            binding.RunnerType != ArtimationRunnerTypes.Windows || binding.RunnerType != job.RunnerType || binding.CloudEnvironment != job.CloudEnvironment ||
            binding.ExecutionId != request.ExecutionId || binding.ActorOrganizationId != request.ActorOrganizationId ||
            binding.AssessmentId != request.AssessmentId || binding.ArtimationDefinitionId != request.ArtimationDefinitionId ||
            binding.ArtimationVersionId != request.ArtimationVersionId || binding.ExecutablePlanSchemaVersion != job.ExecutablePlanSchemaVersion ||
            binding.ExecutablePlanFingerprint != job.ExecutablePlanFingerprint || binding.WorkflowCompatibilityMode != job.WorkflowCompatibilityMode ||
            !SameJson(binding.ExecutablePlanJson, job.ExecutablePlanJson)) throw Invalid();
        if (job.ExecutablePlanJson is null || job.ExecutablePlanFingerprint is null) throw Invalid();
        var plan = ArtimationWorkflowCompiler.ValidateCompiledPlan(job.ExecutablePlanJson, job.ExecutablePlanFingerprint,
            binding.RunnerType, binding.ServiceType);
        if (plan.CompatibilityMode != ArtimationWorkflowCompatibilityModes.TypedGraph || plan.PlanSchemaVersion != job.ExecutablePlanSchemaVersion ||
            plan.CompatibilityMode != job.WorkflowCompatibilityMode || invocation.PlanFingerprint != plan.Fingerprint ||
            invocation.InvocationKey != ArtimationInvocationRules.InvocationKey(job.Id, plan.Fingerprint, invocation.FramePath)) throw Invalid();
        var runtime = ArtimationRuntimeContextRules.Restore(plan, job.SchedulingContractVersion, job.SchedulingLimitsJson,
            job.InitialVariablesJson, job.ExecutionContractFingerprint, job.RuntimeContextFingerprint);
        var node = plan.Nodes.SingleOrDefault(value => value.Id == invocation.NodeId && value.Type == ArtimationWorkflowNodeTypes.Action)
            ?? throw Invalid();
        using var configuration = JsonDocument.Parse(node.ConfigurationJson);
        if (configuration.RootElement.GetProperty("actionType").GetString() != "script.powershell" ||
            configuration.RootElement.GetProperty("actionVersion").GetInt32() != request.ActionVersion) throw Invalid();
        var declared = ArtimationPowerShellActionBindingRules.ParseWorkflowNode(configuration.RootElement);
        if (invocation.InputsJson is null) throw Invalid();
        var persistedInputs = ArtimationInvocationRules.CanonicalObject(invocation.InputsJson, runtime.Limits.MaximumPayloadBytes);
        var requestInputs = ArtimationInvocationRules.CanonicalObject(request.InputsJson, runtime.Limits.MaximumPayloadBytes);
        if (persistedInputs != requestInputs || ArtimationInvocationRules.Hash(persistedInputs) != invocation.InputFingerprint) throw Invalid();
        var inputs = ArtimationPowerShellActionBindingRules.Parse(persistedInputs);
        if (inputs.ScriptOwnerOrganizationId != declared.ScriptOwnerOrganizationId || inputs.ScriptDefinitionId != declared.ScriptDefinitionId ||
            inputs.ScriptVersionId != declared.ScriptVersionId) throw Invalid();
        Guid owner = binding.RecipeSourceType switch
        {
            ArtimationRecipeSourceTypes.Provider when binding.RecipeOwnerOrganizationId.HasValue && binding.RecipeOwnerOrganizationId != Guid.Empty
                => binding.RecipeOwnerOrganizationId.Value,
            ArtimationRecipeSourceTypes.Organization when binding.RecipeOwnerOrganizationId == target => target,
            _ => throw Invalid()
        };
        if (owner != inputs.ScriptOwnerOrganizationId) throw Invalid();
        if (!ArtimationWorkflowActionCatalog.TryGet(request.ActionType, request.ActionVersion, out var descriptor) || descriptor is null)
            throw Invalid();
        var expectedTimeout = configuration.RootElement.TryGetProperty("timeoutSeconds", out var timeout)
            ? timeout.GetInt32() : Math.Min(descriptor.MaximumTimeoutSeconds, runtime.Limits.MaximumExecutionSeconds);
        if (request.TimeoutSeconds != expectedTimeout || request.NotAfterUtc.Kind != DateTimeKind.Utc || request.NotAfterUtc <= now ||
            request.NotAfterUtc > invocation.StartedAtUtc.AddSeconds(expectedTimeout) ||
            request.NotAfterUtc > job.StartedAtUtc.Value.AddSeconds(runtime.Limits.MaximumExecutionSeconds)) throw Invalid();
        var connection = await connections.RequireAsync(db, target, binding.ConnectionId, binding.ConnectionVersionId,
            binding.ConnectionFingerprint, cancellationToken);
        if (connection.Descriptor.ServiceType != binding.ServiceType || connection.Descriptor.CloudEnvironment != binding.CloudEnvironment ||
            !SetEquals(connection.Draft.ApprovedHosts, request.AllowedHosts) || !SetEquals(connection.Draft.ApprovedFileRoots, request.AllowedFileRoots) ||
            !SetEquals(connection.Draft.ApprovedRegistryRoots, request.AllowedRegistryRoots) ||
            request.AllowedFileRoots.Count != 0 || request.AllowedRegistryRoots.Count != 0) throw Invalid();
        return new(binding, inputs, owner);
    }

    private async Task RequireOrganizationsAsync(Guid target, Guid owner, CancellationToken cancellationToken)
    {
        await using var control = await controlPlanes.OpenAsync(cancellationToken);
        var ids = new[] { target, owner }.Distinct().ToArray();
        if (await control.Db.Organizations.AsNoTracking().CountAsync(value => ids.Contains(value.Id) && value.IsActive, cancellationToken) != ids.Length)
            throw Invalid();
    }

    private static bool SetEquals(IReadOnlyList<string> left, IReadOnlyList<string> right) =>
        new HashSet<string>(left, StringComparer.OrdinalIgnoreCase).SetEquals(right);
    private static bool SameValue<TLeft, TRight>(TLeft left, TRight right) =>
        SameJson(JsonSerializer.Serialize(left, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
            JsonSerializer.Serialize(right, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    private static bool SameJson(string? left, string? right) => left is not null && right is not null &&
        ArtimationFingerprint.CanonicalizeJson(left) == ArtimationFingerprint.CanonicalizeJson(right);
    private sealed record Provenance(ArtimationExecutionBinding Binding, ArtimationPowerShellActionInputs Inputs, Guid Owner);
    private static ArtimationJobTenantException Invalid() => new(409, "artimation.script.runtime.source_authority_invalid",
        "The exact published Script and live target invocation authority are unavailable for delivery.");
    private static ArtimationJobTenantException Unavailable() => new(503, "artimation.script.runtime.source_authority_unavailable",
        "Governed Script source authority is temporarily unavailable.");
}