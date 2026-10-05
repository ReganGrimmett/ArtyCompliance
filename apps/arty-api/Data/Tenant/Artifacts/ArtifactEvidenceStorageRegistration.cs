using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Storage;
using Arty.Application.Artifacts;
using Arty.Application.Artimation.Evidence;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

// Called only after canonical evidence access/retention policy has resolved the
// physical version. Registration history selects storage, never tenant authority.
internal static class ArtifactEvidenceStorageRegistration
{
    internal static async Task<IArtifactObjectStorage> ResolveAsync(TenantDbContext db, Guid target,
        ArtifactVersion version, IArtifactObjectStorage legacy, IArtifactObjectStorageBindingSessionFactory? bindings, CancellationToken ct)
    {
        if (target == Guid.Empty || version.Id == Guid.Empty) throw Invalid();
        var rows = await db.ArtifactStorageAdmissionReservations.AsNoTracking().Where(x => x.ArtifactVersionId == version.Id).Take(2).ToArrayAsync(ct);
        if (rows.Length == 0)
        {
            // Older evidence has no reconstructible registration seal. Preserve its
            // established path; a new staged version must never take this fallback.
            if (!string.IsNullOrWhiteSpace(version.ProvenanceJson))
            {
                using var source = JsonDocument.Parse(version.ProvenanceJson);
                if (source.RootElement.ValueKind == JsonValueKind.Object && source.RootElement.TryGetProperty("Source", out var kind) && kind.ValueKind == JsonValueKind.String && kind.GetString() == "ArtimationInvocationReceipt") throw Invalid();
            }
            return legacy;
        }
        if (rows.Length != 1 || bindings is null) throw Invalid();
        var row = rows[0];
        var admission = ArtifactStorageQuotaRules.NormalizeStored(new(row.TargetOrganizationId,row.OwnerKind,row.OwnerResourceId,row.OwnerId,
            row.OperationId,row.BatchId,row.ExpectedBytes,row.ExpectedSha256,row.StorageBindingId,row.StorageBindingFingerprint,row.OwnerFingerprint,row.AdmittedAtUtc));
        if (row.SchemaVersion != ArtifactStorageQuotaRules.SchemaVersion || row.AdmittedAtUtc != admission.AdmittedAtUtc || row.AdmissionFingerprint != ArtifactStorageQuotaRules.Fingerprint(admission) ||
            row.TargetOrganizationId != target || row.State != ArtifactStorageQuotaReservationStates.Materialized ||
            row.ExpectedBytes != version.FileSizeBytes || row.ExpectedSha256 != version.Sha256Hash || !row.SettledAtUtc.HasValue) throw Invalid();
        var settlement = await db.ArtifactStorageAdmissionSettlements.AsNoTracking().SingleOrDefaultAsync(x => x.ReservationId == row.Id &&
            x.ToState == ArtifactStorageQuotaReservationStates.Materialized,ct) ?? throw Invalid();
        if (settlement.TargetOrganizationId != target || settlement.ArtifactVersionId != version.Id || settlement.AdmissionFingerprint != row.AdmissionFingerprint ||
            settlement.OccurredAtUtc != row.SettledAtUtc || settlement.ResultingConcurrencyToken != row.ConcurrencyToken ||
            settlement.SettlementFingerprint != ArtifactStorageQuotaRules.SettlementFingerprint(settlement)) throw Invalid();
        if (row.OwnerKind == ArtifactStorageQuotaOwnerKinds.InvocationStage)
        {
            if (row.InvocationOutputStageId != row.OwnerId || row.ArtifactUploadSessionId.HasValue) throw Invalid();
            var receipt = await db.ArtimationInvocationOutputStageReceipts.AsNoTracking().SingleOrDefaultAsync(x => x.StageId == row.OwnerId,ct) ?? throw Invalid();
            var historical = await ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(db,target,new(row.OwnerId,receipt.ReceiptFingerprint),ct);
            var stage = await db.ArtimationInvocationOutputStages.AsNoTracking().SingleAsync(x => x.Id == row.OwnerId,ct);
            var identity = ArtifactPinnedStorageTransferIdentity.FromStage(stage,row);
            if (identity.ObjectKey != version.StorageObjectKey || historical.Object.ObjectVersionId != version.ObjectVersion ||
                identity.BindingId != row.StorageBindingId || identity.BindingFingerprint != row.StorageBindingFingerprint) throw Invalid();
        }
        else
        {
            if (row.ArtifactUploadSessionId != row.OwnerId || row.InvocationOutputStageId.HasValue || row.OwnerResourceId != version.ArtifactId) throw Invalid();
            var session = await db.ArtifactUploadSessions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == row.OwnerId && x.OrganizationId == target,ct) ?? throw Invalid();
            var identity = ArtifactPinnedStorageTransferIdentity.FromOrdinary(session,row);
            if (session.ArtifactVersionId != version.Id || identity.ObjectKey != version.StorageObjectKey) throw Invalid();
        }
        var storage = await bindings.OpenRegisteredAsync(target,row.StorageBindingId,row.StorageBindingFingerprint,ct);
        if (storage.OrganizationId != target || storage.BindingId != row.StorageBindingId || storage.BindingFingerprint != row.StorageBindingFingerprint) throw Invalid();
        return storage.Storage;
    }
    private static ArtifactObjectStorageUnavailableException Invalid() => new("The exact historical evidence storage registration is unavailable.");
}
