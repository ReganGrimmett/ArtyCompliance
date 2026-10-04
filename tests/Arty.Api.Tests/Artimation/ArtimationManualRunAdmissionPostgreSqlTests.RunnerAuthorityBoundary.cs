using System.Data.Common;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Theory]
    [InlineData("grant")]
    [InlineData("capacity")]
    [InlineData("heartbeat")]
    public Task PostgreSql_authority_valid_at_final_statement_but_expired_before_return_denies_without_tenant_mutation(string expiring) =>
        RunAsync(async (f, ct) =>
        {
            var gate = new RunnerFinalAuthorityResultGate();
            await using var run = await RunnerOperationHarness.CreateAsync(f, false, false, null, ct,
                new RunnerGuardControlPlanes(f, gate));
            var before = await RunnerOperationHistoryAsync(f, ct);
            var expires = DateTime.UtcNow.AddSeconds(5);
            await using (var central = await f.ControlPlanes.OpenAsync(ct))
            {
                if (expiring == "grant") (await central.Db.ThirdPartyAccessGrants.SingleAsync(ct)).ExpiresAtUtc = expires;
                else if (expiring == "capacity") (await central.Db.ArtimationRunnerCapacityLeases.SingleAsync(ct)).ExpiresAtUtc = expires;
                else (await central.Db.ArtimationRunnerRegistrations.SingleAsync(ct)).LastHeartbeatAtUtc = expires.AddMinutes(-2);
                await central.Db.SaveChangesAsync(ct);
            }
            gate.Armed = true;
            var start = run.Service.StartAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
            try
            {
                await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(15), ct);
                // The real PostgreSQL result already contains a live grant/capacity/heartbeat deadline.
                // Delay consumption past that exact deadline without changing any persisted authority row.
                var remaining = expires - DateTime.UtcNow + TimeSpan.FromMilliseconds(50);
                if (remaining > TimeSpan.Zero) await Task.Delay(remaining, ct);
                gate.Release.TrySetResult(true);
                var denied = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => start);
                Assert.Equal(403, denied.StatusCode); Assert.Equal("artimation.runner.operation.denied", denied.Code);
            }
            finally { gate.Release.TrySetResult(true); if (!start.IsCompleted) await start; }
            Assert.Equal(1, gate.Calls); Assert.Equal(before, await RunnerOperationHistoryAsync(f, ct));
            Assert.Contains("MIN(", gate.Sql!, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("artimation_runner_capacity_leases", gate.Sql!, StringComparison.Ordinal);
            Assert.Contains("artimation_runner_workload_bindings", gate.Sql!, StringComparison.Ordinal);
            await using var restart = f.OpenTenant();
            Assert.Equal(ArtimationAttemptStates.Dispatching, (await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct)).State);
            Assert.Empty(await restart.ArtimationActionInvocations.AsNoTracking().ToArrayAsync(ct));
        });

    [Fact]
    public Task PostgreSql_original_grant_revoked_during_next_invocation_count_await_creates_no_running_invocation_or_events() =>
        RunAsync(async (f, ct) =>
        {
            var gate = new RunnerInvocationCountGate();
            await using var run = await RunnerOperationHarness.CreateAsync(f, false, false, gate, ct);
            await run.Service.StartAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
            var before = await RunnerOperationHistoryAsync(f, ct); gate.Armed = true;
            var next = run.Service.AdmitNextAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
            try
            {
                await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(15), ct);
                await using var writer = await f.ControlPlanes.OpenAsync(ct);
                var grant = await writer.Db.ThirdPartyAccessGrants.SingleAsync(value => value.Id == f.AccessGrantId, ct);
                grant.IsActive = false; grant.RevokedAtUtc = DateTime.UtcNow; await writer.Db.SaveChangesAsync(ct);
                gate.Release.TrySetResult(true);
                var denied = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => next);
                Assert.Equal(403, denied.StatusCode);
            }
            finally { gate.Release.TrySetResult(true); if (!next.IsCompleted) await next; }
            Assert.Equal(1, gate.Calls); Assert.Equal(before, await RunnerOperationHistoryAsync(f, ct));
            await using var restart = f.OpenTenant();
            Assert.Empty(await restart.ArtimationActionInvocations.AsNoTracking().ToArrayAsync(ct));
            Assert.Empty(await restart.ArtimationInvocationEvents.AsNoTracking().ToArrayAsync(ct));
            await using var central = await f.ControlPlanes.OpenAsync(ct);
            Assert.Null((await central.Db.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync(ct)).ReleasedAtUtc);
        });

    private sealed partial class Fixture
    {
        internal ArtyDbContext OpenRunnerGuardControl(IInterceptor interceptor) => new(new DbContextOptionsBuilder<ArtyDbContext>()
            .UseNpgsql(_central.ConnectionString).AddInterceptors(interceptor).Options);
    }
    private sealed class RunnerGuardControlPlanes(Fixture fixture, IInterceptor interceptor) : IArtimationConnectionControlPlaneScopeFactory
    {
        public Task<ArtimationConnectionControlPlaneScope> OpenAsync(CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested(); var db = fixture.OpenRunnerGuardControl(interceptor);
            return Task.FromResult(new ArtimationConnectionControlPlaneScope(db, db));
        }
    }
    private sealed class RunnerFinalAuthorityResultGate : DbCommandInterceptor
    {
        internal bool Armed { get; set; }
        internal Func<bool>? Ready { get; set; }
        internal Func<CancellationToken, Task<bool>>? ReadyAsync { get; set; }
        internal int Calls { get; private set; }
        internal string? Sql { get; private set; }
        internal TaskCompletionSource<bool> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource<bool> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command, CommandExecutedEventData eventData,
            DbDataReader result, CancellationToken ct = default)
        {
            if (Armed && (Ready?.Invoke() ?? true) && command.CommandText.Contains("MIN(", StringComparison.OrdinalIgnoreCase) &&
                command.CommandText.Contains("artimation_runner_workload_bindings", StringComparison.Ordinal) &&
                (ReadyAsync is null || await ReadyAsync(ct)) && Interlocked.Increment(ref _selected) == 1)
            {
                Calls++; Sql = command.CommandText; Entered.TrySetResult(true);
                await Release.Task.WaitAsync(TimeSpan.FromSeconds(15), ct);
            }
            return result;
        }
        private int _selected;
    }
    private sealed class RunnerInvocationCountGate : DbCommandInterceptor
    {
        internal bool Armed { get; set; }
        internal Func<bool>? Ready { get; set; }
        internal int Calls { get; private set; }
        private int _selected;
        internal TaskCompletionSource<bool> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource<bool> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken ct = default)
        {
            if (Armed && command.CommandText.Contains("count(", StringComparison.OrdinalIgnoreCase) &&
                command.CommandText.Contains("artimation_action_invocations", StringComparison.Ordinal) && Interlocked.Increment(ref _selected) == 1)
            { Calls++; Entered.TrySetResult(true); await Release.Task.WaitAsync(TimeSpan.FromSeconds(15), ct); }
            return result;
        }
    }
}