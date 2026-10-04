using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_supported_cancellation_waits_for_nonempty_native_delivery_tenant_fence(bool legacy) =>
        RunAsync(async (f, ct) =>
        {
            var gate = new RunnerFinalAuthorityResultGate();
            await using var run = await RunnerOperationHarness.CreateAsync(f, legacy, false, null, ct,
                new RunnerGuardControlPlanes(f, gate));
            await run.Service.StartAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
            gate.Ready = () => run.RuntimeScopes.HasSavedInvocationFence;
            gate.ReadyAsync = async token =>
            {
                await using var visible = f.OpenTenant();
                return await visible.ArtimationActionInvocations.AsNoTracking().AnyAsync(value =>
                    value.JobId == run.Lease.JobId && value.AttemptId == run.Lease.AttemptId &&
                    value.State == ArtimationInvocationStates.Running, token);
            };
            gate.Armed = true;
            var delivery = run.Service.AdmitNextAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
            await using var cancelDb = f.OpenTenant();
            Task<ArtimationJobState>? cancel = null;
            try
            {
                await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(15), ct);
                // Actual supported human cancellation has no Connection/source fence dependency.
                var job = await cancelDb.ArtimationJobs.AsNoTracking().SingleAsync(value => value.Id == run.Lease.JobId, ct);
                await cancelDb.Database.OpenConnectionAsync(ct);
                var writerPid = ((NpgsqlConnection)cancelDb.Database.GetDbConnection()).ProcessID;
                var actor = ArtimationRunAdmissionAuthority.Require(f.Current, f.Target, job.AssessmentId);
                cancel = new ArtimationJobTenantService(f.Authority).CancelAsync(cancelDb, f.Target,
                    new(run.Lease.JobId, job.ConcurrencyToken, actor), ct);
                using (var blockingWait = CancellationTokenSource.CreateLinkedTokenSource(ct))
                {
                    var blocked = f.WaitForBlockingAsync(writerPid, blockingWait.Token);
                    try
                    {
                        var observed = await Task.WhenAny(cancel, blocked).WaitAsync(TimeSpan.FromSeconds(10), ct);
                        if (observed == cancel)
                        {
                            var prematurelyCommitted = await cancel;
                            Assert.False(prematurelyCommitted.CancellationRequested,
                                "Supported cancellation committed while nonempty native delivery was still at its final authority handoff.");
                        }
                        await blocked;
                        Assert.False(cancel.IsCompleted);
                    }
                    finally
                    {
                        await blockingWait.CancelAsync();
                        try { await blocked; }
                        catch (OperationCanceledException) when (blockingWait.IsCancellationRequested) { }
                    }
                }
                gate.Release.TrySetResult(true);
                var valid = await delivery.WaitAsync(TimeSpan.FromSeconds(20), ct);
                Assert.Single(valid.Actions);
                var cancelled = await cancel.WaitAsync(TimeSpan.FromSeconds(15), ct);
                Assert.True(cancelled.CancellationRequested); Assert.Equal(ArtimationJobStates.Running, cancelled.State);
            }
            finally
            {
                gate.Release.TrySetResult(true);
                if (!delivery.IsCompleted) await delivery;
                if (cancel is not null && !cancel.IsCompleted) await cancel.WaitAsync(TimeSpan.FromSeconds(15), ct);
            }
            Assert.Equal(1, gate.Calls);
            var before = await RunnerOperationHistoryAsync(f, ct);
            var denial = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => run.Service.AdmitNextAsync(run.Request,
                f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct));
            Assert.Equal(403, denial.StatusCode); Assert.Equal("artimation.runner.operation.denied", denial.Code);
            Assert.Equal(before, await RunnerOperationHistoryAsync(f, ct));
            await using var restart = f.OpenTenant();
            Assert.Single(await restart.ArtimationActionInvocations.AsNoTracking().ToArrayAsync(ct));
            Assert.Single(await restart.ArtimationJobTransitions.AsNoTracking()
                .Where(value => value.ReasonCode == "job.cancellation.requested").ToArrayAsync(ct));
        });
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_delivery_reloads_cancellation_committed_while_its_exact_Job_lock_waits(bool legacy) =>
        RunAsync(async (f, ct) =>
        {
            var gate = new RunnerDeliveryJobLockGate();
            await using var run = await RunnerOperationHarness.CreateAsync(f, legacy, false, gate, ct);
            await run.Service.StartAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
            gate.Armed = true;
            var delivery = run.Service.AdmitNextAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
            try
            {
                await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(15), ct);
                // Journal Execute is already durable. Caller transaction owns a genuine supported cancellation,
                // not fabricated lease history; its UPDATE holds the Job while delivery attempts SHARE.
                await using var writer = f.OpenTenant();
                await using var owner = await writer.Database.BeginTransactionAsync(ct);
                var current = await writer.ArtimationJobs.AsNoTracking().SingleAsync(value => value.Id == run.Lease.JobId, ct);
                var actor = ArtimationRunAdmissionAuthority.Require(f.Current, f.Target, current.AssessmentId);
                var cancellation = await new ArtimationJobTenantService(f.Authority).CancelAsync(writer, f.Target,
                    new(run.Lease.JobId, current.ConcurrencyToken, actor), ct);
                Assert.True(cancellation.CancellationRequested);
                gate.Release.TrySetResult(true);
                await f.WaitForBlockingAsync(gate.ReaderPid, ct); Assert.False(delivery.IsCompleted);
                await owner.CommitAsync(ct);
                var denied = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => delivery);
                Assert.Equal(403, denied.StatusCode); Assert.Equal("artimation.runner.operation.denied", denied.Code);
            }
            finally { gate.Release.TrySetResult(true); if (!delivery.IsCompleted) await delivery; }
            Assert.Equal(1, gate.Calls);
            await using var restart = f.OpenTenant();
            var job = await restart.ArtimationJobs.AsNoTracking().SingleAsync(ct);
            Assert.NotNull(job.CancellationRequestedAtUtc); Assert.Equal(ArtimationJobStates.Running, job.State);
            Assert.Single(await restart.ArtimationActionInvocations.AsNoTracking().ToArrayAsync(ct));
            Assert.Single(await restart.ArtimationInvocationEvents.AsNoTracking().ToArrayAsync(ct));
            Assert.Single(await restart.ArtimationJobTransitions.AsNoTracking()
                .Where(value => value.ReasonCode == "job.cancellation.requested").ToArrayAsync(ct));
            var before = await RunnerOperationHistoryAsync(f, ct);
            await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => run.Service.AdmitNextAsync(run.Request,
                f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct));
            Assert.Equal(before, await RunnerOperationHistoryAsync(f, ct));
            await using var central = await f.ControlPlanes.OpenAsync(ct);
            Assert.Null((await central.Db.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync(ct)).ReleasedAtUtc);
        });

    private sealed class RunnerDeliveryJobLockGate : Microsoft.EntityFrameworkCore.Diagnostics.DbCommandInterceptor
    {
        internal bool Armed;
        internal int Calls, ReaderPid;
        internal TaskCompletionSource<bool> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource<bool> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<System.Data.Common.DbDataReader>> ReaderExecutingAsync(
            System.Data.Common.DbCommand command, Microsoft.EntityFrameworkCore.Diagnostics.CommandEventData eventData,
            Microsoft.EntityFrameworkCore.Diagnostics.InterceptionResult<System.Data.Common.DbDataReader> result, CancellationToken ct = default)
        {
            if (Armed && command.CommandText.Contains("FROM artimation_jobs", StringComparison.Ordinal) &&
                command.CommandText.Contains("FOR SHARE", StringComparison.Ordinal) && Interlocked.Increment(ref _selected) == 1)
            {
                Calls++; ReaderPid = ((NpgsqlConnection)command.Connection!).ProcessID;
                Entered.TrySetResult(true); await Release.Task.WaitAsync(TimeSpan.FromSeconds(15), ct);
            }
            return result;
        }
        private int _selected;
    }
}