using System.Data;
using System.Data.Common;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Data.Tenant.Artifacts;

internal interface IArtifactStorageAdmissionScopeFactory
{
    Task<ArtifactStorageAdmissionScope> OpenOrdinaryAsync(TenantDbContext db, Guid targetOrganizationId, CancellationToken cancellationToken);
    Task<ArtifactStorageAdmissionScope> OpenInvocationAsync(ArtimationRunnerLeaseOperationScope operation, CancellationToken cancellationToken);
    Task<ArtifactStorageAdmissionScope> OpenEvidenceAsync(ArtimationSucceededEvidenceAuthority authority, CancellationToken cancellationToken) => throw ArtifactStorageAdmissionScope.InvalidScope();
}

internal interface IArtifactStorageAdmissionOwnedFence : IAsyncDisposable
{
    TenantDbContext Db { get; }
    Guid Target { get; }
    string AdmissionOwnerKind { get; }
    ArtimationSucceededEvidenceAuthority? ConsumerAuthority => null;
    void RequireOwner(ArtifactStorageQuotaAdmission admission);
    bool IsHeld { get; }
    Task CommitAsync(CancellationToken cancellationToken);
}

internal interface IArtifactStorageAdmissionBudgetFence : IAsyncDisposable
{
    TenantDbContext Db { get; }
    Guid Target { get; }
    bool IsHeld { get; }
}

internal interface IArtifactStorageAdmissionBudgetFenceProvider
{
    Task<IArtifactStorageAdmissionBudgetFence> AcquireAsync(ArtifactStorageAdmissionScope scope, CancellationToken cancellationToken);
}

// Server-created scope is exact-context transaction ownership only, not a standalone storage-I/O credential.
// Stage construction additionally derives the mandatory live callback from the canonical G operation.
internal sealed class ArtifactStorageAdmissionScope : IAsyncDisposable
{
    private readonly IArtifactStorageAdmissionOwnedFence _owned;
    private readonly Func<CancellationToken, Task> _requireCurrent;
    private IArtifactStorageAdmissionBudgetFence? _budget;
    private readonly Dictionary<Guid, object> _terminalProofs = new();
    private Func<CancellationToken, Task>? _additionalAuthority;
    private bool _committed;
    private bool _disposed;
    internal TenantDbContext Db => _owned.Db;
    internal Guid Target => _owned.Target;
    internal bool IsCommitted => _committed;

