using System.Data.Common;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

// Shared tenant quota only. This service grants neither storage I/O nor journal output authority.
internal sealed class ArtifactStorageQuotaTenantService
{
    private readonly ArtifactUploadLimits _limits;
    private readonly IArtifactStorageAdmissionBudgetFenceProvider _budgets;
    internal ArtifactStorageQuotaTenantService(ArtifactUploadLimits limits, IArtifactStorageAdmissionBudgetFenceProvider budgets)
    {
        _limits = limits ?? throw new ArgumentNullException(nameof(limits));
        _budgets = budgets ?? throw new ArgumentNullException(nameof(budgets));
    }
    internal async Task AcquireBudgetAsync(ArtifactStorageAdmissionScope scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope); scope.RequireHeld(false);
        IArtifactStorageAdmissionBudgetFence? budget = null;
        try
        {
            budget = await _budgets.AcquireAsync(scope, cancellationToken);
            scope.SetBudget(budget); budget = null;
        }
        catch (DbException) { throw Unavailable(); }
        finally { if (budget is not null) await budget.DisposeAsync(); }
    }

    internal async Task<ArtifactStorageAdmissionReservation?> FindOperationAsync(ArtifactStorageAdmissionScope scope,
        string ownerKind, Guid ownerResourceId, Guid operationId, CancellationToken cancellationToken)
    {
        scope.RequireHeld();
        scope.RequireOwnerKind(ownerKind);
        if (!ArtifactStorageQuotaOwnerKinds.IsKnown(ownerKind) || ownerResourceId == Guid.Empty || operationId == Guid.Empty)
            throw ArtifactStorageQuotaRules.Invalid("artifact.storage_quota.request.invalid");
        try
        {
            var staged = scope.Db.ChangeTracker.Entries<ArtifactStorageAdmissionReservation>().Where(entry =>
                entry.State == EntityState.Added && entry.Entity.TargetOrganizationId == scope.Target && entry.Entity.OwnerKind == ownerKind &&
                entry.Entity.OwnerResourceId == ownerResourceId && entry.Entity.OperationId == operationId).Select(entry => entry.Entity).SingleOrDefault();
            if (staged is not null) { RequireAdmission(staged); return staged; }
            var row = await scope.Db.ArtifactStorageAdmissionReservations.AsNoTracking().SingleOrDefaultAsync(value =>
                value.TargetOrganizationId == scope.Target && value.OwnerKind == ownerKind &&
                value.OwnerResourceId == ownerResourceId && value.OperationId == operationId, cancellationToken);
            if (row is not null) RequireAdmission(row);
            scope.RequireHeld(); return row;
        }
        catch (DbException) { throw Unavailable(); }
    }

    internal async Task<ArtifactStorageAdmissionReservation> ReserveAsync(ArtifactStorageAdmissionScope scope,
        ArtifactStorageQuotaAdmission request, CancellationToken cancellationToken)
    {
        scope.RequireHeld();
        var value = ArtifactStorageQuotaRules.Normalize(request, _limits);
        if (value.TargetOrganizationId != scope.Target) throw ArtifactStorageQuotaRules.Invalid("artifact.storage_quota.request.invalid");
        scope.RequireOwner(value);
        var fingerprint = ArtifactStorageQuotaRules.Fingerprint(value);
        var existing = await FindOperationAsync(scope, value.OwnerKind, value.OwnerResourceId, value.OperationId, cancellationToken);
        if (existing is not null)
        {
            // Admission time, generated owner and original storage pin are taken from the
            // exact persisted winner by the caller before constructing a replay intent.
            if (existing.AdmissionFingerprint != fingerprint)
                throw ArtifactStorageQuotaRules.Invalid("artifact.storage_quota.idempotency_conflict");
            return existing;
        }
        try
        {
            // Charge each canonical file once; a version without files uses its legacy
            // scalar. Materialized reservations are excluded, so conversion replaces charge.
            if (await scope.Db.ArtifactFiles.AnyAsync(file => file.FileSizeBytes < 0, cancellationToken) ||
                await scope.Db.ArtifactVersions.AnyAsync(version => version.FileSizeBytes < 0 &&
                    !scope.Db.ArtifactFiles.Any(file => file.ArtifactVersionId == version.Id), cancellationToken))
                throw ArtifactStorageQuotaRules.Invalid("artifact.upload.tenant_quota_exceeded");
            var canonicalFiles = await scope.Db.ArtifactFiles.SumAsync(file => (long?)file.FileSizeBytes, cancellationToken) ?? 0;
            var legacyVersions = await scope.Db.ArtifactVersions.Where(version => !scope.Db.ArtifactFiles.Any(file => file.ArtifactVersionId == version.Id))
                .SumAsync(version => (long?)version.FileSizeBytes, cancellationToken) ?? 0;
            if (canonicalFiles < 0 || legacyVersions < 0 || canonicalFiles > long.MaxValue - legacyVersions)
                throw ArtifactStorageQuotaRules.Invalid("artifact.upload.tenant_quota_exceeded");
            var testOutputs = await scope.Db.Set<ArtimationRecipeTestOutput>().Where(x=>x.TargetOrganizationId==scope.Target)
                .SumAsync(x=>(long?)x.ExpectedBytes,cancellationToken) ?? 0;
            var stored = checked(canonicalFiles + legacyVersions + testOutputs);
            var reserved = await Charged(scope).SumAsync(row => (long?)row.ExpectedBytes, cancellationToken) ?? 0;
            var legacy = await LegacyUnsettled(scope).SumAsync(session => (long?)session.ExpectedBytes, cancellationToken) ?? 0;
            var pending = PendingCharge(scope, null, _limits.TenantQuotaBytes);
            if (!ArtifactStorageQuotaRules.Fits(stored, reserved, legacy, value.ExpectedBytes, _limits.TenantQuotaBytes) ||
                pending > _limits.TenantQuotaBytes - value.ExpectedBytes - stored - reserved - legacy)
                throw ArtifactStorageQuotaRules.Invalid("artifact.upload.tenant_quota_exceeded");
            if (value.BatchId is Guid batch)
            {
                var batchReserved = await Charged(scope).Where(row => row.BatchId == batch)
                    .SumAsync(row => (long?)row.ExpectedBytes, cancellationToken) ?? 0;
                var batchLegacy = await LegacyUnsettled(scope).Where(session => session.BatchId == batch)
                    .SumAsync(session => (long?)session.ExpectedBytes, cancellationToken) ?? 0;
                var pendingBatch = PendingCharge(scope, batch, _limits.MaxBatchBytes);
                if (!ArtifactStorageQuotaRules.Fits(0, batchReserved, batchLegacy, value.ExpectedBytes, _limits.MaxBatchBytes) ||
                    pendingBatch > _limits.MaxBatchBytes - value.ExpectedBytes - batchReserved - batchLegacy)
                    throw ArtifactStorageQuotaRules.Invalid("artifact.upload.batch_quota_exceeded");
            }
            // No provider call is legal here. The exact owned transaction keeps the
            // budget row locked until owner+reservation+local audit commit atomically.
            scope.RequireHeld();
            var row = new ArtifactStorageAdmissionReservation
            {
                TargetOrganizationId = value.TargetOrganizationId, OwnerKind = value.OwnerKind,
                OwnerResourceId = value.OwnerResourceId, OwnerId = value.OwnerId, OperationId = value.OperationId,
                ArtifactUploadSessionId = value.OwnerKind == ArtifactStorageQuotaOwnerKinds.OrdinaryUpload ? value.OwnerId : null,
                InvocationOutputStageId = value.OwnerKind == ArtifactStorageQuotaOwnerKinds.InvocationStage ? value.OwnerId : null,
                BatchId = value.BatchId, ExpectedBytes = value.ExpectedBytes, ExpectedSha256 = value.ExpectedSha256,
                StorageBindingId = value.StorageBindingId, StorageBindingFingerprint = value.StorageBindingFingerprint,
                OwnerFingerprint = value.OwnerFingerprint, AdmissionFingerprint = fingerprint, AdmittedAtUtc = value.AdmittedAtUtc
            };
            scope.Db.ArtifactStorageAdmissionReservations.Add(row); return row;
        }
        catch (DbException) { throw Unavailable(); }
    }

    internal async Task<ArtifactStorageAdmissionReservation> LoadForSettlementAsync(ArtifactStorageAdmissionScope scope,
        Guid reservationId, Guid expectedConcurrencyToken, CancellationToken cancellationToken)
    {
        scope.RequireHeld();
        if (reservationId == Guid.Empty || expectedConcurrencyToken == Guid.Empty)
            throw ArtifactStorageQuotaRules.Invalid("artifact.storage_quota.request.invalid");
        try
        {
            var row = await scope.Db.ArtifactStorageAdmissionReservations.AsNoTracking().SingleOrDefaultAsync(value =>
                value.Id == reservationId && value.TargetOrganizationId == scope.Target, cancellationToken) ??
                throw ArtifactStorageQuotaRules.Invalid("artifact.storage_quota.provenance.invalid");
            RequireAdmission(row);
            if (row.ConcurrencyToken != expectedConcurrencyToken) throw new ArtifactUploadConcurrencyException(
                "Artifact storage admission changed before settlement.");
            var tracked = scope.Db.ArtifactStorageAdmissionReservations.Local.SingleOrDefault(value => value.Id == row.Id);
            if (tracked is not null)
            {
                if (scope.Db.Entry(tracked).State != EntityState.Unchanged) throw ArtifactStorageAdmissionScope.InvalidScope();
                scope.Db.Entry(tracked).State = EntityState.Detached;
            }
            scope.RequireHeld(); scope.Db.ArtifactStorageAdmissionReservations.Attach(row); return row;
        }
        catch (DbException) { throw Unavailable(); }
    }

    internal void MarkCleanupPending(ArtifactStorageAdmissionScope scope, ArtifactStorageAdmissionReservation row, DateTime occurredAtUtc)
    {
        RequireTracked(scope, row, ArtifactStorageQuotaReservationStates.Reserved);
        // The matching owner must be durably aborted by this same transaction. Provider
        // cleanup runs afterward; a failed/cancelled call keeps the reservation charged.
        var observation = ArtimationFingerprint.ComputeObject(new
        { Kind = "DurableAbortFence", row.Id, row.TargetOrganizationId, row.AdmissionFingerprint, row.OwnerId });
        Transition(scope, row, ArtifactStorageQuotaReservationStates.CleanupPending, null, observation, occurredAtUtc);
    }

    internal void Materialize(ArtifactStorageAdmissionScope scope, ArtifactStorageAdmissionReservation row,
        ArtifactVersion version, ArtifactStorageVerifiedCompletion proof, DateTime occurredAtUtc)
    {
        RequireTracked(scope, row, ArtifactStorageQuotaReservationStates.Reserved);
        if (row.OwnerKind != ArtifactStorageQuotaOwnerKinds.OrdinaryUpload || version.Id == Guid.Empty ||
            scope.Db.Entry(version).State != EntityState.Added) throw ArtifactStorageAdmissionScope.InvalidScope();
        scope.AuthorizeTerminal(proof);
        Transition(scope, row, ArtifactStorageQuotaReservationStates.Materialized, version.Id, proof.ObservationFingerprint, occurredAtUtc);
    }

    internal void Consume(ArtifactStorageAdmissionScope scope, ArtifactStorageAdmissionReservation row,
        ArtifactVersion version, ArtifactStorageVerifiedConsumption proof, DateTime occurredAtUtc)
    {
        RequireTracked(scope, row, ArtifactStorageQuotaReservationStates.Reserved);
        if (row.OwnerKind != ArtifactStorageQuotaOwnerKinds.InvocationStage || proof.Identity.ReservationId != row.Id ||
            version.Id == Guid.Empty || scope.Db.Entry(version).State != EntityState.Added) throw ArtifactStorageAdmissionScope.InvalidScope();
        scope.AuthorizeConsumption(proof);
        Transition(scope, row, ArtifactStorageQuotaReservationStates.Materialized, version.Id, proof.ObservationFingerprint, occurredAtUtc);
    }
    internal void Release(ArtifactStorageAdmissionScope scope, ArtifactStorageAdmissionReservation row,
        ArtifactStorageVerifiedCleanup proof, DateTime occurredAtUtc)
    {
        RequireTracked(scope, row, ArtifactStorageQuotaReservationStates.CleanupPending);
        scope.AuthorizeTerminal(proof);
        Transition(scope, row, ArtifactStorageQuotaReservationStates.Released, null, proof.ObservationFingerprint, occurredAtUtc);
    }

    private void RequireTracked(ArtifactStorageAdmissionScope scope, ArtifactStorageAdmissionReservation row, string expectedState)
    {
        scope.RequireHeld(); scope.RequireOwner(RequireAdmission(row));
        if (row.TargetOrganizationId != scope.Target || row.State != expectedState || scope.Db.Entry(row).State != EntityState.Unchanged)
            throw ArtifactStorageAdmissionScope.InvalidScope();
    }
    private static void Transition(ArtifactStorageAdmissionScope scope, ArtifactStorageAdmissionReservation row, string state,
        Guid? versionId, string observationFingerprint, DateTime occurredAtUtc)
    {
        var from = row.State; var time = ArtimationInvocationOutputRules.Microseconds(occurredAtUtc);
        if (time < row.AdmittedAtUtc) throw ArtifactStorageQuotaRules.Invalid("artifact.storage_quota.provenance.invalid");
        row.State = state; row.ArtifactVersionId = versionId; row.ConcurrencyToken = Guid.NewGuid();
        row.SettledAtUtc = ArtifactStorageQuotaReservationStates.IsTerminal(state) ? time : null;
        var observation = new ArtifactStorageAdmissionSettlement
        {
            ReservationId = row.Id, TargetOrganizationId = row.TargetOrganizationId,
            SequenceNumber = from == ArtifactStorageQuotaReservationStates.CleanupPending ? 2 : 1,
            FromState = from, ToState = state, AdmissionFingerprint = row.AdmissionFingerprint,
            ObservationFingerprint = observationFingerprint, ArtifactVersionId = versionId,
            OccurredAtUtc = time, ResultingConcurrencyToken = row.ConcurrencyToken
        };
        observation.SettlementFingerprint = ArtifactStorageQuotaRules.SettlementFingerprint(observation);
        scope.Db.ArtifactStorageAdmissionSettlements.Add(observation);
    }
    // Multiple sibling reservations may be staged before the one owned Save. They
    // are charged here as well; a database-only sum would miss that atomic batch.
    private long PendingCharge(ArtifactStorageAdmissionScope scope, Guid? batch, long maximum)
    {
        long total = 0;
        foreach (var entry in scope.Db.ChangeTracker.Entries<ArtifactStorageAdmissionReservation>().Where(entry =>
            entry.State == EntityState.Added && entry.Entity.TargetOrganizationId == scope.Target &&
            (!batch.HasValue || entry.Entity.BatchId == batch)))
        {
            RequireAdmission(entry.Entity);
            if (entry.Entity.State != ArtifactStorageQuotaReservationStates.Reserved || entry.Entity.ExpectedBytes > maximum - total)
                throw ArtifactStorageQuotaRules.Invalid(batch.HasValue ? "artifact.upload.batch_quota_exceeded" : "artifact.upload.tenant_quota_exceeded");
            total += entry.Entity.ExpectedBytes;
        }
        return total;
    }
    // Non-terminal expiry/status alone cannot prove provider cleanup. Include every
    // unledgered session without a materialized version, even Failed/Aborted/expired.
    // Migration/adoption must reconcile these conservatively without guessed old pins.
    private static IQueryable<ArtifactUploadSession> LegacyUnsettled(ArtifactStorageAdmissionScope scope) =>
        scope.Db.ArtifactUploadSessions.AsNoTracking().Where(session => session.OrganizationId == scope.Target &&
            !session.ArtifactVersionId.HasValue && !scope.Db.ArtifactStorageAdmissionReservations.Any(row =>
                row.ArtifactUploadSessionId == session.Id && row.TargetOrganizationId == scope.Target));

    private static IQueryable<ArtifactStorageAdmissionReservation> Charged(ArtifactStorageAdmissionScope scope) =>
        scope.Db.ArtifactStorageAdmissionReservations.AsNoTracking().Where(row => row.TargetOrganizationId == scope.Target &&
            (row.State == ArtifactStorageQuotaReservationStates.Reserved || row.State == ArtifactStorageQuotaReservationStates.CleanupPending));

    internal ArtifactStorageQuotaAdmission RequireAdmission(ArtifactStorageAdmissionReservation row)
    {
        if (row.SchemaVersion != ArtifactStorageQuotaRules.SchemaVersion) throw ArtifactStorageQuotaRules.Invalid("artifact.storage_quota.provenance.invalid");
        var value = ArtifactStorageQuotaRules.NormalizeStored(new(row.TargetOrganizationId, row.OwnerKind, row.OwnerResourceId,
            row.OwnerId, row.OperationId, row.BatchId, row.ExpectedBytes, row.ExpectedSha256, row.StorageBindingId,
            row.StorageBindingFingerprint, row.OwnerFingerprint, row.AdmittedAtUtc));
        if (row.AdmittedAtUtc != value.AdmittedAtUtc || row.AdmissionFingerprint != ArtifactStorageQuotaRules.Fingerprint(value) ||
            (row.OwnerKind == ArtifactStorageQuotaOwnerKinds.OrdinaryUpload
                ? row.ArtifactUploadSessionId != row.OwnerId || row.InvocationOutputStageId.HasValue
                : row.InvocationOutputStageId != row.OwnerId || row.ArtifactUploadSessionId.HasValue))
            throw ArtifactStorageQuotaRules.Invalid("artifact.storage_quota.provenance.invalid");
        return value;
    }

    private static ArtifactObjectStorageUnavailableException Unavailable() => new("Atomic Artifact storage admission is unavailable.");
}
