using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_runner_registration_disabled_after_heartbeat_Save_rolls_back_tenant_renewal_and_retains_claimed_capacity() =>
        RunAsync(async (f, ct) =>
        {
            var gate = new RunnerHeartbeatPostSaveRegistrationGate();
            await using var run = await RunnerOperationHarness.CreateAsync(f, false, false, gate, ct);
            await run.Service.StartAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
            var before = await RunnerOperationHistoryAsync(f, ct);
            gate.Armed = true;
            var heartbeat = run.Service.HeartbeatAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
            try
            {
                var reached = await Task.WhenAny(gate.Entered.Task, heartbeat).WaitAsync(TimeSpan.FromSeconds(15), ct);
                if (reached == heartbeat) await heartbeat; // Surface a genuine pre-gate failure, not an invented barrier timeout.
                await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(15), ct);
                Assert.True(gate.HadOwnedTenantTransaction);
                Assert.Equal(before, await RunnerOperationHistoryAsync(f, ct));
                await using var writer = await f.ControlPlanes.OpenAsync(ct);
                var registration = await writer.Db.ArtimationRunnerRegistrations.SingleAsync(ct);
                registration.IsEnabled = false;
                registration.ConcurrencyToken = Guid.NewGuid();
                await writer.Db.SaveChangesAsync(ct);
                gate.Release.TrySetResult(true);
                var denied = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => heartbeat);
                Assert.Equal(403, denied.StatusCode);
            }
            finally
            {
                gate.Release.TrySetResult(true);
                if (!heartbeat.IsCompleted) await heartbeat;
            }
            Assert.Equal(1, gate.Calls);
            Assert.Equal(before, await RunnerOperationHistoryAsync(f, ct));
            await using var restart = f.OpenTenant();
            Assert.Equal("Running", (await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct)).State);
            await using var central = await f.ControlPlanes.OpenAsync(ct);
            var capacity = await central.Db.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync(ct);
            Assert.Null(capacity.ReleasedAtUtc);
            Assert.Equal(run.Lease.LeaseToken, capacity.LeaseToken);
            Assert.Equal(run.Lease.AttemptId, capacity.AttemptId);
            Assert.Equal(run.Lease.JobId, capacity.JobId);
            Assert.Equal(f.Target, capacity.TargetOrganizationId);
            // The independent central renewal may persist; a denial must never release a claimed reservation.
        });

    private sealed class RunnerHeartbeatPostSaveRegistrationGate : SaveChangesInterceptor
    {
        internal bool Armed { get; set; }
        internal bool HadOwnedTenantTransaction { get; private set; }
        internal int Calls { get; private set; }
        internal TaskCompletionSource<bool> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource<bool> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private bool _selected;
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken ct = default)
        {
            _selected = Armed && Calls == 0 && eventData.Context!.ChangeTracker.Entries<ArtimationJobAttempt>()
                .Any(entry => entry.State == EntityState.Modified && entry.Entity.State == "Running");
            return ValueTask.FromResult(result);
        }
        public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData,
            int result, CancellationToken ct = default)
        {
            if (_selected)
            {
                _selected = false;
                Calls++;
                HadOwnedTenantTransaction = eventData.Context!.Database.CurrentTransaction is not null;
                Entered.TrySetResult(true);
                await Release.Task.WaitAsync(TimeSpan.FromSeconds(15), ct);
            }
            return result;
        }
    }
}