    internal ArtifactStorageAdmissionScope(TenantDbContext db, Guid target, IArtifactStorageAdmissionOwnedFence owned,
        Func<CancellationToken, Task> requireCurrent)
    {
        _owned = owned ?? throw new ArgumentNullException(nameof(owned));
        _requireCurrent = requireCurrent ?? throw new ArgumentNullException(nameof(requireCurrent));
        if (!ReferenceEquals(db, owned.Db) || target == Guid.Empty || target != owned.Target || !owned.IsHeld)
            throw InvalidScope();
    }
    internal void RequireHeld(bool requireBudget = true)
    {
        if (_disposed || _committed || !_owned.IsHeld || requireBudget &&
            (_budget is null || !_budget.IsHeld || !ReferenceEquals(_budget.Db, Db) || _budget.Target != Target))
            throw InvalidScope();
    }
    internal void RequireOwner(ArtifactStorageQuotaAdmission admission)
    {
        RequireHeld();
        if (admission.TargetOrganizationId != Target || admission.OwnerKind != _owned.AdmissionOwnerKind) throw InvalidScope();
        _owned.RequireOwner(admission);
    }
    internal void RequireOwnerKind(string kind)
    {
        RequireHeld();
        if (kind != _owned.AdmissionOwnerKind) throw InvalidScope();
    }
    internal void SetBudget(IArtifactStorageAdmissionBudgetFence budget)
    {
        RequireHeld(false);
        if (_budget is not null || !budget.IsHeld || !ReferenceEquals(budget.Db, Db) || budget.Target != Target)
            throw InvalidScope();
        _budget = budget;
    }
    internal void AuthorizeTerminal(ArtifactStorageVerifiedCompletion proof)
    {
        RequireHeld();
        if (proof.Identity.Target != Target || !_terminalProofs.TryAdd(proof.Identity.ReservationId, proof)) throw InvalidScope();
    }
    internal void AuthorizeTerminal(ArtifactStorageVerifiedCleanup proof)
    {
        RequireHeld();
        if (proof.Identity.Target != Target || !_terminalProofs.TryAdd(proof.Identity.ReservationId, proof)) throw InvalidScope();
    }
    internal void AuthorizeConsumption(ArtifactStorageVerifiedConsumption proof)
    {
        RequireOwnerKind(ArtifactStorageQuotaOwnerKinds.InvocationStage);
        if (!ReferenceEquals(_owned.ConsumerAuthority, proof.Authority) || !ReferenceEquals(proof.Authority.Db, Db) ||
            proof.Identity.Target != Target || !_terminalProofs.TryAdd(proof.Identity.ReservationId, proof)) throw InvalidScope();
    }
    internal void AuthorizeStageCompletion(ArtifactStorageVerifiedCompletion proof)
    {
        RequireOwnerKind(ArtifactStorageQuotaOwnerKinds.InvocationStage);
        AuthorizeTerminal(proof);
    }
    internal void RequireStageCompletion(Arty.Api.Data.Tenant.Entities.ArtimationInvocationOutputStage stage,
        Arty.Api.Data.Tenant.Entities.ArtimationInvocationOutputStageReceipt receipt)
    {
        RequireOwnerKind(ArtifactStorageQuotaOwnerKinds.InvocationStage);
        var reservation = Db.ArtifactStorageAdmissionReservations.AsNoTracking().SingleOrDefault(value =>
            value.InvocationOutputStageId == stage.Id && value.TargetOrganizationId == Target) ?? throw InvalidScope();
        if (reservation.State != ArtifactStorageQuotaReservationStates.Reserved ||
            !_terminalProofs.TryGetValue(reservation.Id, out var value) || value is not ArtifactStorageVerifiedCompletion proof)
            throw InvalidScope();
        var identity = ArtifactPinnedStorageTransferIdentity.FromStage(stage, reservation);
        if (proof.Identity != identity || stage.State != Arty.Application.Artimation.Evidence.ArtimationInvocationOutputStageStates.Quarantined ||
            receipt.StageId != stage.Id || receipt.TargetOrganizationId != Target || receipt.AdmissionFingerprint != stage.AdmissionFingerprint ||
            receipt.ObjectKey != identity.ObjectKey || receipt.ObjectVersionId != proof.ObjectVersion || receipt.FileSizeBytes != identity.Bytes ||
            receipt.Sha256Hex != identity.Sha256 || receipt.PartsFingerprint != proof.PartsFingerprint || receipt.VerifiedAtUtc != stage.CompletedAtUtc)
            throw InvalidScope();
    }
    internal void RequireTerminal(Arty.Api.Data.Tenant.Entities.ArtifactStorageAdmissionReservation reservation,
        Arty.Api.Data.Tenant.Entities.ArtifactStorageAdmissionSettlement observation)
    {
        RequireHeld();
        if (!_terminalProofs.TryGetValue(reservation.Id, out var proof)) throw InvalidScope();
        ArtifactPinnedStorageTransferIdentity identity;
        string observationFingerprint;
        switch (proof)
        {
            case ArtifactStorageVerifiedCompletion complete when reservation.State == ArtifactStorageQuotaReservationStates.Materialized:
                identity = complete.Identity; observationFingerprint = complete.ObservationFingerprint; break;
            case ArtifactStorageVerifiedConsumption consumption when reservation.State == ArtifactStorageQuotaReservationStates.Materialized:
                if (!ReferenceEquals(_owned.ConsumerAuthority, consumption.Authority)) throw InvalidScope();
                consumption.RequireVersion(Db, reservation);
                identity = consumption.Identity; observationFingerprint = consumption.ObservationFingerprint; break;
            case ArtifactStorageVerifiedCleanup cleanup when reservation.State == ArtifactStorageQuotaReservationStates.Released:
                identity = cleanup.Identity; observationFingerprint = cleanup.ObservationFingerprint; break;
            default: throw InvalidScope();
        }
        if (identity.ReservationId != reservation.Id || identity.Target != Target || identity.OwnerId != reservation.OwnerId ||
            identity.AdmissionFingerprint != reservation.AdmissionFingerprint || identity.BindingId != reservation.StorageBindingId ||
            identity.BindingFingerprint != reservation.StorageBindingFingerprint || identity.Bytes != reservation.ExpectedBytes ||
            identity.Sha256 != reservation.ExpectedSha256 || observation.ObservationFingerprint != observationFingerprint) throw InvalidScope();
        if (reservation.OwnerKind == ArtifactStorageQuotaOwnerKinds.OrdinaryUpload)
        {
            var session = Db.ArtifactUploadSessions.Local.SingleOrDefault(value => value.Id == reservation.OwnerId) ?? throw InvalidScope();
            if (ArtifactPinnedStorageTransferIdentity.FromOrdinary(session, reservation) != identity) throw InvalidScope();
            if (reservation.State == ArtifactStorageQuotaReservationStates.Materialized)
            {
                var complete = (ArtifactStorageVerifiedCompletion)proof;
                var version = Db.ArtifactVersions.Local.SingleOrDefault(value => value.Id == reservation.ArtifactVersionId) ?? throw InvalidScope();
                var files = Db.ArtifactFiles.Local.Where(value => value.ArtifactVersionId == version.Id).ToArray();
                if (Db.Entry(version).State != EntityState.Added || version.ArtifactId != session.ArtifactId ||
                    session.Status != Arty.Application.Artifacts.ArtifactUploadSessionStates.Quarantined || session.ArtifactVersionId != version.Id ||
                    version.StorageState != Arty.Application.Artifacts.ArtifactStorageStates.Quarantined ||
                    version.StorageObjectKey != identity.ObjectKey || version.FileSizeBytes != identity.Bytes || version.Sha256Hash != identity.Sha256 ||
                    version.ObjectVersion != complete.ObjectVersion || files.Length != 1 || Db.Entry(files[0]).State != EntityState.Added ||
                    files[0].StorageObjectKey != identity.ObjectKey || files[0].FileSizeBytes != identity.Bytes || files[0].Sha256Hash != identity.Sha256 ||
                    files[0].ObjectVersion != complete.ObjectVersion || files[0].StorageState != version.StorageState) throw InvalidScope();
            }
            else if (session.Status != Arty.Application.Artifacts.ArtifactUploadSessionStates.Aborted) throw InvalidScope();
        }
        else
        {
            // Staged bytes cannot create an early Artifact version. The later successful
            // Step176 materialization coordinator must add its own exact consumer proof.
            if (reservation.State == ArtifactStorageQuotaReservationStates.Materialized)
            { if (proof is not ArtifactStorageVerifiedConsumption) throw InvalidScope(); return; }
            var stage = Db.ArtimationInvocationOutputStages.Local.SingleOrDefault(value => value.Id == reservation.OwnerId) ?? throw InvalidScope();
            if (stage.State != Arty.Application.Artimation.Evidence.ArtimationInvocationOutputStageStates.Aborted ||
                ArtifactPinnedStorageTransferIdentity.FromStage(stage, reservation) != identity) throw InvalidScope();
        }
    }
    internal void SetAdditionalAuthority(Func<CancellationToken, Task> requireCurrent)
    {
        RequireHeld();
        if (_additionalAuthority is not null) throw InvalidScope();
        _additionalAuthority = requireCurrent ?? throw new ArgumentNullException(nameof(requireCurrent));
    }
    internal async Task SaveAndCommitAsync(CancellationToken cancellationToken)
    {
        RequireHeld();
        await _requireCurrent(cancellationToken);
        if (_additionalAuthority is not null) await _additionalAuthority(cancellationToken);
        RequireHeld();
        try
        {
            using var proof = Db.UseArtifactStorageAdmissionScope(this);
            await Db.SaveChangesAsync(cancellationToken);
            await _requireCurrent(cancellationToken);
        if (_additionalAuthority is not null) await _additionalAuthority(cancellationToken);
            RequireHeld();
            await _owned.CommitAsync(cancellationToken);
            _committed = true;
        }
        catch (DbUpdateConcurrencyException) { throw new ArtifactUploadConcurrencyException("Artifact storage admission changed before its owned commit."); }
        catch (Exception error) when (error is DbException or DbUpdateException)
        { throw new ArtifactObjectStorageUnavailableException("Atomic Artifact storage admission is unavailable."); }
    }
    public async ValueTask DisposeAsync()
    {
        if (_disposed) return; _disposed = true;
        if (!_committed) Db.ChangeTracker.Clear();
        // Release the transaction before the injected local budget mutex. PostgreSQL row
        // locks also end with that transaction; no scope or fence survives a provider await.
        try { await _owned.DisposeAsync(); }
        finally { if (_budget is not null) await _budget.DisposeAsync(); }
    }
    internal static ArtifactUploadConcurrencyException InvalidScope() => new(
        "Artifact storage admission requires its exact active server-owned tenant transaction and budget fence.");
}

