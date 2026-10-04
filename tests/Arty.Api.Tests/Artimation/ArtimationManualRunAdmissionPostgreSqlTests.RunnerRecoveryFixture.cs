using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    private sealed class RunnerRecoveryHarness : IAsyncDisposable
    {
        private readonly Fixture _fixture;
        private readonly ArtimationConnectionControlPlaneScope _central;
        internal RunnerPostSaveHarness Original { get; }
        internal ArtimationRunnerRecoveryService Service { get; }
        internal RunnerOperationTenants Tenants { get; }
        internal ArtimationRunnerRecoveryRequest Envelope => new(Original.Envelope.ProtocolVersion,
            Original.Envelope.ApplicationVersion, Original.Envelope.BuildSha256);
        private RunnerRecoveryHarness(Fixture f, RunnerPostSaveHarness original,
            ArtimationConnectionControlPlaneScope central, IInterceptor? gate)
        {
            _fixture = f; Original = original; _central = central; Tenants = new(f, gate);
            var identity = new ArtimationRunnerWorkloadIdentityResolver(central.Db, new(central.Db));
            Service = new(identity, f.ControlPlanes, Tenants, new(identity, f.ControlPlanes, Tenants), original.Dispatcher);
        }
        internal static async Task<RunnerRecoveryHarness> CreateAsync(Fixture f, bool legacy,
            IInterceptor? gate, CancellationToken ct)
        {
            var original = await RunnerPostSaveHarness.CreateAsync(f, legacy, false, null, ct);
            try { return new(f, original, await f.ControlPlanes.OpenAsync(ct), gate); }
            catch { await original.DisposeAsync(); throw; }
        }
        internal Task<ArtimationRunnerRecoveryControl> RecoverAsync(CancellationToken ct) =>
            Service.RecoverAsync(Original.Request, _fixture.Target, Envelope, ct);
        internal Task<ArtimationRunnerWorkloadClaimPin> PinAsync(CancellationToken ct) =>
            ArtimationRunnerWorkloadClaimPin.CreateAsync(Original.Request, new(_central.Db, new(_central.Db)), _fixture.ControlPlanes, ct);
        internal async Task ExpireAsync(CancellationToken ct)
        {
            await using (var db = _fixture.OpenTenant())
            {
                var attempt = await db.ArtimationJobAttempts.SingleAsync(v => v.Id == Original.Lease.AttemptId, ct);
                attempt.LeaseExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1); attempt.ConcurrencyToken = Guid.NewGuid();
                await db.SaveChangesAsync(ct);
            }
            await using var writer = await _fixture.ControlPlanes.OpenAsync(ct);
            var capacity = await writer.Db.ArtimationRunnerCapacityLeases.SingleAsync(v => v.AttemptId == Original.Lease.AttemptId, ct);
            capacity.ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1); await writer.Db.SaveChangesAsync(ct);
        }
        public async ValueTask DisposeAsync() { await _central.DisposeAsync(); await Original.DisposeAsync(); }
    }

    private sealed class RunnerRecoverySavedGate : SaveChangesInterceptor
    {
        internal bool Armed { get; set; }
        internal int Calls { get; private set; }
        internal TenantDbContext? Context { get; private set; }
        internal TaskCompletionSource<bool> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource<bool> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData data, int result, CancellationToken ct = default)
        {
            if (Armed && data.Context is TenantDbContext db && db.ChangeTracker.Entries<ArtimationJobTransition>()
                .Any(v => v.Entity.ReasonCode.StartsWith("recovery.", StringComparison.Ordinal)) && Calls++ == 0)
            {
                Context = db; Assert.NotNull(db.Database.CurrentTransaction); Entered.TrySetResult(true);
                await Release.Task.WaitAsync(TimeSpan.FromSeconds(15), ct);
            }
            return result;
        }
    }
    private static async Task AwaitRunnerRecoverySavedGateAsync(RunnerRecoverySavedGate gate, Task pending, CancellationToken ct)
    {
        await Task.WhenAny(gate.Entered.Task, pending).WaitAsync(TimeSpan.FromSeconds(15), ct);
        if (!gate.Entered.Task.IsCompleted) { await pending; Assert.Fail("Recovery completed without its real SavedChanges gate."); }
        await gate.Entered.Task;
    }
    private sealed class RunnerRecoverySqlBoundObserver : DbCommandInterceptor
    {
        internal bool SawSqlTwentyBound { get; private set; }
        public override ValueTask<InterceptionResult<System.Data.Common.DbDataReader>> ReaderExecutingAsync(
            System.Data.Common.DbCommand command, CommandEventData data,
            InterceptionResult<System.Data.Common.DbDataReader> result, CancellationToken ct = default)
        {
            if (command.CommandText.Contains("artimation_job_attempts", StringComparison.Ordinal) &&
                command.CommandText.Contains("LIMIT", StringComparison.Ordinal))
                SawSqlTwentyBound |= command.Parameters.Cast<System.Data.Common.DbParameter>().Any(v => v.Value is int bound && bound == 20);
            return ValueTask.FromResult(result);
        }
    }
    private sealed class RunnerRecoveryCommitFault(bool afterCommit) : DbTransactionInterceptor
    {
        internal bool Armed { get; set; }
        internal int Calls { get; private set; }
        private bool Select(DbContext? context)
        {
            if (!Armed || Calls != 0 || context is not TenantDbContext db ||
                !db.ChangeTracker.Entries<ArtimationJobTransition>().Any(v => v.Entity.ReasonCode.StartsWith("recovery.", StringComparison.Ordinal))) return false;
            Calls++; return true;
        }
        public override ValueTask<InterceptionResult> TransactionCommittingAsync(System.Data.Common.DbTransaction transaction,
            TransactionEventData data, InterceptionResult result, CancellationToken ct = default)
        {
            if (!afterCommit && Select(data.Context)) throw new InvalidOperationException("Synthetic recovery commit initiation failure.");
            return ValueTask.FromResult(result);
        }
        public override Task TransactionCommittedAsync(System.Data.Common.DbTransaction transaction,
            TransactionEndEventData data, CancellationToken ct = default)
        {
            if (afterCommit && Select(data.Context)) throw new InvalidOperationException("Synthetic recovery durable commit callback failure.");
            return Task.CompletedTask;
        }
    }
}
