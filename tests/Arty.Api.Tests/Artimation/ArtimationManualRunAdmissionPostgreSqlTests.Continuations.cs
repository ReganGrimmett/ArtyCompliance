using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_continuation_atomic_lineage_preserves_parent_history_and_replays_chain_after_restart(bool legacy) => RunAsync(async (f, ct) =>
    {
        var current = ContinuationCurrent(f);
        var changedActor = current with { UserId = Guid.NewGuid(), AccessGrantId = Guid.NewGuid() };
        var cancelled = await CreateContinuationParentAsync(f, "continuation-atomic-cancelled", legacy, false, ct);
        var cancelledHistory = await ReadContinuationHistoryAsync(f, cancelled.Id, ct);
        var failed = await CreateContinuationParentAsync(f, "continuation-atomic-failed", legacy, true, ct);
        var failedHistory = await ReadContinuationHistoryAsync(f, failed.Id, ct);
        Assert.Contains("synthetic-terminal-history", failedHistory.Nodes, StringComparison.Ordinal);
        Assert.Contains("acceptance.synthetic.failure", failedHistory.Invocations, StringComparison.Ordinal);
        ArtimationRunAdmissionResult rerun;
        ArtimationRunAdmissionResult retry;
        await using (var db = f.OpenTenant())
            rerun = await f.Service().AdmitRerunAsync(db, f.Target,
                new(cancelled.Id, cancelled.ConcurrencyToken, "continuation-atomic-rerun"), changedActor, ct);
        await using (var db = f.OpenTenant())
            retry = await f.Service().AdmitRetryAsync(db, f.Target,
                new(failed.Id, failed.ConcurrencyToken, "continuation-atomic-retry"), current, ct);
        Assert.False(rerun.WasReplay);
        Assert.False(retry.WasReplay);
        await AssertContinuationChildAsync(f, cancelled, rerun, changedActor, "Rerun", ct);
        await AssertContinuationChildAsync(f, failed, retry, current, "Retry", ct);
        Assert.Equal(cancelledHistory, await ReadContinuationHistoryAsync(f, cancelled.Id, ct));
        Assert.Equal(failedHistory, await ReadContinuationHistoryAsync(f, failed.Id, ct));
        await using (var restart = f.OpenTenant())
        {
            var replay = await f.Service().AdmitRetryAsync(restart, f.Target,
                new(failed.Id, failed.ConcurrencyToken, "continuation-atomic-retry"), current, ct);
            Assert.True(replay.WasReplay);
            Assert.Equal(retry.AdmissionId, replay.AdmissionId);
            Assert.Equal(retry.Job.Id, replay.Job.Id);
            await AssertContinuationDurableRowsAsync(restart, 4, ct);
        }
        ArtimationJobState terminalChild;
        await using (var db = f.OpenTenant())
            terminalChild = await new ArtimationJobTenantService(f.Authority).CancelAsync(db, f.Target,
                new(rerun.Job.Id, rerun.Job.ConcurrencyToken, ArtimationRequestActorResolver.Require(changedActor, f.Target)), ct);
        var childHistory = await ReadContinuationHistoryAsync(f, terminalChild.Id, ct);
        ArtimationRunAdmissionResult grandchild;
        await using (var db = f.OpenTenant())
            grandchild = await f.Service().AdmitRerunAsync(db, f.Target,
                new(terminalChild.Id, terminalChild.ConcurrencyToken, "continuation-atomic-grandchild"), current, ct);
        await AssertContinuationChildAsync(f, terminalChild, grandchild, current, "Rerun", ct);
        Assert.Equal(childHistory, await ReadContinuationHistoryAsync(f, terminalChild.Id, ct));
        Assert.Equal(cancelledHistory, await ReadContinuationHistoryAsync(f, cancelled.Id, ct));
        Assert.Equal(failedHistory, await ReadContinuationHistoryAsync(f, failed.Id, ct));
        await using var final = f.OpenTenant();
        var chainReplay = await f.Service().AdmitRerunAsync(final, f.Target,
            new(terminalChild.Id, terminalChild.ConcurrencyToken, "continuation-atomic-grandchild"), current, ct);
        Assert.True(chainReplay.WasReplay);
        Assert.Equal(grandchild.AdmissionId, chainReplay.AdmissionId);
        await AssertContinuationDurableRowsAsync(final, 5, ct);
        Assert.Single(await final.ArtimationJobAttempts.AsNoTracking().ToArrayAsync(ct));
        Assert.Single(await final.ArtimationActionInvocations.AsNoTracking().ToArrayAsync(ct));
        Assert.Equal(2, await final.ArtimationInvocationEvents.CountAsync(ct));
        Assert.DoesNotContain("secretref:", JsonSerializer.Serialize(chainReplay), StringComparison.OrdinalIgnoreCase);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_continuation_same_target_key_race_has_one_child_and_bounded_replay_without_parent_changes(bool legacy) => RunAsync(async (f, ct) =>
    {
        var parent = await CreateContinuationParentAsync(f, "continuation-race-parent", legacy, true, ct);
        var history = await ReadContinuationHistoryAsync(f, parent.Id, ct);
        var current = ContinuationCurrent(f);
        var command = new RetryArtimationRunCommand(parent.Id, parent.ConcurrencyToken, "continuation-concurrent-key");
        var barrier = legacy ? new ContinuationReceiptReadBarrier(command.IdempotencyKey) : null;
        var gate = legacy ? null : new CommitGate();
        await using var firstDb = f.OpenTenant((IInterceptor?)barrier ?? gate);
        await using var secondDb = f.OpenTenant(barrier);
        var first = f.Service().AdmitRetryAsync(firstDb, f.Target, command, current, ct);
        Task<ArtimationRunAdmissionResult>? second = null;
        ArtimationRunAdmissionResult[] results;
        try
        {
            if (gate is not null)
            {
                await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct);
                await secondDb.Database.OpenConnectionAsync(ct);
                var pid = ((NpgsqlConnection)secondDb.Database.GetDbConnection()).ProcessID;
                second = f.Service().AdmitRetryAsync(secondDb, f.Target, command, current, ct);
                await f.WaitForBlockingAsync(pid, ct);
                Assert.False(second.IsCompleted);
                await using (var outside = f.OpenTenant()) await AssertContinuationDurableRowsAsync(outside, 1, ct);
                gate.Release();
            }
            else second = f.Service().AdmitRetryAsync(secondDb, f.Target, command, current, ct);
            results = await Task.WhenAll(first, second!).WaitAsync(TimeSpan.FromSeconds(30), ct);
            if (barrier is not null)
            {
                Assert.Equal(2, barrier.InitialReadCount);
                Assert.True(barrier.TotalReadCount >= 3, "The actual unique-key loser must issue a fresh bounded receipt replay read.");
            }
        }
        finally
        {
            gate?.Release();
            try { await first; }
            finally { if (second is not null) await second; }
        }
        Assert.Single(results, value => !value.WasReplay);
        Assert.Single(results, value => value.WasReplay);
        Assert.Equal(results[0].AdmissionId, results[1].AdmissionId);
        Assert.Equal(results[0].Job.Id, results[1].Job.Id);
        Assert.Null(firstDb.Database.CurrentTransaction);
        Assert.Null(secondDb.Database.CurrentTransaction);
        Assert.Equal(history, await ReadContinuationHistoryAsync(f, parent.Id, ct));
        await AssertContinuationChildAsync(f, parent, results[0], current, "Retry", ct);
        await using var restart = f.OpenTenant();
        await AssertContinuationDurableRowsAsync(restart, 2, ct);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_continuation_commit_failure_rolls_back_child_and_same_context_retry_preserves_parent(bool legacy) => RunAsync(async (f, ct) =>
    {
        var parent = await CreateContinuationParentAsync(f, "continuation-rollback-parent", legacy, false, ct);
        var history = await ReadContinuationHistoryAsync(f, parent.Id, ct);
        var current = ContinuationCurrent(f);
        var command = new RerunArtimationRunCommand(parent.Id, parent.ConcurrencyToken, "continuation-commit-retry");
        var failure = new FailingCommit { Armed = true };
        await using var db = f.OpenTenant(failure);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => f.Service().AdmitRerunAsync(db, f.Target, command, current, ct));
        Assert.Equal("Synthetic manual admission commit failure.", error.Message);
        Assert.Null(db.Database.CurrentTransaction);
        Assert.Empty(db.ChangeTracker.Entries());
        Assert.Equal(history, await ReadContinuationHistoryAsync(f, parent.Id, ct));
        await using (var restart = f.OpenTenant()) await AssertContinuationDurableRowsAsync(restart, 1, ct);
        failure.Armed = false;
        var retry = await f.Service().AdmitRerunAsync(db, f.Target, command, current, ct);
        Assert.False(retry.WasReplay);
        await AssertContinuationChildAsync(f, parent, retry, current, "Rerun", ct);
        Assert.Equal(history, await ReadContinuationHistoryAsync(f, parent.Id, ct));
        await using var verify = f.OpenTenant();
        await AssertContinuationDurableRowsAsync(verify, 2, ct);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_continuation_source_or_legacy_revocation_waits_for_commit_then_denies_fresh_replay(bool legacy) => RunAsync(async (f, ct) =>
    {
        var parent = await CreateContinuationParentAsync(f, "continuation-revocation-parent", legacy, false, ct);
        var history = await ReadContinuationHistoryAsync(f, parent.Id, ct);
        var current = ContinuationCurrent(f);
        var command = new RerunArtimationRunCommand(parent.Id, parent.ConcurrencyToken, "continuation-revocation-child");
        var gate = new CommitGate();
        await using var db = f.OpenTenant(gate);
        var admission = f.Service().AdmitRerunAsync(db, f.Target, command, current, ct);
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
            await using (var outside = f.OpenTenant()) await AssertContinuationDurableRowsAsync(outside, 1, ct);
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
        Assert.Equal(history, await ReadContinuationHistoryAsync(f, parent.Id, ct));
        await using var restart = f.OpenTenant();
        var denial = await Assert.ThrowsAsync<ArtimationPolicyException>(() => f.Service().AdmitRerunAsync(restart, f.Target, command, current, ct));
        Assert.Equal(legacy ? "artimation.connection.execution.invalid" : "artimation.connection.source.not_current", denial.Code);
        await AssertContinuationDurableRowsAsync(restart, 2, ct);
        Assert.Equal(committed!.AdmissionId, (await restart.ArtimationRunAdmissions.AsNoTracking().SingleAsync(value => value.JobId == committed.Job.Id, ct)).Id);
        Assert.Equal(history, await ReadContinuationHistoryAsync(f, parent.Id, ct));
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_continuation_rereads_parent_after_preflight_and_holds_share_fence_through_commit(bool legacy) => RunAsync(async (f, ct) =>
    {
        var parent = await CreateContinuationParentAsync(f, "continuation-parent-token", legacy, false, ct);
        var initial = await ReadContinuationHistoryAsync(f, parent.Id, ct);
        var current = ContinuationCurrent(f);
        var preflight = new ContinuationParentReadGate(parent.Id);
        await using var staleDb = f.OpenTenant(preflight);
        var stale = f.Service().AdmitRerunAsync(staleDb, f.Target,
            new(parent.Id, parent.ConcurrencyToken, "continuation-stale-after-preflight"), current, ct);
        var firstToken = Guid.NewGuid();
        try
        {
            await preflight.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct);
            await using var writer = f.OpenTenant();
            // Explicit test-owned persisted token change after the advisory SELECT snapshot,
            // before the production parent SHARE lock. This is not a supported terminal rewrite.
            Assert.Equal(1, await writer.Database.ExecuteSqlInterpolatedAsync(
                $"""UPDATE artimation_jobs SET "ConcurrencyToken" = {firstToken} WHERE "Id" = {parent.Id}""", ct));
            preflight.Release();
            var denial = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => stale);
            Assert.Equal("artimation.run.parent.concurrency_conflict", denial.Code);
        }
        finally { preflight.Release(); }
        Assert.Null(staleDb.Database.CurrentTransaction);
        Assert.Empty(staleDb.ChangeTracker.Entries());
        await using (var outside = f.OpenTenant()) await AssertContinuationDurableRowsAsync(outside, 1, ct);
        var gate = new CommitGate();
        await using var db = f.OpenTenant(gate);
        var command = new RerunArtimationRunCommand(parent.Id, firstToken, "continuation-parent-share-child");
        var admission = f.Service().AdmitRerunAsync(db, f.Target, command, current, ct);
        await using var updater = await f.OpenConnectionAsync(true, ct);
        await using var update = updater.CreateCommand();
        update.CommandTimeout = 30;
        update.CommandText = """UPDATE artimation_jobs SET "ConcurrencyToken" = @token WHERE "Id" = @id""";
        var secondToken = Guid.NewGuid();
        update.Parameters.AddWithValue("token", secondToken);
        update.Parameters.AddWithValue("id", parent.Id);
        Task<int>? mutation = null;
        ArtimationRunAdmissionResult? committed = null;
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct);
            mutation = update.ExecuteNonQueryAsync(ct);
            await f.WaitForBlockingAsync(updater.ProcessID, ct);
            Assert.False(mutation.IsCompleted);
            await using (var outside = f.OpenTenant()) await AssertContinuationDurableRowsAsync(outside, 1, ct);
            gate.Release();
            committed = await admission.WaitAsync(TimeSpan.FromSeconds(20), ct);
            Assert.Equal(1, await mutation.WaitAsync(TimeSpan.FromSeconds(15), ct));
        }
        finally
        {
            gate.Release();
            try { await admission; }
            finally { if (mutation is not null) await mutation; }
        }
        Assert.False(Assert.IsType<ArtimationRunAdmissionResult>(committed).WasReplay);
        await using var restart = f.OpenTenant();
        var retained = await restart.ArtimationJobs.AsNoTracking().SingleAsync(value => value.Id == parent.Id, ct);
        Assert.Equal(secondToken, retained.ConcurrencyToken);
        retained.ConcurrencyToken = parent.ConcurrencyToken;
        Assert.Equal(initial.Job, JsonSerializer.Serialize(retained));
        var finalHistory = await ReadContinuationHistoryAsync(f, parent.Id, ct);
        Assert.Equal(initial with { Job = finalHistory.Job }, finalHistory);
        var conflict = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => f.Service().AdmitRerunAsync(restart, f.Target, command, current, ct));
        Assert.Equal("artimation.run.parent.concurrency_conflict", conflict.Code);
        await AssertContinuationDurableRowsAsync(restart, 2, ct);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_continuation_scoped_parent_fk_immutable_receipt_and_operation_keys_reject_rebinding(bool legacy) => RunAsync(async (f, ct) =>
    {
        var parent = await CreateContinuationParentAsync(f, "continuation-lineage-parent", legacy, true, ct);
        var history = await ReadContinuationHistoryAsync(f, parent.Id, ct);
        var current = ContinuationCurrent(f);
        const string key = "continuation-lineage-key";
        ArtimationRunAdmissionResult child;
        await using (var db = f.OpenTenant())
            child = await f.Service().AdmitRetryAsync(db, f.Target, new(parent.Id, parent.ConcurrencyToken, key), current, ct);
        var another = await CreateContinuationParentAsync(f, "continuation-lineage-other", legacy, false, ct);
        await using var restart = f.OpenTenant();
        var operation = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => f.Service().AdmitRerunAsync(restart, f.Target,
            new(parent.Id, parent.ConcurrencyToken, key), current, ct));
        Assert.Equal("artimation.run.idempotency_conflict", operation.Code);
        var differentParent = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => f.Service().AdmitRerunAsync(restart, f.Target,
            new(another.Id, another.ConcurrencyToken, key), current, ct));
        Assert.Equal("artimation.run.idempotency_conflict", differentParent.Code);
        var changedActor = current with { UserId = Guid.NewGuid(), AccessGrantId = Guid.NewGuid() };
        var actor = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => f.Service().AdmitRetryAsync(restart, f.Target,
            new(parent.Id, parent.ConcurrencyToken, key), changedActor, ct));
        Assert.Equal("artimation.run.idempotency_conflict", actor.Code);
        await AssertContinuationDurableRowsAsync(restart, 3, ct);
        var receipt = await restart.ArtimationRunAdmissions.SingleAsync(value => value.Id == child.AdmissionId, ct);
        receipt.ParentJobId = another.Id;
        var immutable = await Assert.ThrowsAsync<InvalidOperationException>(() => restart.SaveChangesAsync(ct));
        Assert.Equal("Artimation run admission receipts are immutable.", immutable.Message);
        restart.ChangeTracker.Clear();
        var foreign = await CreateForeignContinuationFkFixtureAsync(f, parent.Id, ct);
        var foreignDenial = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => f.Service().AdmitRerunAsync(restart, f.Target,
            new(foreign.Id, foreign.ConcurrencyToken, "continuation-foreign-parent"), current, ct));
        Assert.Equal(404, foreignDenial.StatusCode);
        Assert.Equal("artimation.run.parent.not_found", foreignDenial.Code);
        var scoped = await Assert.ThrowsAsync<PostgresException>(() => restart.Database.ExecuteSqlInterpolatedAsync(
            $"""UPDATE artimation_run_admissions SET "ParentJobId" = {foreign.Id} WHERE "Id" = {child.AdmissionId}""", ct));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, scoped.SqlState);
        var self = await Assert.ThrowsAsync<PostgresException>(() => restart.Database.ExecuteSqlInterpolatedAsync(
            $"""UPDATE artimation_run_admissions SET "ParentJobId" = "JobId" WHERE "Id" = {child.AdmissionId}""", ct));
        Assert.Equal(PostgresErrorCodes.CheckViolation, self.SqlState);
        var retained = await restart.ArtimationRunAdmissions.AsNoTracking().SingleAsync(value => value.Id == child.AdmissionId, ct);
        Assert.Equal("Retry", retained.OperationKind);
        Assert.Equal(parent.Id, retained.ParentJobId);
        Assert.Equal(child.Job.Id, retained.JobId);
        Assert.Equal(3, await restart.ArtimationRunAdmissions.CountAsync(ct));
        // One explicitly synthetic foreign legacy Job/Binding exists solely as the
        // principal-row fixture for the scoped-FK negative. It was never admitted.
        Assert.Equal(4, await restart.ArtimationJobs.CountAsync(ct));
        Assert.Equal(4, await restart.ArtimationExecutionBindings.CountAsync(ct));
        Assert.Equal(3, await restart.ArtimationAuditEvents.CountAsync(value => value.EventType == "artimation.run.admitted", ct));
        Assert.Equal(history, await ReadContinuationHistoryAsync(f, parent.Id, ct));
    });
}
