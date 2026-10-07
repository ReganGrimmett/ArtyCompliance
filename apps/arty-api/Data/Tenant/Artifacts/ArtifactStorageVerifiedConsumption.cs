using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

// This private construction proves that a producer-created immutable receipt is
// referenced by the exact successful journal outcome. It authorizes metadata
// consumption only, never another provider completion, upload or execution.
internal sealed class ArtifactStorageVerifiedConsumption
{
    internal ArtifactPinnedStorageTransferIdentity Identity { get; }
    internal ArtimationSucceededEvidenceAuthority Authority { get; }
    internal ArtimationInvocationOutputHistoricalReceipt Receipt { get; }
    internal string ObservationFingerprint { get; }
    private readonly Guid _outputId, _artifactId, _materializationId, _versionId;
    private ArtifactStorageVerifiedConsumption(ArtimationSucceededEvidenceAuthority authority,
        ArtifactPinnedStorageTransferIdentity identity, ArtimationInvocationOutputHistoricalReceipt receipt,
        ArtimationEvidenceOutput output, Guid version)
    {
        Authority = authority; Identity = identity; Receipt = receipt;
        _outputId = output.Id; _artifactId = output.ArtifactId; _materializationId = output.MaterializationId; _versionId = version;
        ObservationFingerprint = ArtimationFingerprint.ComputeObject(new { Kind = "SucceededInvocationReceiptConsumption", identity.ReservationId,
            receipt.ReceiptFingerprint, authority.Job.Id, OutputId = output.Id, ArtifactVersionId = version });
    }
    internal static async Task<ArtifactStorageVerifiedConsumption> CreateAsync(ArtimationSucceededEvidenceAuthority authority,
        ArtifactStorageAdmissionReservation reservation, ArtimationEvidenceOutput output, Guid version, CancellationToken ct)
    {
        await authority.RequireForCommitAsync(ct);
        using var source = JsonDocument.Parse(output.SourceMetadataJson);
        var reference = new ArtimationInvocationOutputReceiptReference(source.RootElement.GetProperty("StageId").GetGuid(),
            source.RootElement.GetProperty("ReceiptFingerprint").GetString()!);
        var historical = await ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(authority.Db, authority.Target, reference, ct);
        var stage = await authority.Db.ArtimationInvocationOutputStages.AsNoTracking().SingleAsync(x => x.Id == reference.StageId, ct);
        var identity = ArtifactPinnedStorageTransferIdentity.FromStage(stage, reservation);
        var invocation = await authority.Db.ArtimationActionInvocations.AsNoTracking().SingleAsync(x => x.Id == historical.Admission.InvocationId, ct);
        if (historical.Admission.JobId != authority.Job.Id || historical.Admission.AttemptId != authority.Job.Attempts.Single().Id ||
            invocation.State != ArtimationInvocationStates.Succeeded || !invocation.CompletedAtUtc.HasValue || invocation.OutputsJson is null ||
            invocation.OutcomeFingerprint != ArtimationInvocationRules.OutcomeFingerprint(true, ArtimationInvocationRules.CanonicalObject(invocation.OutputsJson, 1048576), null, null) ||
            !await authority.Db.ArtimationInvocationEvents.AsNoTracking().AnyAsync(x => x.InvocationId == invocation.Id &&
                x.AttemptId == invocation.AttemptId && x.SequenceNumber == 2 && x.State == ArtimationInvocationStates.Succeeded &&
                x.OutcomeFingerprint == invocation.OutcomeFingerprint, ct)) throw Invalid();
        using var outcome = JsonDocument.Parse(invocation.OutputsJson);
        var candidates = invocation.ActionType == "script.powershell" ? outcome.RootElement.GetProperty("outputs").EnumerateArray().ToArray() :
            new[] { outcome.RootElement.GetProperty(invocation.ActionType == "browser.extract-table" ? "table" : "file") };
        if (!candidates.Any(x => x.GetProperty("stageId").GetGuid() == stage.Id &&
            x.GetProperty("receiptFingerprint").GetString() == historical.ReceiptFingerprint)) throw Invalid();
        var descriptor = historical.Admission.Output;
        if (output.FileName != descriptor.FileName || output.ContentType != descriptor.ContentType || output.ExpectedBytes != descriptor.FileSizeBytes ||
            output.ExpectedSha256 != descriptor.Sha256Hex || output.ObservedAtUtc != descriptor.ObservedAtUtc || output.Kind != descriptor.Kind ||
            reservation.OwnerKind != ArtifactStorageQuotaOwnerKinds.InvocationStage || reservation.State != ArtifactStorageQuotaReservationStates.Reserved)
            throw Invalid();
        return new(authority, identity, historical, output, version);
    }
    internal void RequireVersion(TenantDbContext db, ArtifactStorageAdmissionReservation reservation)
    {
        var output = db.ArtimationEvidenceOutputs.Local.SingleOrDefault(x => x.Id == _outputId) ?? throw Invalid();
        var materialization = db.ArtimationEvidenceMaterializations.Local.SingleOrDefault(x => x.Id == _materializationId) ?? throw Invalid();
        var version = db.ArtifactVersions.Local.SingleOrDefault(x => x.Id == _versionId) ?? throw Invalid();
        var file = db.ArtifactFiles.Local.SingleOrDefault(x => x.ArtifactVersionId == version.Id) ?? throw Invalid();
        var immediateReleaseScans = db.ArtifactMalwareScans.Local
            .Where(x => x.ArtifactVersionId == version.Id)
            .ToArray();
        var immediateReleaseTransitions = db.ArtifactStorageStateTransitions.Local
            .Where(x => x.ArtifactVersionId == version.Id)
            .ToArray();
        var immediateRelease =
            immediateReleaseScans.Length == 1 &&
            db.Entry(immediateReleaseScans[0]).State == EntityState.Added &&
            immediateReleaseScans[0].OrganizationId == Identity.Target &&
            immediateReleaseScans[0].ArtifactId == _artifactId &&
            immediateReleaseScans[0].AttemptNumber == 1 &&
            immediateReleaseScans[0].Status == ArtifactMalwareScanStates.Pending &&
            !immediateReleaseScans[0].ReleaseGateRequired &&
            immediateReleaseTransitions.Length == 1 &&
            db.Entry(immediateReleaseTransitions[0]).State == EntityState.Added &&
            immediateReleaseTransitions[0].OrganizationId == Identity.Target &&
            immediateReleaseTransitions[0].ArtifactId == _artifactId &&
            immediateReleaseTransitions[0].ArtifactMalwareScanId == immediateReleaseScans[0].Id &&
            immediateReleaseTransitions[0].FromState == ArtifactStorageStates.Quarantined &&
            immediateReleaseTransitions[0].ToState == ArtifactStorageStates.Released &&
            immediateReleaseTransitions[0].ReasonCode == "artimation_admin_immediate_release";
        var storageStateValid = version.StorageState == ArtifactStorageStates.Quarantined ||
            version.StorageState == ArtifactStorageStates.Released && immediateRelease;
        if (!ReferenceEquals(db, Authority.Db) || reservation.Id != Identity.ReservationId || reservation.ArtifactVersionId != _versionId ||
            materialization.JobId != Authority.Job.Id || materialization.AttemptId != Authority.Job.Attempts.Single().Id ||
            materialization.TargetOrganizationId != Identity.Target || materialization.ExecutionBindingId != Authority.Job.ExecutionBindingId ||
            materialization.AssessmentId != Authority.Job.ExecutionBinding.AssessmentId || materialization.OriginArtifactId != Authority.OriginArtifactId ||
            output.IsPrimary && materialization.OriginArtifactId.HasValue && output.ArtifactId != materialization.OriginArtifactId || output.MaterializationId != _materializationId || output.ArtifactId != _artifactId ||
            output.ArtifactVersionId != _versionId || !output.CompletedAtUtc.HasValue || db.Entry(version).State != EntityState.Added ||
            version.ArtifactId != _artifactId || version.FileName != output.FileName || version.ContentType != output.ContentType ||
            version.StorageObjectKey != Identity.ObjectKey || version.ObjectVersion != Receipt.Object.ObjectVersionId ||
            version.FileSizeBytes != Identity.Bytes || version.Sha256Hash != Identity.Sha256 || version.EvidenceObservedAtUtc != output.ObservedAtUtc ||
            !storageStateValid || db.Entry(file).State != EntityState.Added || file.Ordinal != 1 ||
            file.FileName != version.FileName || file.ContentType != version.ContentType || file.StorageObjectKey != version.StorageObjectKey ||
            file.ObjectVersion != version.ObjectVersion || file.FileSizeBytes != version.FileSizeBytes || file.Sha256Hash != version.Sha256Hash ||
            file.StorageState != version.StorageState) throw Invalid();
    }
    private static ArtifactObjectStorageUnavailableException Invalid() => new("Successful staged evidence consumption provenance is invalid.");
}