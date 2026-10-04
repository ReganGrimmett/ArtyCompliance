using System.Data.Common;
using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_manual_admission_commits_exact_receipt_binding_job_and_audit_then_replays_after_restart() => RunAsync(async (f, ct) =>
    {
        var service = f.Service();
        var command = f.Command("manual-atomic-restart");
        ArtimationRunAdmissionResult admitted;
        await using (var db = f.OpenTenant()) admitted = await service.AdmitManualAsync(db, f.Target, command, f.Current, ct);
        Assert.False(admitted.WasReplay);
        Assert.Equal(f.Target, admitted.Job.TargetOrganizationId);
        await using (var restart = f.OpenTenant())
        {
            await AssertAtomicCountsAsync(restart, 1, ct);
            var receipt = await restart.ArtimationRunAdmissions.AsNoTracking().SingleAsync(ct);
            var binding = await restart.ArtimationExecutionBindings.AsNoTracking().SingleAsync(ct);
            var job = await restart.ArtimationJobs.AsNoTracking().SingleAsync(ct);
            Assert.Equal(admitted.AdmissionId, receipt.Id);
            Assert.Equal(admitted.Job.Id, receipt.JobId);
            Assert.Equal(job.ExecutionBindingId, receipt.ExecutionBindingId);
            Assert.Equal(binding.Id, receipt.ExecutionBindingId);
            Assert.Equal(job.ExecutionId, binding.ExecutionId);
            Assert.Equal(f.UserId, receipt.RequestedByUserId);
            Assert.Equal(f.ActorOrganizationId, receipt.ActorOrganizationId);
            Assert.NotEqual(receipt.ActorOrganizationId, receipt.TargetOrganizationId);
            Assert.Equal(f.Target, receipt.TargetOrganizationId);
            Assert.Equal("ProviderDelegated", receipt.AccessPath);
            Assert.Equal("Consultant", receipt.Designation);
            Assert.Equal(f.AccessGrantId, receipt.AccessGrantId);
            Assert.Equal(receipt.ActorOrganizationId, binding.ActorOrganizationId);
            Assert.Equal(receipt.TargetOrganizationId, binding.TargetOrganizationId);
            Assert.Equal(f.ArtifactId, receipt.ArtifactDefinitionId);
            Assert.Equal(f.ArtifactVersionId, receipt.ArtifactDefinitionVersionId);
            Assert.Equal(f.RecipeId, receipt.ArtimationDefinitionId);
            Assert.Equal(f.RecipeVersionId, receipt.ArtimationVersionId);
            Assert.Equal(f.RuntimeId, receipt.ConnectionId);
            Assert.Equal(f.RuntimeVersionId, receipt.ConnectionVersionId);
            Assert.Equal(f.RuntimeFingerprint, binding.ConnectionFingerprint);
            Assert.Equal(binding.BindingFingerprint, job.BindingFingerprint);
            Assert.Equal(binding.ExecutablePlanFingerprint, job.ExecutablePlanFingerprint);
            Assert.Equal(ArtimationJobStates.Queued, job.State);
            Assert.Equal("Manual", receipt.OperationKind);
            Assert.Null(receipt.ParentJobId);
            Assert.Equal(1, receipt.RequestSchemaVersion);
            Assert.Matches("^[0-9a-f]{64}$", receipt.RequestFingerprint);
            Assert.Equal(0, receipt.CreatedAtUtc.Ticks % 10);
            var replay = await service.AdmitManualAsync(restart, f.Target, command, f.Current, ct);
            Assert.True(replay.WasReplay);
            Assert.Equal(admitted.AdmissionId, replay.AdmissionId);
            Assert.Equal(admitted.Job.Id, replay.Job.Id);
            await AssertAtomicCountsAsync(restart, 1, ct);
            Assert.DoesNotContain("secretref:", JsonSerializer.Serialize(replay), StringComparison.OrdinalIgnoreCase);
        }
        await using var changedDb = f.OpenTenant();
        var conflict = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => service.AdmitManualAsync(changedDb,
            f.Target, command with { TimeoutSeconds = 121 }, f.Current, ct));
        Assert.Equal(409, conflict.StatusCode);
        Assert.Equal("artimation.run.idempotency_conflict", conflict.Code);
        await using var final = f.OpenTenant();
        await AssertAtomicCountsAsync(final, 1, ct);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_manual_admission_same_key_race_has_one_commit_and_one_replay_without_orphans(bool legacy) => RunAsync(async (f, ct) =>
    {
        var barrier = legacy ? new FirstReceiptReadBarrier() : null;
        var commitGate = legacy ? null : new CommitGate();
        var command = f.Command("manual-concurrent-key", legacy);
        await using var firstDb = f.OpenTenant((IInterceptor?)barrier ?? commitGate);
        await using var secondDb = f.OpenTenant(barrier);
        var service = f.Service();
        var first = service.AdmitManualAsync(firstDb, f.Target, command, f.Current, ct);
        Task<ArtimationRunAdmissionResult>? second = null;
        ArtimationRunAdmissionResult[] results;
        try
        {
            if (commitGate is not null)
            {
                // Admitted destinations serialize at their production FOR UPDATE fence;
                // the competing admission cannot reach the receipt lookup before commit.
                await commitGate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct);
                await secondDb.Database.OpenConnectionAsync(ct);
                var pid = ((NpgsqlConnection)secondDb.Database.GetDbConnection()).ProcessID;
                second = service.AdmitManualAsync(secondDb, f.Target, command, f.Current, ct);
                await f.WaitForBlockingAsync(pid, ct);
                Assert.False(second.IsCompleted);
                await using (var outside = f.OpenTenant()) await AssertAtomicCountsAsync(outside, 0, ct);
                commitGate.Release();
            }
            else
            {
                // Legacy destination SHARE locks permit both empty receipt reads;
                // the actual target/key uniqueness conflict exercises bounded rollback/replay.
                second = service.AdmitManualAsync(secondDb, f.Target, command, f.Current, ct);
            }
            results = await Task.WhenAll(first, second!).WaitAsync(TimeSpan.FromSeconds(30), ct);
            if (barrier is not null) Assert.Equal(2, barrier.InitialReadCount);
        }
        finally
        {
            commitGate?.Release();
            try { await first; }
            finally { if (second is not null) await second; }
        }
        Assert.Single(results, value => !value.WasReplay);
        Assert.Single(results, value => value.WasReplay);
        Assert.Equal(results[0].AdmissionId, results[1].AdmissionId);
        Assert.Equal(results[0].Job.Id, results[1].Job.Id);
        Assert.Null(firstDb.Database.CurrentTransaction);
        Assert.Null(secondDb.Database.CurrentTransaction);
        await using var restart = f.OpenTenant();
        await AssertAtomicCountsAsync(restart, 1, ct);
        var binding = await restart.ArtimationExecutionBindings.AsNoTracking().SingleAsync(ct);
        Assert.Equal(legacy ? f.LegacyFingerprint : f.RuntimeFingerprint, binding.ConnectionFingerprint);
        var replay = await service.AdmitManualAsync(restart, f.Target, command, f.Current, ct);
        Assert.True(replay.WasReplay);
        Assert.Equal(results[0].AdmissionId, replay.AdmissionId);
        await AssertAtomicCountsAsync(restart, 1, ct);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_manual_admission_fences_live_source_or_legacy_connection_through_atomic_commit(bool legacy) => RunAsync(async (f, ct) =>
    {
        var gate = new CommitGate();
        await using var db = f.OpenTenant(gate);
        var service = f.Service();
        var command = f.Command("manual-revocation-fence", legacy);
        var admission = service.AdmitManualAsync(db, f.Target, command, f.Current, ct);
        await using var revoker = await f.OpenConnectionAsync(legacy, ct);
        await using var mutation = revoker.CreateCommand();
        mutation.CommandTimeout = 30;
        mutation.CommandText = legacy
            ? """UPDATE artimation_connections SET "Status" = 'Disabled', "ConcurrencyToken" = @token WHERE "Id" = @id"""
            : """UPDATE application_user_sync_sources SET "ConcurrencyToken" = @token WHERE "Id" = @id""";
        mutation.Parameters.AddWithValue("id", legacy ? f.LegacyId : f.SourceId);
        mutation.Parameters.AddWithValue("token", Guid.NewGuid());
        Task<int>? revocation = null;
        ArtimationRunAdmissionResult? committed = null;
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct);
            await using (var outside = f.OpenTenant()) await AssertAtomicCountsAsync(outside, 0, ct);
            revocation = mutation.ExecuteNonQueryAsync(ct);
            await f.WaitForBlockingAsync(revoker.ProcessID, ct);
            Assert.False(revocation.IsCompleted);
            gate.Release();
            committed = await admission.WaitAsync(TimeSpan.FromSeconds(20), ct);
            Assert.Equal(1, await revocation.WaitAsync(TimeSpan.FromSeconds(15), ct));
        }
        finally
        {
            gate.Release();
            try { await admission; }
            finally { if (revocation is not null) await revocation; }
        }
        Assert.False(Assert.IsType<ArtimationRunAdmissionResult>(committed).WasReplay);
        await using var restart = f.OpenTenant();
        await AssertAtomicCountsAsync(restart, 1, ct);
        // A historic receipt is readable, but it grants no fresh execution authority.
        var denial = await Assert.ThrowsAsync<ArtimationPolicyException>(() => service.AdmitManualAsync(
            restart, f.Target, command, f.Current, ct));
        Assert.Equal(legacy ? "artimation.connection.execution.invalid" : "artimation.connection.source.not_current", denial.Code);
        await AssertAtomicCountsAsync(restart, 1, ct);
        Assert.Equal(committed!.AdmissionId, (await restart.ArtimationRunAdmissions.AsNoTracking().SingleAsync(ct)).Id);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_manual_admission_commit_failure_rolls_back_every_receipt_row_and_context_retry_succeeds(bool legacy) => RunAsync(async (f, ct) =>
    {
        var failure = new FailingCommit { Armed = true };
        await using var db = f.OpenTenant(failure);
        var service = f.Service();
        var command = f.Command("manual-failed-commit-retry", legacy);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => service.AdmitManualAsync(db, f.Target, command, f.Current, ct));
        Assert.Equal("Synthetic manual admission commit failure.", error.Message);
        Assert.Null(db.Database.CurrentTransaction);
        Assert.Empty(db.ChangeTracker.Entries());
        await using (var restart = f.OpenTenant()) await AssertAtomicCountsAsync(restart, 0, ct);
        failure.Armed = false;
        var retry = await service.AdmitManualAsync(db, f.Target, command, f.Current, ct);
        Assert.False(retry.WasReplay);
        await using var verify = f.OpenTenant();
        await AssertAtomicCountsAsync(verify, 1, ct);
        Assert.Equal(retry.AdmissionId, (await verify.ArtimationRunAdmissions.AsNoTracking().SingleAsync(ct)).Id);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_manual_admission_rejects_caller_transaction_without_losing_or_committing_pending_work(bool legacy) => RunAsync(async (f, ct) =>
    {
        await using var db = f.OpenTenant();
        await using var caller = await db.Database.BeginTransactionAsync(ct);
        var pending = f.Audit("acceptance.manual.caller");
        db.ArtimationAuditEvents.Add(pending);
        await db.SaveChangesAsync(ct);
        var service = f.Service();
        var error = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => service.AdmitManualAsync(db,
            f.Target, f.Command("manual-caller-owned", legacy), f.Current, ct));
        Assert.Equal(409, error.StatusCode);
        Assert.Equal("artimation.run.transaction_conflict", error.Code);
        Assert.Same(caller, db.Database.CurrentTransaction);
        Assert.Same(pending, Assert.Single(db.ChangeTracker.Entries<ArtimationAuditEvent>()).Entity);
        Assert.Equal(EntityState.Unchanged, db.Entry(pending).State);
        await using (var outside = f.OpenTenant())
        {
            await AssertAtomicCountsAsync(outside, 0, ct);
            Assert.Empty(await outside.ArtimationAuditEvents.Where(value => value.EventType == pending.EventType).ToArrayAsync(ct));
        }
        await caller.CommitAsync(ct);
        await using var restart = f.OpenTenant();
        await AssertAtomicCountsAsync(restart, 0, ct);
        Assert.Equal(pending.Id, (await restart.ArtimationAuditEvents.SingleAsync(value => value.EventType == pending.EventType, ct)).Id);
    });

    [Fact]
    public Task PostgreSql_manual_admission_receipt_is_immutable_and_database_rejects_cross_target_or_version_pair_rebinding() => RunAsync(async (f, ct) =>
    {
        var service = f.Service();
        await using (var db = f.OpenTenant()) await service.AdmitManualAsync(db, f.Target, f.Command("manual-receipt-fks"), f.Current, ct);
        await using (var mutateDb = f.OpenTenant())
        {
            var receipt = await mutateDb.ArtimationRunAdmissions.SingleAsync(ct);
            receipt.RequestFingerprint = new string('f', 64);
            var immutable = await Assert.ThrowsAsync<InvalidOperationException>(() => mutateDb.SaveChangesAsync(ct));
            Assert.Equal("Artimation run admission receipts are immutable.", immutable.Message);
            mutateDb.ChangeTracker.Clear();
            mutateDb.ArtimationRunAdmissions.Remove(await mutateDb.ArtimationRunAdmissions.SingleAsync(ct));
            var deletion = await Assert.ThrowsAsync<InvalidOperationException>(() => mutateDb.SaveChangesAsync(ct));
            Assert.Equal("Artimation run admission receipts are immutable.", deletion.Message);
        }
        await using var restart = f.OpenTenant();
        var original = await restart.ArtimationRunAdmissions.AsNoTracking().SingleAsync(ct);
        var target = await Assert.ThrowsAsync<PostgresException>(() => restart.Database.ExecuteSqlInterpolatedAsync(
            $"""UPDATE artimation_run_admissions SET "TargetOrganizationId" = {f.ForeignTarget} WHERE "Id" = {original.Id}""", ct));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, target.SqlState);
        var version = await Assert.ThrowsAsync<PostgresException>(() => restart.Database.ExecuteSqlInterpolatedAsync(
            $"""UPDATE artimation_run_admissions SET "ConnectionVersionId" = {f.LegacyVersionId} WHERE "Id" = {original.Id}""", ct));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, version.SqlState);
        var schema = await Assert.ThrowsAsync<PostgresException>(() => restart.Database.ExecuteSqlInterpolatedAsync(
            $"""UPDATE artimation_run_admissions SET "RequestSchemaVersion" = 2 WHERE "Id" = {original.Id}""", ct));
        Assert.Equal(PostgresErrorCodes.CheckViolation, schema.SqlState);
        var operation = await Assert.ThrowsAsync<PostgresException>(() => restart.Database.ExecuteSqlInterpolatedAsync(
            $"""UPDATE artimation_run_admissions SET "OperationKind" = 'Rerun', "ParentJobId" = "JobId" WHERE "Id" = {original.Id}""", ct));
        Assert.Equal(PostgresErrorCodes.CheckViolation, operation.SqlState);
        var deleteJob = await Assert.ThrowsAsync<PostgresException>(() => restart.Database.ExecuteSqlInterpolatedAsync(
            $"""DELETE FROM artimation_jobs WHERE "Id" = {original.JobId}""", ct));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, deleteJob.SqlState);
        var retained = await restart.ArtimationRunAdmissions.AsNoTracking().SingleAsync(ct);
        Assert.Equal(JsonSerializer.Serialize(original), JsonSerializer.Serialize(retained));
        await AssertAtomicCountsAsync(restart, 1, ct);
    });

    [Fact]
    public Task PostgreSql_manual_admission_migration_down_up_preserves_job_binding_recipe_connection_and_audit_history() => RunAsync(async (f, ct) =>
    {
        var service = f.Service();
        var command = f.Command("manual-migration-history");
        await using var db = f.OpenTenant();
        var result = await service.AdmitManualAsync(db, f.Target, command, f.Current, ct);
        db.ChangeTracker.Clear();
        var originalJob = await db.ArtimationJobs.AsNoTracking().SingleAsync(ct);
        var originalBinding = await db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(ct);
        var originalRecipe = await db.ArtimationVersions.AsNoTracking().SingleAsync(ct);
        var originalConnection = await db.ArtimationConnectionVersions.AsNoTracking().SingleAsync(value => value.Id == f.RuntimeVersionId, ct);
        var audit = await db.ArtimationAuditEvents.AsNoTracking().OrderBy(value => value.Id)
            .Select(value => new { value.Id, value.EventType, value.MetadataJson }).ToArrayAsync(ct);
        var assembly = db.GetService<IMigrationsAssembly>();
        var migrations = db.Database.GetMigrations().ToArray();
        var admissionMigration = Assert.Single(assembly.Migrations, value => assembly.CreateMigration(value.Value,
            db.Database.ProviderName!).UpOperations.OfType<CreateTableOperation>().Any(table => table.Name == "artimation_run_admissions"));
        var index = Array.IndexOf(migrations, admissionMigration.Key);
        Assert.True(index > 0);
        await db.GetService<IMigrator>().MigrateAsync(migrations[index - 1], ct);
        db.ChangeTracker.Clear();
        Assert.Equal(originalJob.Id, (await db.ArtimationJobs.AsNoTracking().SingleAsync(ct)).Id);
        Assert.Equal(originalBinding.Id, (await db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(ct)).Id);
        Assert.Equal(originalBinding.BindingFingerprint, (await db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(ct)).BindingFingerprint);
        Assert.Equal(originalJob.ExecutablePlanJson, (await db.ArtimationJobs.AsNoTracking().SingleAsync(ct)).ExecutablePlanJson);
        Assert.Equal(originalRecipe.RecipeJson, (await db.ArtimationVersions.AsNoTracking().SingleAsync(ct)).RecipeJson);
        Assert.Equal(originalConnection.Fingerprint, (await db.ArtimationConnectionVersions.AsNoTracking()
            .SingleAsync(value => value.Id == f.RuntimeVersionId, ct)).Fingerprint);
        Assert.Equal(audit, await db.ArtimationAuditEvents.AsNoTracking().OrderBy(value => value.Id)
            .Select(value => new { value.Id, value.EventType, value.MetadataJson }).ToArrayAsync(ct));
        await db.GetService<IMigrator>().MigrateAsync(migrations[^1], ct);
        db.ChangeTracker.Clear();
        Assert.Empty(await db.ArtimationRunAdmissions.AsNoTracking().ToArrayAsync(ct));
        Assert.Equal(originalJob.Id, (await db.ArtimationJobs.AsNoTracking().SingleAsync(ct)).Id);
        Assert.Equal(originalBinding.BindingFingerprint, (await db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(ct)).BindingFingerprint);
        Assert.Equal(audit, await db.ArtimationAuditEvents.AsNoTracking().OrderBy(value => value.Id)
            .Select(value => new { value.Id, value.EventType, value.MetadataJson }).ToArrayAsync(ct));
        Assert.False(db.Database.HasPendingModelChanges());
        // Down removes only the new receipt table. Old queued jobs remain authoritative
        // history; reapplying the migration cannot manufacture a second execution.
        var collision = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => service.AdmitManualAsync(db,
            f.Target, command, f.Current, ct));
        Assert.Equal(409, collision.StatusCode);
        Assert.Equal("artimation.run.idempotency_conflict", collision.Code);
        Assert.Equal(result.Job.Id, (await db.ArtimationJobs.AsNoTracking().SingleAsync(ct)).Id);
        Assert.Single(await db.ArtimationExecutionBindings.AsNoTracking().ToArrayAsync(ct));
        Assert.Empty(await db.ArtimationRunAdmissions.AsNoTracking().ToArrayAsync(ct));
    });

    private static async Task AssertAtomicCountsAsync(TenantDbContext db, int expected, CancellationToken ct, int additionalTransitions = 0)
    {
        Assert.Equal(expected, await db.ArtimationRunAdmissions.CountAsync(ct));
        Assert.Equal(expected, await db.ArtimationExecutionBindings.CountAsync(ct));
        Assert.Equal(expected, await db.ArtimationJobs.CountAsync(ct));
        Assert.Equal(expected + additionalTransitions, await db.ArtimationJobTransitions.CountAsync(ct));
        Assert.Equal(expected, await db.ArtimationJobNodeStates.CountAsync(ct));
        Assert.Equal(expected, await db.ArtimationAuditEvents.CountAsync(value => value.EventType == "artimation.run.admitted", ct));
        Assert.Equal(expected, await db.ArtimationAuditEvents.CountAsync(value => value.EventType == "artimation.execution.authorized", ct));
        Assert.Empty(await db.ArtimationJobAttempts.ToArrayAsync(ct));
    }

    private sealed class FirstReceiptReadBarrier : DbCommandInterceptor
    {
        private readonly TaskCompletionSource<bool> _bothRead = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _readCount;
        public int InitialReadCount => Math.Min(Volatile.Read(ref _readCount), 2);
        public override async ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command,
            CommandExecutedEventData eventData, DbDataReader result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("artimation_run_admissions", StringComparison.Ordinal) &&
                command.CommandText.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase))
            {
                var count = Interlocked.Increment(ref _readCount);
                if (count <= 2)
                {
                    if (count == 2) _bothRead.TrySetResult(true);
                    await _bothRead.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
                }
            }
            return result;
        }
    }

    private sealed class CommitGate : DbTransactionInterceptor
    {
        private readonly TaskCompletionSource<bool> _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task Entered => _entered.Task;
        public void Release() => _release.TrySetResult(true);
        public override async ValueTask<InterceptionResult> TransactionCommittingAsync(DbTransaction transaction,
            TransactionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
        {
            _entered.TrySetResult(true);
            await _release.Task.WaitAsync(cancellationToken);
            return result;
        }
    }

    private sealed class FailingCommit : DbTransactionInterceptor
    {
        public bool Armed { get; set; }
        public override ValueTask<InterceptionResult> TransactionCommittingAsync(DbTransaction transaction,
            TransactionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
        {
            if (Armed) throw new InvalidOperationException("Synthetic manual admission commit failure.");
            return new(result);
        }
    }
}