using Arty.Api.Data.Tenant.Entities;
using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

public sealed class ArtimationInvocationEvidenceMaterializationService
{
    private readonly IArtimationConnectionRuntimeTenantScopeFactory _tenants;
    private readonly ArtimationStoredActorAuthority _actors;
    private readonly IArtifactStorageAdmissionScopeFactory _scopes;
    private readonly ArtifactStorageQuotaTenantService _quota;
    private readonly IArtifactObjectStorage _storage;
    private readonly ILogger<ArtimationInvocationEvidenceMaterializationService>? _logger;
    private readonly IArtifactMalwareScanner? _scanner;
    internal ArtimationInvocationEvidenceMaterializationService(IArtimationConnectionRuntimeTenantScopeFactory tenants,
        ArtimationStoredActorAuthority actors, IArtifactStorageAdmissionScopeFactory scopes,
        ArtifactStorageQuotaTenantService quota, IArtifactObjectStorage storage,
        ILogger<ArtimationInvocationEvidenceMaterializationService>? logger = null,
        IArtifactMalwareScanner? scanner = null)
    { _tenants = tenants; _actors = actors; _scopes = scopes; _quota = quota; _storage = storage; _logger = logger; _scanner = scanner; }

    internal async Task<ArtimationEvidenceMaterializationState?> MaterializeAsync(Guid target, Guid jobId, CancellationToken ct)
    {
        try { return await MaterializeCoreAsync(target, jobId, ct); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception error)
        {
            _logger?.LogWarning(error,
                "Artimation evidence materialization is pending recovery for job {JobId} in target {TargetOrganizationId}.",
                jobId, target);
            throw;
        }
    }

    private async Task<ArtimationEvidenceMaterializationState?> MaterializeCoreAsync(Guid target, Guid jobId, CancellationToken ct)
    {
        await using var tenant = await _tenants.OpenAsync(target, ct);
        var db = tenant.Db;
        await using var authority = await ArtimationSucceededEvidenceAuthority.AcquireAsync(db, target, jobId, _actors, ct);
        var descriptors = await ReadOutputsAsync(authority, ct);
        if (descriptors.Count == 0) return null;
        var actor = authority.Job.ExecutionBinding;
        var materializer = new ArtimationEvidenceMaterializationTenantService(db, _storage);
        ArtimationEvidenceMaterializationState prepared;
        await using (var scope = await _scopes.OpenEvidenceAsync(authority, ct))
        {
            await _quota.AcquireBudgetAsync(scope, ct);
            using (var active = db.UseArtifactStorageAdmissionScope(scope))
            {
                prepared = await materializer.PrepareStagedAsync(new(target, jobId, authority.Job.Attempts.Single().Id, descriptors,
                    new DefinitionActorContext(actor.RequestedByUserId, actor.ActorOrganizationId, actor.AccessPath, actor.Designation, actor.AccessGrantId)), ct);
            }
            await scope.SaveAndCommitAsync(ct);
        }
        foreach (var output in prepared.Outputs.Where(x => !x.ArtifactVersionId.HasValue))
        {
            // The context is privately owned and the preceding transaction committed.
            // Clear only clean tracked reads so another consumer's committed progress is reloaded.
            if (db.ChangeTracker.HasChanges()) throw ArtimationSucceededEvidenceAuthority.Invalid();
            db.ChangeTracker.Clear();
            await using var scope = await _scopes.OpenEvidenceAsync(authority, ct);
            await _quota.AcquireBudgetAsync(scope, ct);
            prepared = await materializer.ConsumeStagedOutputAsync(authority, scope, _quota, prepared.MaterializationId, output.OutputId, ct);
            await scope.SaveAndCommitAsync(ct);
        }
        if (_scanner is not null && _scanner is not DisabledArtifactMalwareScanner)
            _ = await SweepScansTargetAsync(target, Math.Clamp(prepared.Outputs.Count, 1, 100), ct);
        return prepared;
    }

