using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Storage;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

// Server-side immutable transfer tuple, reconstructed from the exact owner and its
// quota reservation. Transport cannot submit this type or manufacture an I/O proof.
internal sealed record ArtifactPinnedStorageTransferIdentity(
    Guid Target, Guid ReservationId, string AdmissionFingerprint, Guid OwnerId,
    Guid BindingId, string BindingFingerprint, string ObjectKey, long Bytes,
    string Sha256, int PartSizeBytes, int PartCount, string? ProviderSessionId)
{
    internal static ArtifactPinnedStorageTransferIdentity FromOrdinary(
        ArtifactUploadSession session, ArtifactStorageAdmissionReservation reservation)
    {
        RequireReservation(reservation, ArtifactStorageQuotaOwnerKinds.OrdinaryUpload, session.Id,
            session.OrganizationId, session.ArtifactId, session.OperationId);
        if (session.ExpectedBytes != reservation.ExpectedBytes || session.ExpectedSha256 != reservation.ExpectedSha256 ||
            session.StorageBindingId != reservation.StorageBindingId || session.StorageBindingFingerprint != reservation.StorageBindingFingerprint ||
            reservation.OwnerFingerprint != ArtifactStorageQuotaRules.OrdinaryOwnerFingerprint(session))
            throw Invalid();
        return Normalize(new(session.OrganizationId, reservation.Id, reservation.AdmissionFingerprint, session.Id,
            reservation.StorageBindingId, reservation.StorageBindingFingerprint, session.StorageObjectKey,
            session.ExpectedBytes, session.ExpectedSha256, session.PartSizeBytes, session.PartCount, session.ProviderSessionId));
    }

    internal static ArtifactPinnedStorageTransferIdentity FromStage(
        ArtimationInvocationOutputStage stage, ArtifactStorageAdmissionReservation reservation)
    {
        var admission = ArtimationInvocationOutputStageReader.ReadStage(stage);
        RequireReservation(reservation, ArtifactStorageQuotaOwnerKinds.InvocationStage, stage.Id,
            stage.TargetOrganizationId, stage.InvocationId, stage.UploadOperationId);
        if (stage.ExpectedBytes != reservation.ExpectedBytes || admission.Output.Sha256Hex != reservation.ExpectedSha256 ||
            stage.StorageBindingId != reservation.StorageBindingId || stage.StorageBindingFingerprint != reservation.StorageBindingFingerprint ||
            reservation.OwnerFingerprint != stage.AdmissionFingerprint)
            throw Invalid();
        return Normalize(new(stage.TargetOrganizationId, reservation.Id, reservation.AdmissionFingerprint, stage.Id,
            reservation.StorageBindingId, reservation.StorageBindingFingerprint, ArtimationInvocationOutputRules.ObjectKey(admission),
            stage.ExpectedBytes, admission.Output.Sha256Hex,
            stage.PartSizeBytes, stage.PartCount, stage.ProviderSessionId));
    }

    private static void RequireReservation(ArtifactStorageAdmissionReservation row, string kind, Guid owner,
        Guid target, Guid resource, Guid operation)
    {
        var value = ArtifactStorageQuotaRules.NormalizeStored(new(row.TargetOrganizationId, row.OwnerKind, row.OwnerResourceId,
            row.OwnerId, row.OperationId, row.BatchId, row.ExpectedBytes, row.ExpectedSha256, row.StorageBindingId,
            row.StorageBindingFingerprint, row.OwnerFingerprint, row.AdmittedAtUtc));
        if (row.Id == Guid.Empty || row.SchemaVersion != ArtifactStorageQuotaRules.SchemaVersion || row.OwnerKind != kind ||
            row.OwnerId != owner || row.TargetOrganizationId != target || row.OwnerResourceId != resource || row.OperationId != operation ||
            row.AdmissionFingerprint != ArtifactStorageQuotaRules.Fingerprint(value) || row.AdmittedAtUtc != value.AdmittedAtUtc)
            throw Invalid();
    }
    internal static ArtifactPinnedStorageTransferIdentity Normalize(ArtifactPinnedStorageTransferIdentity value)
    {
        if (value.Target == Guid.Empty || value.ReservationId == Guid.Empty || value.OwnerId == Guid.Empty || value.BindingId == Guid.Empty ||
            !ArtimationInvocationOutputRules.IsCanonicalHash(value.AdmissionFingerprint) ||
            !ArtimationInvocationOutputRules.IsCanonicalHash(value.BindingFingerprint) ||
            !ArtimationInvocationOutputRules.IsCanonicalHash(value.Sha256) || value.Bytes <= 0 || value.PartSizeBytes <= 0 || value.PartCount is < 1 or > 10000 || value.PartCount != (value.Bytes - 1) / value.PartSizeBytes + 1 ||
            string.IsNullOrWhiteSpace(value.ObjectKey) || value.ObjectKey.Length > 1000 || value.ObjectKey.Any(char.IsControl) ||
            value.ProviderSessionId is not null && (string.IsNullOrWhiteSpace(value.ProviderSessionId) ||
                value.ProviderSessionId.Length > 1000 || value.ProviderSessionId.Any(char.IsControl))) throw Invalid();
        return value;
    }
    internal static void RequireNoTenantFence(TenantDbContext db)
    {
        if (db.Database.CurrentTransaction is not null || System.Transactions.Transaction.Current is not null || db.ChangeTracker.HasChanges())
            throw ArtifactStorageAdmissionScope.InvalidScope();
    }
    internal static async Task<ArtifactObjectStorageBindingSession> OpenAsync(IArtifactObjectStorageBindingSessionFactory factory,
        ArtifactPinnedStorageTransferIdentity identity, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(factory); Normalize(identity);
        var session = await factory.OpenRegisteredAsync(identity.Target, identity.BindingId, identity.BindingFingerprint, cancellationToken);
        if (session.OrganizationId != identity.Target || session.BindingId != identity.BindingId ||
            session.BindingFingerprint != identity.BindingFingerprint || session.Storage is null) throw Invalid();
        return session;
    }
    internal static async Task RequirePersistedOwnerAsync(TenantDbContext db,
        ArtifactPinnedStorageTransferIdentity identity, bool cleanup, CancellationToken cancellationToken)
    {
        RequireNoTenantFence(db); Normalize(identity);
        var reservation = await db.ArtifactStorageAdmissionReservations.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == identity.ReservationId && value.TargetOrganizationId == identity.Target, cancellationToken) ?? throw Invalid();
        if (reservation.State != (cleanup ? ArtifactStorageQuotaReservationStates.CleanupPending : ArtifactStorageQuotaReservationStates.Reserved))
            throw Invalid();
        ArtifactPinnedStorageTransferIdentity current;
        if (reservation.OwnerKind == ArtifactStorageQuotaOwnerKinds.OrdinaryUpload)
        {
            var session = await db.ArtifactUploadSessions.AsNoTracking().SingleOrDefaultAsync(value =>
                value.Id == identity.OwnerId && value.OrganizationId == identity.Target, cancellationToken) ?? throw Invalid();
            if (session.Status != (cleanup ? ArtifactUploadSessionStates.Aborted : ArtifactUploadSessionStates.Completing) ||
                session.ArtifactVersionId.HasValue) throw Invalid();
            current = FromOrdinary(session, reservation);
        }
        else
        {
            var stage = await db.ArtimationInvocationOutputStages.AsNoTracking().SingleOrDefaultAsync(value =>
                value.Id == identity.OwnerId && value.TargetOrganizationId == identity.Target, cancellationToken) ?? throw Invalid();
            if (stage.State != (cleanup ? ArtimationInvocationOutputStageStates.Aborted : ArtimationInvocationOutputStageStates.Completing))
                throw Invalid();
            current = FromStage(stage, reservation);
        }
        RequireNoTenantFence(db);
        if (current != identity) throw Invalid();
    }
    internal static ArtifactUploadValidationException Invalid() => ArtifactStorageQuotaRules.Invalid("artifact.storage_quota.provenance.invalid");
}

