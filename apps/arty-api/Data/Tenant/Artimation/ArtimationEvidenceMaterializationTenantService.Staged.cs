using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationEvidenceMaterializationTenantService
{
    internal async Task<ArtimationEvidenceMaterializationState> ConsumeStagedOutputAsync(ArtimationSucceededEvidenceAuthority authority,
        ArtifactStorageAdmissionScope scope, ArtifactStorageQuotaTenantService quota, Guid materializationId, Guid outputId, CancellationToken ct)
    {
        scope.RequireHeld(); await authority.RequireForCommitAsync(ct);
        var materialization = await _db.ArtimationEvidenceMaterializations.SingleAsync(x => x.Id == materializationId &&
            x.TargetOrganizationId == authority.Target && x.JobId == authority.Job.Id, ct);
        var output = await _db.ArtimationEvidenceOutputs.SingleAsync(x => x.Id == outputId && x.MaterializationId == materialization.Id, ct);
        if (output.ArtifactVersionId.HasValue) return await StateAsync(materialization.Id, ct);
        if (output.UploadSessionId.HasValue) throw ArtimationSucceededEvidenceAuthority.Invalid();
        using var source = System.Text.Json.JsonDocument.Parse(output.SourceMetadataJson);
        var stageId = source.RootElement.GetProperty("StageId").GetGuid();
        var observed = await _db.ArtifactStorageAdmissionReservations.AsNoTracking().SingleAsync(x =>
            x.TargetOrganizationId == authority.Target && x.InvocationOutputStageId == stageId, ct);
        var reservation = await quota.LoadForSettlementAsync(scope, observed.Id, observed.ConcurrencyToken, ct);
        var bindingOrigin = await ArtifactArtimationOriginAuthority.RequireAsync(_db, authority.Target,
            authority.Job.ExecutionBinding.ArtifactDefinitionId, materialization.AssessmentId, ct, fence: true);
        if (bindingOrigin != materialization.OriginArtifactId || materialization.AssessmentId != authority.Job.ExecutionBinding.AssessmentId)
            throw ArtimationSucceededEvidenceAuthority.Invalid();
        if (_db.Database.IsRelational())
            await _db.Database.ExecuteSqlRawAsync("SELECT 1 FROM artifacts WHERE \"Id\" = {0} FOR UPDATE", [output.ArtifactId], ct);
        var artifact = await _db.Artifacts.SingleAsync(x => x.Id == output.ArtifactId && !x.IsDeleted && !x.IsArchived, ct);
        if (artifact.OwnerOrganizationId != authority.Target || artifact.OwnershipKind != "Organization" ||
            !IsArtifactScopeValid(artifact, output.IsPrimary, bindingOrigin, materialization.AssessmentId))
            throw ArtimationSucceededEvidenceAuthority.Invalid();
        var latest = await _db.ArtifactVersions.Where(x => x.ArtifactId == artifact.Id).MaxAsync(x => (int?)x.VersionNumber, ct) ?? 0;
        var settings = await _db.Set<ArtifactEvidenceGovernanceSettings>().AsNoTracking().SingleOrDefaultAsync(x =>
            x.Id == ArtifactEvidenceGovernanceSettings.SingletonId, ct);
        var releaseGateRequired = settings?.HoldArtimationEvidenceForSecurityClearance ?? true;
        var defaultRetentionDays = settings?.DefaultRetentionDays;
        if (!releaseGateRequired && defaultRetentionDays.HasValue &&
            (defaultRetentionDays.Value <= 0 || defaultRetentionDays.Value > 36500))
            throw ArtimationSucceededEvidenceAuthority.Invalid();
        var storageState = releaseGateRequired ? ArtifactStorageStates.Quarantined : ArtifactStorageStates.Released;
        var now = ArtimationInvocationOutputRules.Microseconds(DateTime.UtcNow);
        var version = new ArtifactVersion { ArtifactId = artifact.Id, VersionNumber = checked(latest + 1),
            LifecycleState = ArtifactVersionLifecycleStates.Draft, StorageState = storageState,
            FileName = output.FileName, ContentType = output.ContentType, FileSizeBytes = output.ExpectedBytes, Sha256Hash = output.ExpectedSha256,
            EvidenceObservedAtUtc = output.ObservedAtUtc, CreatedBy = authority.Job.ExecutionBinding.RequestedByUserId?.ToString(), CreatedAtUtc = now };
        var proof = await ArtifactStorageVerifiedConsumption.CreateAsync(authority, reservation, output, version.Id, ct);
        version.StorageObjectKey = proof.Identity.ObjectKey; version.ObjectVersion = proof.Receipt.Object.ObjectVersionId;
        version.ProvenanceJson = ArtimationFingerprint.CanonicalizeJson(System.Text.Json.JsonSerializer.Serialize(new { Source = "ArtimationInvocationReceipt", StageId = stageId,
            proof.Receipt.ReceiptFingerprint, proof.Identity.BindingId, proof.Identity.BindingFingerprint }));
        _db.ArtifactVersions.Add(version);
        _db.ArtifactFiles.Add(new() { ArtifactVersionId = version.Id, Ordinal = 1, FileName = version.FileName,
            ContentType = version.ContentType, StorageObjectKey = version.StorageObjectKey, ObjectVersion = version.ObjectVersion,
            FileSizeBytes = version.FileSizeBytes, Sha256Hash = version.Sha256Hash, StorageState = version.StorageState, CreatedAtUtc = now });
        artifact.CurrentVersionId = version.Id; artifact.Status = ArtifactLifecycleStates.Pending; artifact.UpdatedAtUtc = now; artifact.ConcurrencyToken = Guid.NewGuid();
        var binding = authority.Job.ExecutionBinding;
        var scan = new ArtifactMalwareScan { OrganizationId = authority.Target, AssessmentId = materialization.AssessmentId,
            ArtifactId = artifact.Id, ArtifactVersionId = version.Id, AttemptNumber = 1, Status = ArtifactMalwareScanStates.Pending,
            ReleaseGateRequired = releaseGateRequired, RequestedByUserId = binding.RequestedByUserId,
            ActorOrganizationId = binding.ActorOrganizationId, AccessPath = binding.AccessPath, Designation = binding.Designation,
            AccessGrantId = binding.AccessGrantId, RequestedAtUtc = now, ConcurrencyToken = Guid.NewGuid() };
        _db.ArtifactMalwareScans.Add(scan);
        if (!releaseGateRequired)
        {
            _db.ArtifactStorageStateTransitions.Add(new() { OrganizationId = authority.Target,
                AssessmentId = materialization.AssessmentId, ArtifactId = artifact.Id, ArtifactVersionId = version.Id,
                ArtifactMalwareScanId = scan.Id, FromState = ArtifactStorageStates.Quarantined,
                ToState = ArtifactStorageStates.Released, ReasonCode = "artimation_admin_immediate_release",
                UserId = binding.RequestedByUserId, ActorOrganizationId = binding.ActorOrganizationId,
                AccessPath = binding.AccessPath, Designation = binding.Designation, AccessGrantId = binding.AccessGrantId,
                MetadataJson = System.Text.Json.JsonSerializer.Serialize(new { SecurityClearanceRequired = false }), OccurredAtUtc = now });
            _db.Set<ArtifactEvidenceRetentionPolicy>().Add(new() { AssessmentId = materialization.AssessmentId,
                ArtifactId = artifact.Id, ArtifactVersionId = version.Id,
                RetainUntilUtc = defaultRetentionDays.HasValue ? now.AddDays(defaultRetentionDays.Value) : null,
                LegalHold = false, UpdatedByUserId = binding.RequestedByUserId, UpdatedAtUtc = now,
                ConcurrencyToken = Guid.NewGuid() });
        }
        _db.ArtifactLifecycleEvents.Add(new() { AssessmentId = materialization.AssessmentId, ArtifactId = artifact.Id, ArtifactVersionId = version.Id,
            EventType = releaseGateRequired ? "artifact.artimation.quarantined" : "artifact.artimation.released", NewState = version.StorageState,
            UserId = binding.RequestedByUserId, ActorOrganizationId = binding.ActorOrganizationId, AccessPath = binding.AccessPath,
            Designation = binding.Designation, AccessGrantId = binding.AccessGrantId,
            MetadataJson = System.Text.Json.JsonSerializer.Serialize(new { materialization.Id, output.OutputKey, StageId = stageId,
                version.VersionNumber, version.FileSizeBytes, version.Sha256Hash, SecurityClearanceRequired = releaseGateRequired }), OccurredAtUtc = now });
        await AssociateCanonicalWorkspaceAsync(authority, materialization, artifact, now, ct);
        quota.Consume(scope, reservation, version, proof, now);
        using var active = _db.UseArtifactStorageAdmissionScope(scope);
        return await AssociateVersionAsync(materialization, output, version, ct);
    }
    private async Task AssociateCanonicalWorkspaceAsync(ArtimationSucceededEvidenceAuthority authority,
        ArtimationEvidenceMaterialization materialization, Artifact artifact, DateTime now, CancellationToken ct)
    {
        if (artifact.OwnerOrganizationId is { } owner && owner != authority.Target || artifact.OwnershipKind != "Organization" ||
            (artifact.Id != materialization.OriginArtifactId && artifact.AssessmentId != materialization.AssessmentId)) throw ArtimationSucceededEvidenceAuthority.Invalid();
        if (!materialization.AssessmentId.HasValue)
        {
            if (!materialization.OriginArtifactId.HasValue ||
                artifact.Id != materialization.OriginArtifactId && artifact.AssessmentId.HasValue)
                throw ArtimationSucceededEvidenceAuthority.Invalid();
            return; // Organization evidence never manufactures Assessment/objective associations.
        }
        var assessmentId = materialization.AssessmentId.Value;
        var binding = authority.Job.ExecutionBinding;
        var association = await _db.AssessmentArtifactAssociations.SingleOrDefaultAsync(x =>
            x.AssessmentId == materialization.AssessmentId && x.ArtifactId == artifact.Id, ct);
        if (association is null)
        {
            association = new AssessmentArtifactAssociation { AssessmentId = assessmentId,
                ArtifactId = artifact.Id, ArtifactOwnerOrganizationId = authority.Target, OwnershipKindSnapshot = "Organization",
                ArtifactNameSnapshot = artifact.Name, RelationshipType = "AssessmentEvidence", IsActive = true,
                LinkReason = "Automatic Artimation evidence collection", LinkedByUserId = binding.RequestedByUserId!.Value,
                ActorOrganizationId = binding.ActorOrganizationId, AccessPath = binding.AccessPath, Designation = binding.Designation,
                AccessGrantId = binding.AccessGrantId, LinkedAtUtc = now, ConcurrencyToken = Guid.NewGuid() };
            _db.AssessmentArtifactAssociations.Add(association);
        }
        else if (association.ArtifactOwnerOrganizationId != authority.Target || association.OwnershipKindSnapshot != "Organization")
            throw ArtimationSucceededEvidenceAuthority.Invalid();
        // Existing explicit version selections and inactive relationships remain intact.
        // Collection history records the new version separately and never rewrites packages.
        var mappings = await _db.ArtimationEvidenceMappingSnapshots.AsNoTracking().Where(x => x.MaterializationId == materialization.Id).ToArrayAsync(ct);
        if (mappings.Length == 0) throw ArtimationSucceededEvidenceAuthority.Invalid();
        foreach (var mapping in mappings)
        {
            var node = await _db.AssessmentFrameworkNodes.AsNoTracking().SingleOrDefaultAsync(x =>
                x.Id == mapping.AssessmentFrameworkNodeId && x.AssessmentId == materialization.AssessmentId, ct) ?? throw ArtimationSucceededEvidenceAuthority.Invalid();
            if (node.FrameworkVersionId != mapping.FrameworkVersionIdSnapshot || node.LogicalNodeId != mapping.LogicalNodeIdSnapshot)
                throw ArtimationSucceededEvidenceAuthority.Invalid();
            if (await _db.AssessmentObjectiveArtifactAssociations.AnyAsync(x => x.AssessmentArtifactAssociationId == association.Id &&
                x.AssessmentFrameworkNodeId == node.Id, ct)) continue;
            _db.AssessmentObjectiveArtifactAssociations.Add(new() { AssessmentArtifactAssociationId = association.Id,
                AssessmentId = assessmentId, AssessmentFrameworkNodeId = node.Id,
                ParentRequirementNodeId = node.ParentAssessmentNodeId, ObjectiveCodeSnapshot = mapping.CodeSnapshot,
                CreatedByUserId = binding.RequestedByUserId!.Value, ActorOrganizationId = binding.ActorOrganizationId,
                AccessPath = binding.AccessPath, Designation = binding.Designation, AccessGrantId = binding.AccessGrantId, CreatedAtUtc = now });
        }
    }

    internal static bool IsArtifactScopeValid(Artifact artifact, bool isPrimary, Guid? bindingOrigin, Guid? materializationAssessment)
    {
        if (isPrimary && bindingOrigin.HasValue)
            return artifact.Id == bindingOrigin && (!materializationAssessment.HasValue ||
                !artifact.AssessmentId.HasValue || artifact.AssessmentId == materializationAssessment);
        return artifact.AssessmentId == materializationAssessment;
    }
}