    internal async Task<int> SweepScansTargetAsync(Guid target, int limit, CancellationToken token)
    {
        if (_scanner is null || _scanner is DisabledArtifactMalwareScanner) return 0;
        await using var tenant = await _tenants.OpenAsync(target, token);
        var result = await new ArtifactMalwareScanProgressTenantService(tenant.Db, _scanner)
            .SweepAsync(target, limit, token);
        return result.Unavailable;
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Guid, int> SweepOffsets = new();
    internal async Task<int> SweepTargetAsync(Guid target, int limit, int timeoutSeconds, CancellationToken token)
    {
        if (limit is < 1 or > 100 || timeoutSeconds is < 1 or > 120) throw ArtimationSucceededEvidenceAuthority.Invalid();
        if (SweepOffsets.Count > 10000) SweepOffsets.Clear();
        var offset = SweepOffsets.GetOrAdd(target, 0);
        Guid[] jobs;
        await using (var tenant = await _tenants.OpenAsync(target, token))
        {
            jobs = await tenant.Db.ArtimationJobs.AsNoTracking().Where(x => x.TargetOrganizationId == target && x.State == ArtimationJobStates.Succeeded && (x.ExecutionBinding.AssessmentId.HasValue || tenant.Db.Set<ArtifactArtimationOrigin>().Any(o => o.TargetOrganizationId == target && o.ArtifactDefinitionId == x.ExecutionBinding.ArtifactDefinitionId)) &&
                !tenant.Db.ArtimationEvidenceMaterializations.Any(m => m.JobId == x.Id && m.State == ArtimationEvidenceMaterializationStates.Quarantined) &&
                tenant.Db.ArtimationActionInvocations.Any(i => i.JobId == x.Id && i.State == ArtimationInvocationStates.Succeeded &&
                    (i.ActionType == "script.powershell" || i.ActionType == "browser.screenshot" || i.ActionType == "browser.download" || i.ActionType == "browser.extract-table")))
                .OrderBy(x => x.CompletedAtUtc).ThenBy(x => x.Id).Skip(offset).Take(limit).Select(x => x.Id).ToArrayAsync(token);
        }
        // This cursor chooses work fairly; it grants no authority. Restart safely scans
        // durable incomplete materializations again. Every candidate is freshly authorized.
        SweepOffsets[target] = jobs.Length == 0 ? 0 : checked(offset + jobs.Length);
        var unavailable = 0;
        foreach (var job in jobs)
        {
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
            deadline.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
            try { await MaterializeAsync(target, job, deadline.Token); }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
            catch (Exception) { unavailable++; }
        }
        return unavailable;
    }
    private static async Task<IReadOnlyList<ArtimationEvidenceOutputDescriptor>> ReadOutputsAsync(ArtimationSucceededEvidenceAuthority authority, CancellationToken ct)
    {
        var db = authority.Db; var attempt = authority.Job.Attempts.Single().Id;
        var invocations = await db.ArtimationActionInvocations.AsNoTracking().Where(x => x.JobId == authority.Job.Id && x.AttemptId == attempt &&
            x.State == ArtimationInvocationStates.Succeeded && (x.ActionType == "script.powershell" || x.ActionType == "browser.screenshot" ||
                x.ActionType == "browser.download" || x.ActionType == "browser.extract-table"))
            .OrderBy(x => x.StartedAtUtc).ThenBy(x => x.FramePath).Take(ArtimationEvidenceRules.MaximumOutputs + 1).ToArrayAsync(ct);
        if (invocations.Length > ArtimationEvidenceRules.MaximumOutputs) throw ArtimationSucceededEvidenceAuthority.Invalid();
        var outputs = new List<ArtimationEvidenceOutputDescriptor>();
        var stages = new HashSet<Guid>();
        foreach (var invocation in invocations)
        {
            if (invocation.OutputsJson is null || invocation.OutcomeFingerprint != ArtimationInvocationRules.OutcomeFingerprint(true, ArtimationInvocationRules.CanonicalObject(invocation.OutputsJson, 1048576), null, null))
                throw ArtimationSucceededEvidenceAuthority.Invalid();
            using var json = JsonDocument.Parse(invocation.OutputsJson);
            var references = invocation.ActionType == "script.powershell" ? json.RootElement.GetProperty("outputs").EnumerateArray().ToArray() :
                new[] { json.RootElement.GetProperty(invocation.ActionType == "browser.extract-table" ? "table" : "file") };
            foreach (var reference in references)
            {
                var stageId = reference.GetProperty("stageId").GetGuid();
                if (!stages.Add(stageId)) throw ArtimationSucceededEvidenceAuthority.Invalid();
                var historical = await ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(db, authority.Target,
                    new(stageId, reference.GetProperty("receiptFingerprint").GetString()!), ct);
                if (historical.Admission.InvocationId != invocation.Id || historical.Admission.JobId != authority.Job.Id ||
                    historical.Admission.AttemptId != attempt) throw ArtimationSucceededEvidenceAuthority.Invalid();
                var descriptor = historical.Admission.Output;
                using var original = JsonDocument.Parse(descriptor.SourceMetadataJson);
                outputs.Add(descriptor with {
                    OutputKey = "output-" + ArtimationInvocationRules.Hash(invocation.FramePath + "|" + descriptor.OutputKey),
                    SourceMetadataJson = JsonSerializer.Serialize(new { StageId = stageId, historical.ReceiptFingerprint, InvocationId = invocation.Id,
                        invocation.FramePath, OriginalOutputKey = descriptor.OutputKey, Original = original.RootElement.Clone() }) });
            }
        }
        if (outputs.Count == 0) return outputs;
        // The Step176 collection has one canonical requirement Artifact. Preserve the first
        // declared primary in durable execution order; sibling captures remain independent outputs.
        var primary = outputs.FindIndex(x => x.IsPrimary);
        if (primary < 0) throw ArtimationSucceededEvidenceAuthority.Invalid();
        for (var index = 0; index < outputs.Count; index++) outputs[index] = outputs[index] with { IsPrimary = index == primary };
        return ArtimationEvidenceRules.NormalizeOutputs(outputs);
    }
}