// Private construction occurs only after this method performed and verified an
// actual pinned provider Complete. A public stored-object/receipt hash has no route
// to this proof. It does not replace the final fresh source/workload/owner check.
internal sealed class ArtifactStorageVerifiedCompletion
{
    internal ArtifactPinnedStorageTransferIdentity Identity { get; }
    internal string? ObjectVersion { get; }
    internal string ObservationFingerprint { get; }
    internal string PartsFingerprint { get; }
    private ArtifactStorageVerifiedCompletion(ArtifactPinnedStorageTransferIdentity identity, string? objectVersion, string partsFingerprint)
    {
        Identity = identity; ObjectVersion = objectVersion; PartsFingerprint = partsFingerprint;
        ObservationFingerprint = ArtimationFingerprint.ComputeObject(new
        { Kind = "PinnedProviderComplete", identity.Target, identity.ReservationId, identity.AdmissionFingerprint,
            identity.OwnerId, identity.BindingId, identity.BindingFingerprint, identity.ObjectKey, identity.Bytes, identity.Sha256, identity.PartSizeBytes, identity.PartCount, partsFingerprint, objectVersion });
    }
    internal static async Task<ArtifactStorageVerifiedCompletion> PerformAsync(TenantDbContext db,
        IArtifactObjectStorageBindingSessionFactory factory, ArtifactPinnedStorageTransferIdentity identity,
        IReadOnlyList<ArtifactObjectStorageCompletedPart> parts, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db); ArgumentNullException.ThrowIfNull(parts);
        ArtifactPinnedStorageTransferIdentity.RequireNoTenantFence(db);
        ArtifactPinnedStorageTransferIdentity.Normalize(identity);
        if (identity.ProviderSessionId is null || parts.Count != identity.PartCount) throw ArtifactPinnedStorageTransferIdentity.Invalid();
        // Copy exactly the server-pinned bounded count before validation or asynchronous I/O.
        var pinnedParts = new ArtifactObjectStorageCompletedPart[identity.PartCount];
        for (var index = 0; index < pinnedParts.Length; index++)
            pinnedParts[index] = (parts[index] ?? throw ArtifactPinnedStorageTransferIdentity.Invalid()) with { };
        long total = 0;
        for (var index = 0; index < pinnedParts.Length; index++)
        {
            var part = pinnedParts[index];
            if (part.PartNumber != index + 1 || part.Bytes != Math.Min(identity.Bytes - (long)index * identity.PartSizeBytes, identity.PartSizeBytes) ||
                !ArtimationInvocationOutputRules.IsCanonicalHash(part.Sha256) || string.IsNullOrWhiteSpace(part.ProviderETag) ||
                part.ProviderETag.Length > 1000 || part.ProviderETag.Any(char.IsControl)) throw ArtifactPinnedStorageTransferIdentity.Invalid();
            total += part.Bytes;
        }
        if (total != identity.Bytes) throw ArtifactPinnedStorageTransferIdentity.Invalid();
        var partsFingerprint = ArtimationFingerprint.ComputeObject(pinnedParts);
        await ArtifactPinnedStorageTransferIdentity.RequirePersistedOwnerAsync(db, identity, false, cancellationToken);
        var storage = await ArtifactPinnedStorageTransferIdentity.OpenAsync(factory, identity, cancellationToken);
        ArtifactPinnedStorageTransferIdentity.RequireNoTenantFence(db);
        var result = await storage.Storage.CompleteAsync(new(identity.Target, identity.OwnerId, identity.ProviderSessionId,
            identity.ObjectKey, Array.AsReadOnly(pinnedParts)), cancellationToken);
        if (result.StorageObjectKey != identity.ObjectKey || result.Bytes != identity.Bytes ||
            !string.Equals(result.Sha256, identity.Sha256, StringComparison.OrdinalIgnoreCase) ||
            result.ObjectVersion is not null && (string.IsNullOrWhiteSpace(result.ObjectVersion) ||
                result.ObjectVersion.Length > 1000 || result.ObjectVersion.Any(char.IsControl) || Uri.TryCreate(result.ObjectVersion, UriKind.Absolute, out _))) throw ArtifactPinnedStorageTransferIdentity.Invalid();
        // An adapter call may yield while the exact registration is disabled/changed.
        // Reopen the original registration, never substitute the current target binding.
        _ = await ArtifactPinnedStorageTransferIdentity.OpenAsync(factory, identity, cancellationToken);
        ArtifactPinnedStorageTransferIdentity.RequireNoTenantFence(db);
        cancellationToken.ThrowIfCancellationRequested();
        return new(identity, result.ObjectVersion, partsFingerprint);
    }
}