internal sealed class ArtifactStorageAdmissionScopeFactory(IArtimationConnectionExecutionAuthority connections)
    : IArtifactStorageAdmissionScopeFactory
{
    private readonly IArtimationConnectionExecutionAuthority _connections = connections ?? throw new ArgumentNullException(nameof(connections));
    public async Task<ArtifactStorageAdmissionScope> OpenOrdinaryAsync(TenantDbContext db, Guid targetOrganizationId, CancellationToken cancellationToken)
    {
        RequireCleanPostgres(db, targetOrganizationId);
        IDbContextTransaction? transaction = null;
        try
        {
            transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
            return new(db, targetOrganizationId, new OwnedFence(db, targetOrganizationId, transaction, null), static _ => Task.CompletedTask);
        }
        catch (DbException) { if (transaction is not null) await transaction.DisposeAsync(); throw Unavailable(); }
        catch { if (transaction is not null) await transaction.DisposeAsync(); throw; }
    }

    public async Task<ArtifactStorageAdmissionScope> OpenInvocationAsync(ArtimationRunnerLeaseOperationScope operation, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operation);
        var db = operation.Db; var target = operation.Target;
        RequireCleanPostgres(db, target);
        await operation.RequireCurrentAsync(true, true, cancellationToken);
        var binding = operation.Job.ExecutionBinding;
        var source = await _connections.AcquireAsync(db, target, binding.ConnectionId, binding.ConnectionVersionId,
            binding.ConnectionFingerprint, cancellationToken);
        IDbContextTransaction? legacy = null;
        try
        {
            if (!source.OwnsTenantTransaction)
            {
                legacy = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
                _ = await db.ArtimationConnections.FromSqlInterpolated(
                    $"SELECT * FROM artimation_connections WHERE \"Id\" = {binding.ConnectionId} AND \"TargetOrganizationId\" = {target} FOR UPDATE")
                    .AsNoTracking().SingleAsync(cancellationToken);
                await _connections.RequireAsync(db, target, binding.ConnectionId, binding.ConnectionVersionId,
                    binding.ConnectionFingerprint, cancellationToken);
            }
            var transaction = db.Database.CurrentTransaction ?? throw ArtifactStorageAdmissionScope.InvalidScope();
            var owned = new OwnedFence(db, target, transaction, source, ownsLegacyTransaction: legacy is not null, operation: operation);
            return new(db, target, owned, async ct =>
            {
                await _connections.RequireAsync(db, target, binding.ConnectionId, binding.ConnectionVersionId,
                    binding.ConnectionFingerprint, ct);
                await operation.RequireCurrentAsync(true, true, ct);
            });
        }
        catch (DbException)
        {
            try { if (legacy is not null) await legacy.DisposeAsync(); }
            finally { await source.DisposeAsync(); }
            throw Unavailable();
        }
        catch
        {
            try { if (legacy is not null) await legacy.DisposeAsync(); }
            finally { await source.DisposeAsync(); }
            throw;
        }
    }

    public async Task<ArtifactStorageAdmissionScope> OpenEvidenceAsync(ArtimationSucceededEvidenceAuthority authority, CancellationToken ct)
    {
        var db = authority.Db; var target = authority.Target;
        RequireCleanPostgres(db, target); await authority.RequireForCommitAsync(ct);
        var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        try { return new(db, target, new EvidenceOwnedFence(db, transaction, authority), authority.RequireForCommitAsync); }
        catch { await transaction.DisposeAsync(); throw; }
    }
    private sealed class EvidenceOwnedFence(TenantDbContext db, IDbContextTransaction transaction,
        ArtimationSucceededEvidenceAuthority authority) : IArtifactStorageAdmissionOwnedFence
    {
        private bool _committed, _disposed;
        public TenantDbContext Db => db;
        public Guid Target => authority.Target;
        public string AdmissionOwnerKind => ArtifactStorageQuotaOwnerKinds.InvocationStage;
        public ArtimationSucceededEvidenceAuthority? ConsumerAuthority => authority;
        public bool IsHeld => !_committed && !_disposed && ReferenceEquals(db.Database.CurrentTransaction, transaction);
        public void RequireOwner(ArtifactStorageQuotaAdmission value)
        {
            if (!IsHeld || value.TargetOrganizationId != Target || value.OwnerKind != AdmissionOwnerKind || value.BatchId.HasValue) throw ArtifactStorageAdmissionScope.InvalidScope();
            var stage = db.ArtimationInvocationOutputStages.Local.SingleOrDefault(x => x.Id == value.OwnerId) ??
                db.ArtimationInvocationOutputStages.AsNoTracking().SingleOrDefault(x => x.Id == value.OwnerId) ?? throw ArtifactStorageAdmissionScope.InvalidScope();
            var admission = ArtimationInvocationOutputStageReader.ReadStage(stage);
            if (admission.TargetOrganizationId != Target || admission.JobId != authority.Job.Id || admission.AttemptId != authority.Job.Attempts.Single().Id ||
                admission.ExecutionBindingId != authority.Job.ExecutionBindingId || admission.ExecutionId != authority.Job.ExecutionId ||
                value.OwnerResourceId != admission.InvocationId || value.OperationId != admission.UploadOperationId || value.OwnerFingerprint != stage.AdmissionFingerprint ||
                value.ExpectedBytes != admission.Output.FileSizeBytes || value.ExpectedSha256 != admission.Output.Sha256Hex ||
                value.StorageBindingId != admission.StorageBindingId || value.StorageBindingFingerprint != admission.StorageBindingFingerprint ||
                value.AdmittedAtUtc != admission.AdmittedAtUtc) throw ArtifactStorageAdmissionScope.InvalidScope();
        }
        public async Task CommitAsync(CancellationToken ct)
        { if (!IsHeld) throw ArtifactStorageAdmissionScope.InvalidScope(); await transaction.CommitAsync(ct); _committed = true; }
        public async ValueTask DisposeAsync() { if (!_disposed) { _disposed = true; await transaction.DisposeAsync(); } }
    }
    private static ArtifactObjectStorageUnavailableException Unavailable() => new("Atomic Artifact storage admission is unavailable.");

    private static void RequireCleanPostgres(TenantDbContext db, Guid target)
    {
        ArgumentNullException.ThrowIfNull(db);
        if (target == Guid.Empty || db.ChangeTracker.HasChanges() || db.Database.CurrentTransaction is not null ||
            System.Transactions.Transaction.Current is not null)
            throw ArtifactStorageAdmissionScope.InvalidScope();
        // The installed production tenant provider is PostgreSQL. A missing transaction
        // implementation is unavailable, never an unsynchronized quota fallback.
        if (!db.Database.IsNpgsql()) throw new ArtifactObjectStorageUnavailableException(
            "Atomic Artifact storage admission is unavailable for the current tenant provider.");
    }

    private sealed class OwnedFence(TenantDbContext db, Guid target, IDbContextTransaction transaction,
        ArtimationConnectionAuthorityLease? source, bool ownsLegacyTransaction = false, ArtimationRunnerLeaseOperationScope? operation = null) : IArtifactStorageAdmissionOwnedFence
    {
        private bool _committed;
        private bool _disposed;
        public TenantDbContext Db => db;
        public Guid Target => target;
        public string AdmissionOwnerKind => operation is null ? ArtifactStorageQuotaOwnerKinds.OrdinaryUpload : ArtifactStorageQuotaOwnerKinds.InvocationStage;
        public void RequireOwner(ArtifactStorageQuotaAdmission admission)
        {
            if (admission.TargetOrganizationId != target || admission.OwnerKind != AdmissionOwnerKind || !IsHeld) throw ArtifactStorageAdmissionScope.InvalidScope();
            if (operation is null) return;
            var stage = db.ArtimationInvocationOutputStages.Local.SingleOrDefault(value => value.Id == admission.OwnerId) ??
                db.ArtimationInvocationOutputStages.AsNoTracking().SingleOrDefault(value => value.Id == admission.OwnerId) ?? throw ArtifactStorageAdmissionScope.InvalidScope();
            var value = ArtimationInvocationOutputStageReader.ReadStage(stage);
            if (admission.OwnerId != value.StageId || admission.OwnerResourceId != value.InvocationId || admission.OperationId != value.UploadOperationId ||
                admission.ExpectedBytes != value.Output.FileSizeBytes || admission.ExpectedSha256 != value.Output.Sha256Hex ||
                admission.StorageBindingId != value.StorageBindingId || admission.StorageBindingFingerprint != value.StorageBindingFingerprint ||
                admission.OwnerFingerprint != stage.AdmissionFingerprint || admission.AdmittedAtUtc != value.AdmittedAtUtc || admission.BatchId.HasValue ||
                value.TargetOrganizationId != operation.Target || value.JobId != operation.Job.Id || value.AttemptId != operation.Lease.AttemptId ||
                value.RunnerInstanceId != operation.Lease.RunnerInstanceId || value.ExecutionBindingId != operation.Job.ExecutionBindingId ||
                value.ExecutionId != operation.Job.ExecutionId || value.WorkloadBindingId != operation.Attempt.WorkloadBindingId ||
                value.WorkloadIdentityFingerprint != operation.Attempt.WorkloadIdentityFingerprint ||
                value.LeaseFingerprint != Arty.Application.Artimation.Evidence.ArtimationInvocationOutputRules.LeaseFingerprint(operation.Lease))
                throw ArtifactStorageAdmissionScope.InvalidScope();
        }
        public bool IsHeld => !_disposed && !_committed && ReferenceEquals(db.Database.CurrentTransaction, transaction) &&
            (source is null || !source.IsDisposed && !source.IsCommitted);
        public async Task CommitAsync(CancellationToken cancellationToken)
        {
            if (!IsHeld) throw ArtifactStorageAdmissionScope.InvalidScope();
            if (source is null || ownsLegacyTransaction) await transaction.CommitAsync(cancellationToken);
            if (source is not null) await source.CommitAsync(ownsLegacyTransaction ? CancellationToken.None : cancellationToken);
            _committed = true;
        }
        public async ValueTask DisposeAsync()
        {
            if (_disposed) return; _disposed = true;
            try { if (source is null || ownsLegacyTransaction) await transaction.DisposeAsync(); }
            finally { if (source is not null) await source.DisposeAsync(); }
        }
    }
}

