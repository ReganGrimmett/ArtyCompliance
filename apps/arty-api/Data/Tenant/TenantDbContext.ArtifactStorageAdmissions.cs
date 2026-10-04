using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Artimation.Evidence;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<ArtifactStorageAdmissionBudget> ArtifactStorageAdmissionBudgets => Set<ArtifactStorageAdmissionBudget>();
    public DbSet<ArtifactStorageAdmissionReservation> ArtifactStorageAdmissionReservations => Set<ArtifactStorageAdmissionReservation>();
    public DbSet<ArtifactStorageAdmissionSettlement> ArtifactStorageAdmissionSettlements => Set<ArtifactStorageAdmissionSettlement>();
    private ArtifactStorageAdmissionScope? _storageAdmissionScope;

    internal IDisposable UseArtifactStorageAdmissionScope(ArtifactStorageAdmissionScope scope)
    {
        scope.RequireHeld();
        if (!ReferenceEquals(scope.Db, this) || _storageAdmissionScope is not null) throw InvalidStorageHistory();
        _storageAdmissionScope = scope; return new StorageAdmissionSaveScope(this, scope);
    }
    private sealed class StorageAdmissionSaveScope(TenantDbContext db, ArtifactStorageAdmissionScope scope) : IDisposable
    {
        public void Dispose()
        {
            if (ReferenceEquals(db._storageAdmissionScope, scope)) db._storageAdmissionScope = null;
        }
    }

    private void EnforceArtifactStorageAdmissionHistory()
    {
        var budgets = ChangeTracker.Entries<ArtifactStorageAdmissionBudget>().ToArray();
        var reservations = ChangeTracker.Entries<ArtifactStorageAdmissionReservation>().ToArray();
        var settlements = ChangeTracker.Entries<ArtifactStorageAdmissionSettlement>().ToArray();
        if (ChangeTracker.Entries<ArtifactUploadSession>().Any(entry => entry.State == EntityState.Deleted &&
            (entry.Property<Guid?>("StorageBindingId").CurrentValue.HasValue ||
                entry.Property<string?>("StorageBindingFingerprint").CurrentValue is not null))) throw InvalidStorageHistory();
        if (budgets.Any(entry => entry.State is EntityState.Modified or EntityState.Deleted) ||
            reservations.Any(entry => entry.State == EntityState.Deleted) ||
            settlements.Any(entry => entry.State is EntityState.Modified or EntityState.Deleted)) throw InvalidStorageHistory();
        foreach (var budget in budgets.Where(entry => entry.State == EntityState.Added))
            if (budget.Entity.TargetOrganizationId == Guid.Empty) throw InvalidStorageHistory();
        foreach (var entry in reservations.Where(entry => entry.State is EntityState.Added or EntityState.Modified))
        {
            RequireStorageSaveScope(entry.Entity.TargetOrganizationId);
            var row = entry.Entity;
            var value = NormalizeStoredStorageAdmission(row);
            _storageAdmissionScope!.RequireOwner(value);
            if (row.Id == Guid.Empty || row.SchemaVersion != ArtifactStorageQuotaRules.SchemaVersion ||
                row.ConcurrencyToken == Guid.Empty || row.AdmittedAtUtc != value.AdmittedAtUtc ||
                row.AdmissionFingerprint != ArtifactStorageQuotaRules.Fingerprint(value)) throw InvalidStorageHistory();
            RequireStorageOwner(row);
            if (entry.State == EntityState.Added)
            {
                if (row.State != ArtifactStorageQuotaReservationStates.Reserved || row.SettledAtUtc.HasValue ||
                    row.ArtifactVersionId.HasValue || settlements.Any(settlement => settlement.Entity.ReservationId == row.Id))
                    throw InvalidStorageHistory();
                continue;
            }
            if (ArtifactStorageQuotaReservationStates.IsTerminal(entry.Property(value => value.State).OriginalValue)) throw InvalidStorageHistory();
            foreach (var property in entry.Properties.Where(property => property.IsModified))
                if (property.Metadata.Name is not (nameof(ArtifactStorageAdmissionReservation.State) or
                    nameof(ArtifactStorageAdmissionReservation.SettledAtUtc) or nameof(ArtifactStorageAdmissionReservation.ArtifactVersionId) or
                    nameof(ArtifactStorageAdmissionReservation.ConcurrencyToken))) throw InvalidStorageHistory();
            if (row.ConcurrencyToken == entry.Property(value => value.ConcurrencyToken).OriginalValue) throw InvalidStorageHistory();
            var original = entry.Property(value => value.State).OriginalValue;
            var cleanup = original == ArtifactStorageQuotaReservationStates.Reserved && row.State == ArtifactStorageQuotaReservationStates.CleanupPending;
            var materialized = original == ArtifactStorageQuotaReservationStates.Reserved && row.State == ArtifactStorageQuotaReservationStates.Materialized;
            var released = original == ArtifactStorageQuotaReservationStates.CleanupPending && row.State == ArtifactStorageQuotaReservationStates.Released;
            if (!cleanup && !materialized && !released || cleanup && (row.SettledAtUtc.HasValue || row.ArtifactVersionId.HasValue) ||
                materialized && (!row.SettledAtUtc.HasValue || !row.ArtifactVersionId.HasValue) ||
                released && (!row.SettledAtUtc.HasValue || row.ArtifactVersionId.HasValue)) throw InvalidStorageHistory();
            var eventEntry = settlements.SingleOrDefault(settlement => settlement.State == EntityState.Added &&
                settlement.Entity.ReservationId == row.Id) ?? throw InvalidStorageHistory();
            var observation = eventEntry.Entity;
            if (observation.TargetOrganizationId != row.TargetOrganizationId || observation.SequenceNumber != (released ? 2 : 1) ||
                observation.FromState != original || observation.ToState != row.State || observation.AdmissionFingerprint != row.AdmissionFingerprint ||
                observation.ArtifactVersionId != row.ArtifactVersionId || observation.ResultingConcurrencyToken != row.ConcurrencyToken ||
                observation.OccurredAtUtc < row.AdmittedAtUtc || !cleanup && row.SettledAtUtc != observation.OccurredAtUtc ||
                observation.OccurredAtUtc != ArtimationInvocationOutputRules.Microseconds(observation.OccurredAtUtc) ||
                !ArtimationInvocationOutputRules.IsCanonicalHash(observation.ObservationFingerprint) ||
                observation.SettlementFingerprint != ArtifactStorageQuotaRules.SettlementFingerprint(observation)) throw InvalidStorageHistory();
            if (cleanup)
            {
                if (row.OwnerKind == ArtifactStorageQuotaOwnerKinds.OrdinaryUpload)
                {
                    var owner = ArtifactUploadSessions.Local.Single(value => value.Id == row.OwnerId);
                    if (owner.Status != ArtifactUploadSessionStates.Aborted || owner.ArtifactVersionId.HasValue) throw InvalidStorageHistory();
                }
                else
                {
                    var owner = ArtimationInvocationOutputStages.Local.Single(value => value.Id == row.OwnerId);
                    if (owner.State != ArtimationInvocationOutputStageStates.Aborted) throw InvalidStorageHistory();
                }
            }
            else _storageAdmissionScope!.RequireTerminal(row, observation);
        }
        foreach (var entry in settlements.Where(entry => entry.State == EntityState.Added))
            if (!reservations.Any(reservation => reservation.State == EntityState.Modified && reservation.Entity.Id == entry.Entity.ReservationId))
                throw InvalidStorageHistory();

        RequireStoragePartSaveScopes();

        // New storage pins are immutable; legacy NULL cannot be filled after its original Save.
        foreach (var entry in ChangeTracker.Entries<ArtifactUploadSession>().Where(entry => entry.State is EntityState.Added or EntityState.Modified))
        {
            var pin = entry.Property<Guid?>("StorageBindingId");
            var hash = entry.Property<string?>("StorageBindingFingerprint");
            if (entry.State == EntityState.Modified && (pin.IsModified || hash.IsModified)) throw InvalidStorageHistory();
            if (pin.CurrentValue is null && hash.CurrentValue is null) continue;
            if (pin.CurrentValue is null || pin.CurrentValue == Guid.Empty || !ArtimationInvocationOutputRules.IsCanonicalHash(hash.CurrentValue))
                throw InvalidStorageHistory();
            if (entry.State == EntityState.Added)
            {
                RequireStorageSaveScope(entry.Entity.OrganizationId);
                if (entry.Entity.Status != ArtifactUploadSessionStates.Created || entry.Entity.ProviderSessionId is not null ||
                    entry.Entity.ArtifactVersionId.HasValue || entry.Entity.CompletedAtUtc.HasValue || entry.Entity.AbortedAtUtc.HasValue)
                    throw InvalidStorageHistory();
                if (reservations.Count(reservation => reservation.State == EntityState.Added &&
                    reservation.Entity.ArtifactUploadSessionId == entry.Entity.Id) != 1) throw InvalidStorageHistory();
            }
            else
            {
                RequireStorageSaveScope(entry.Entity.OrganizationId);
                RequirePinnedUploadTransition(entry, reservations);
                foreach (var property in entry.Properties.Where(property => property.IsModified))
                    if (property.Metadata.Name is not (nameof(ArtifactUploadSession.Status) or nameof(ArtifactUploadSession.ProviderSessionId) or
                        nameof(ArtifactUploadSession.ArtifactVersionId) or nameof(ArtifactUploadSession.ExpiresAtUtc) or
                        nameof(ArtifactUploadSession.CompletedAtUtc) or nameof(ArtifactUploadSession.AbortedAtUtc) or
                        nameof(ArtifactUploadSession.ConcurrencyToken))) throw InvalidStorageHistory();
            }
        }
    }

    private void RequirePinnedUploadTransition(Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<ArtifactUploadSession> entry,
        Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<ArtifactStorageAdmissionReservation>[] reservations)
    {
        var row = entry.Entity;
        var from = entry.Property(value => value.Status).OriginalValue;
        var provider = entry.Property(value => value.ProviderSessionId).OriginalValue;
        if (row.ConcurrencyToken == entry.Property(value => value.ConcurrencyToken).OriginalValue ||
            from is ArtifactUploadSessionStates.Aborted or ArtifactUploadSessionStates.Quarantined ||
            provider is not null && provider != row.ProviderSessionId) throw InvalidStorageHistory();
        var begin = (from is ArtifactUploadSessionStates.Created or ArtifactUploadSessionStates.Failed) && row.Status == ArtifactUploadSessionStates.Uploading;
        var failed = from == ArtifactUploadSessionStates.Created && row.Status == ArtifactUploadSessionStates.Failed;
        var retry = from == ArtifactUploadSessionStates.Failed && row.Status == ArtifactUploadSessionStates.Created;
        var completing = from == ArtifactUploadSessionStates.Uploading && row.Status == ArtifactUploadSessionStates.Completing;
        var complete = from == ArtifactUploadSessionStates.Completing && row.Status == ArtifactUploadSessionStates.Quarantined;
        var abort = (from is ArtifactUploadSessionStates.Created or ArtifactUploadSessionStates.Failed or ArtifactUploadSessionStates.Uploading or
            ArtifactUploadSessionStates.Completing) && row.Status == ArtifactUploadSessionStates.Aborted;
        if (!begin && !failed && !retry && !completing && !complete && !abort ||
            begin && (string.IsNullOrWhiteSpace(row.ProviderSessionId) || provider is not null) ||
            (failed || retry) && row.ProviderSessionId is not null || completing && string.IsNullOrWhiteSpace(row.ProviderSessionId) ||
            !complete && (row.ArtifactVersionId.HasValue || row.CompletedAtUtc.HasValue) || !abort && row.AbortedAtUtc.HasValue)
            throw InvalidStorageHistory();
        if (entry.Property(value => value.ExpiresAtUtc).IsModified && (!retry || row.ExpiresAtUtc <= entry.Property(value => value.ExpiresAtUtc).OriginalValue))
            throw InvalidStorageHistory();
        if (complete || abort)
        {
            var reservation = reservations.SingleOrDefault(value => value.State == EntityState.Modified && value.Entity.ArtifactUploadSessionId == row.Id) ??
                throw InvalidStorageHistory();
            if (reservation.Entity.State != (complete ? ArtifactStorageQuotaReservationStates.Materialized : ArtifactStorageQuotaReservationStates.CleanupPending) ||
                complete && (!row.ArtifactVersionId.HasValue || !row.CompletedAtUtc.HasValue) || abort && !row.AbortedAtUtc.HasValue)
                throw InvalidStorageHistory();
        }
    }
    private void RequireStoragePartSaveScopes()
    {
        foreach (var entry in ChangeTracker.Entries<ArtifactUploadPart>().Where(value => value.State is EntityState.Added or EntityState.Modified or EntityState.Deleted))
        {
            var owner = ArtifactUploadSessions.Local.SingleOrDefault(value => value.Id == entry.Entity.ArtifactUploadSessionId) ??
                ArtifactUploadSessions.SingleOrDefault(value => value.Id == entry.Entity.ArtifactUploadSessionId) ?? throw InvalidStorageHistory();
            if (Entry(owner).Property<Guid?>("StorageBindingId").CurrentValue is null) continue;
            RequireStorageSaveScope(owner.OrganizationId);
            var reservation = ArtifactStorageAdmissionReservations.Local.SingleOrDefault(value => value.ArtifactUploadSessionId == owner.Id) ??
                ArtifactStorageAdmissionReservations.SingleOrDefault(value => value.ArtifactUploadSessionId == owner.Id) ?? throw InvalidStorageHistory();
            var admission = NormalizeStoredStorageAdmission(reservation);
            _storageAdmissionScope!.RequireOwner(admission);
            if (reservation.State != ArtifactStorageQuotaReservationStates.Reserved ||
                reservation.OwnerFingerprint != ArtifactStorageQuotaRules.OrdinaryOwnerFingerprint(owner)) throw InvalidStorageHistory();
            if (entry.State != EntityState.Added || owner.Status != ArtifactUploadSessionStates.Uploading) throw InvalidStorageHistory();
        }
    }
    private void RequireStorageSaveScope(Guid target)
    {
        if (_storageAdmissionScope is null || _storageAdmissionScope.Target != target) throw InvalidStorageHistory();
        _storageAdmissionScope.RequireHeld();
    }
    private static ArtifactStorageQuotaAdmission NormalizeStoredStorageAdmission(ArtifactStorageAdmissionReservation row) =>
        ArtifactStorageQuotaRules.NormalizeStored(new(row.TargetOrganizationId, row.OwnerKind, row.OwnerResourceId, row.OwnerId,
            row.OperationId, row.BatchId, row.ExpectedBytes, row.ExpectedSha256, row.StorageBindingId,
            row.StorageBindingFingerprint, row.OwnerFingerprint, row.AdmittedAtUtc));

    private void RequireStorageOwner(ArtifactStorageAdmissionReservation row)
    {
        if (row.OwnerKind == ArtifactStorageQuotaOwnerKinds.OrdinaryUpload)
        {
            if (row.ArtifactUploadSessionId != row.OwnerId || row.InvocationOutputStageId.HasValue) throw InvalidStorageHistory();
            var session = ArtifactUploadSessions.Local.SingleOrDefault(value => value.Id == row.OwnerId) ??
                ArtifactUploadSessions.SingleOrDefault(value => value.Id == row.OwnerId) ?? throw InvalidStorageHistory();
            if (session.OrganizationId != row.TargetOrganizationId || session.ArtifactId != row.OwnerResourceId ||
                session.OperationId != row.OperationId || session.BatchId != row.BatchId || session.ExpectedBytes != row.ExpectedBytes ||
                session.ExpectedSha256 != row.ExpectedSha256 || Entry(session).Property<Guid?>("StorageBindingId").CurrentValue != row.StorageBindingId ||
                Entry(session).Property<string?>("StorageBindingFingerprint").CurrentValue != row.StorageBindingFingerprint ||
                row.OwnerFingerprint != ArtifactStorageQuotaRules.OrdinaryOwnerFingerprint(session)) throw InvalidStorageHistory();
        }
        else
        {
            if (row.InvocationOutputStageId != row.OwnerId || row.ArtifactUploadSessionId.HasValue || row.BatchId.HasValue) throw InvalidStorageHistory();
            var stage = ArtimationInvocationOutputStages.Local.SingleOrDefault(value => value.Id == row.OwnerId) ??
                ArtimationInvocationOutputStages.SingleOrDefault(value => value.Id == row.OwnerId) ?? throw InvalidStorageHistory();
            var admission = Artimation.ArtimationInvocationOutputStageReader.ReadStage(stage);
            if (stage.TargetOrganizationId != row.TargetOrganizationId || stage.InvocationId != row.OwnerResourceId ||
                stage.UploadOperationId != row.OperationId || stage.ExpectedBytes != row.ExpectedBytes || admission.Output.Sha256Hex != row.ExpectedSha256 ||
                stage.StorageBindingId != row.StorageBindingId || stage.StorageBindingFingerprint != row.StorageBindingFingerprint ||
                row.OwnerFingerprint != stage.AdmissionFingerprint) throw InvalidStorageHistory();
        }
    }
    private static InvalidOperationException InvalidStorageHistory() => new(
        "Storage admission requires exact immutable owner provenance, its owned budget fence and append-only settlement history.");
}