internal sealed class ArtifactStorageVerifiedCleanup
{
    internal ArtifactPinnedStorageTransferIdentity Identity { get; }
    internal string ObservationFingerprint { get; }
    private ArtifactStorageVerifiedCleanup(ArtifactPinnedStorageTransferIdentity identity, bool wasDeleted)
    {
        Identity = identity;
        ObservationFingerprint = ArtimationFingerprint.ComputeObject(new
        { Kind = "PinnedProviderAbortDelete", identity.Target, identity.ReservationId, identity.AdmissionFingerprint,
            identity.OwnerId, identity.BindingId, identity.BindingFingerprint, identity.ObjectKey, identity.Bytes, identity.Sha256, wasDeleted });
    }
    internal static async Task<ArtifactStorageVerifiedCleanup> PerformAsync(TenantDbContext db,
        IArtifactObjectStorageBindingSessionFactory factory, ArtifactPinnedStorageTransferIdentity identity,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArtifactPinnedStorageTransferIdentity.RequireNoTenantFence(db);
        await ArtifactPinnedStorageTransferIdentity.RequirePersistedOwnerAsync(db, identity, true, cancellationToken);
        var storage = await ArtifactPinnedStorageTransferIdentity.OpenAsync(factory, identity, cancellationToken);
        // Caller MUST persist its Aborted/CleanupPending fence first. An unobserved or
        // in-flight Begin is recovered with the original exact tuple, then fenced;
        // provider Begin's established idempotency contract forbids resurrection.
        var provider = identity.ProviderSessionId ?? (await storage.Storage.BeginAsync(new(identity.Target, identity.OwnerId,
            identity.ObjectKey, identity.Bytes, identity.Sha256, identity.PartCount), cancellationToken)).ProviderSessionId;
        if (string.IsNullOrWhiteSpace(provider) || provider.Length > 1000 || provider.Any(char.IsControl))
            throw ArtifactPinnedStorageTransferIdentity.Invalid();
        await storage.Storage.AbortAsync(identity.Target, identity.OwnerId, provider, identity.ObjectKey, cancellationToken);
        var result = await storage.Storage.DeleteAsync(new(identity.Target, identity.ObjectKey, identity.Bytes, identity.Sha256), cancellationToken);
        if (result.StorageObjectKey != identity.ObjectKey) throw ArtifactPinnedStorageTransferIdentity.Invalid();
        _ = await ArtifactPinnedStorageTransferIdentity.OpenAsync(factory, identity, cancellationToken);
        ArtifactPinnedStorageTransferIdentity.RequireNoTenantFence(db);
        cancellationToken.ThrowIfCancellationRequested();
        return new(identity, result.WasDeleted);
    }
}