internal sealed class PostgresArtifactStorageAdmissionBudgetFenceProvider : IArtifactStorageAdmissionBudgetFenceProvider
{
    public async Task<IArtifactStorageAdmissionBudgetFence> AcquireAsync(ArtifactStorageAdmissionScope scope, CancellationToken cancellationToken)
    {
        scope.RequireHeld(false);
        if (!scope.Db.Database.IsNpgsql()) throw ArtifactStorageAdmissionScope.InvalidScope();
        var transaction = scope.Db.Database.CurrentTransaction ?? throw ArtifactStorageAdmissionScope.InvalidScope();
        await scope.Db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO artifact_storage_admission_budgets (\"TargetOrganizationId\") VALUES ({scope.Target}) ON CONFLICT (\"TargetOrganizationId\") DO NOTHING",
            cancellationToken);
        _ = await scope.Db.ArtifactStorageAdmissionBudgets.FromSqlInterpolated(
            $"SELECT * FROM artifact_storage_admission_budgets WHERE \"TargetOrganizationId\" = {scope.Target} FOR UPDATE")
            .AsNoTracking().SingleAsync(cancellationToken);
        scope.RequireHeld(false);
        return new BudgetFence(scope.Db, scope.Target, transaction);
    }
    private sealed class BudgetFence(TenantDbContext db, Guid target, IDbContextTransaction transaction) : IArtifactStorageAdmissionBudgetFence
    {
        private bool _disposed;
        public TenantDbContext Db => db;
        public Guid Target => target;
        public bool IsHeld => !_disposed && ReferenceEquals(db.Database.CurrentTransaction, transaction);
        public ValueTask DisposeAsync() { _disposed = true; return ValueTask.CompletedTask; }
    }
}
