using System.Data.Common;
using Arty.Api.Data;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    private sealed class RunnerClaimHarness : IAsyncDisposable
    {
        private readonly Fixture _fixture;
        private readonly ArtimationConnectionControlPlaneScope _central;
        internal ArtimationRunnerWorkloadPrincipal Principal { get; private set; } = null!;
        internal HttpContext Request { get; } = new DefaultHttpContext();
        internal ArtimationRunnerClaimRequestEnvelope Envelope { get; private set; } = null!;
        internal ArtimationRunnerClaimOperationService Service { get; }
        internal ArtimationRunnerLeaseOperationAuthority OperationAuthority { get; }
        internal ArtimationDispatcherTenantService Dispatcher { get; }
        internal RunnerClaimTenants Tenants { get; }
        internal Guid JobId { get; private set; }
        internal Guid BindingId { get; private set; }
        internal string IdentityFingerprint { get; private set; } = string.Empty;
        private RunnerClaimHarness(Fixture f, ArtimationConnectionControlPlaneScope central, IInterceptor? tenantInterceptor,
            IArtimationConnectionControlPlaneScopeFactory? operationControls)
        {
            _fixture = f; _central = central;
            var registry = new ArtimationRunnerRegistryService(central.Db);
            var identity = new ArtimationRunnerWorkloadIdentityResolver(central.Db, registry);
            Dispatcher = new(registry, new(central.Db), f.Authority);
            Tenants = new(f, tenantInterceptor);
            OperationAuthority = new(identity, operationControls ?? f.ControlPlanes, Tenants);
            Service = new(identity, f.ControlPlanes, Tenants, OperationAuthority, Dispatcher, f.Authority);
        }
        internal static async Task<RunnerClaimHarness> CreateAsync(Fixture f, bool legacy, IInterceptor? tenantInterceptor,
            CancellationToken ct, IArtimationConnectionControlPlaneScopeFactory? operationControls = null)
        {
            var central = await f.ControlPlanes.OpenAsync(ct);
            var run = new RunnerClaimHarness(f, central, tenantInterceptor, operationControls);
            try
            {
                var enrolled = await SeedWorkloadConsumptionAsync(f, central.Db, ct);
                await SeedRunnerOperationActorAsync(f, central.Db, ct);
                run.Principal = enrolled.Principal; run.BindingId = enrolled.Binding.Id;
                ArtimationRunnerPrincipalValidator.BindRequest(run.Request, run.Principal);
                run.Envelope = new(Guid.NewGuid(), enrolled.Registration.ProtocolVersion,
                    enrolled.Registration.ApplicationVersion, enrolled.Registration.BuildSha256);
                await using var db = f.OpenTenant();
                run.JobId = (await f.Service().AdmitManualAsync(db, f.Target, f.Command("runner-request-pg", legacy), f.Current, ct)).Job.Id;
                run.IdentityFingerprint = (await run.ProofAsync(ct)).Workload.IdentityFingerprint;
                return run;
            }
            catch { await run.DisposeAsync(); throw; }
        }
        internal async Task<ArtimationRunnerWorkloadClaimRequestPin> ProofAsync(CancellationToken ct)
        {
            var workload = await ArtimationRunnerWorkloadClaimPin.CreateAsync(Request,
                new(_central.Db, new(_central.Db)), _fixture.ControlPlanes, ct);
            return ArtimationRunnerWorkloadClaimRequestPin.Create(workload, _fixture.Target, Envelope);
        }
        internal Task RequireAdmissionAsync(ArtimationRunnerWorkloadClaimRequestPin proof, ArtimationJob job,
            ArtimationJobAttempt attempt, ArtimationRunnerDescriptor eligible, bool capacity, CancellationToken ct) =>
            OperationAuthority.RequireClaimAdmissionAsync(proof.Workload, Principal, job, attempt, eligible, Envelope, capacity, ct);
        internal async Task<Guid> QueueAdditionalAsync(bool legacy, CancellationToken ct)
        {
            await using var db = _fixture.OpenTenant();
            return (await _fixture.Service().AdmitManualAsync(db, _fixture.Target,
                _fixture.Command("runner-request-pg-additional", legacy), _fixture.Current, ct)).Job.Id;
        }
        public ValueTask DisposeAsync() => _central.DisposeAsync();
    }
    private sealed class RunnerClaimTenants(Fixture f, IInterceptor? interceptor) : IArtimationConnectionRuntimeTenantScopeFactory
    {
        internal List<TenantDbContext> Created { get; } = [];
        internal bool HasFinalDeliveryFence => Created.Count >= 2 && IsHeld(Created[^1]);
        private static bool IsHeld(TenantDbContext db)
        {
            try { return db.Database.CurrentTransaction is not null; }
            catch (ObjectDisposedException) { return false; }
        }
        public Task<ArtimationConnectionRuntimeTenantScope> OpenAsync(Guid targetOrganizationId, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            if (targetOrganizationId != f.Target) throw new InvalidOperationException("Synthetic canonical Target mismatch.");
            var db = f.OpenTenant(interceptor); Created.Add(db);
            return Task.FromResult(new ArtimationConnectionRuntimeTenantScope(db, db));
        }
    }
    private sealed class RunnerClaimTwoSaveBarrier(Guid requestId) : SaveChangesInterceptor
    {
        internal TaskCompletionSource<bool> FirstEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private TaskCompletionSource<bool> BothEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _arrivals;
        internal int Arrivals => Volatile.Read(ref _arrivals);
        internal void Release() => BothEntered.TrySetResult(true);
        internal List<Guid> SelectedJobs { get; } = [];
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken ct = default)
        {
            var attempts = eventData.Context!.ChangeTracker.Entries<ArtimationJobAttempt>()
                .Where(value => value.State == EntityState.Added && value.Entity.WorkloadClaimRequestId == requestId).ToArray();
            if (attempts.Length != 0)
            {
                var attempt = Assert.Single(attempts).Entity;
                lock (SelectedJobs) { SelectedJobs.Add(attempt.JobId); }
                var arrival = Interlocked.Increment(ref _arrivals);
                if (arrival == 1) FirstEntered.TrySetResult(true);
                if (arrival == 2) BothEntered.TrySetResult(true);
                Assert.True(arrival <= 2);
                await BothEntered.Task.WaitAsync(TimeSpan.FromSeconds(15), ct);
            }
            return result;
        }
    }
    private sealed class RunnerClaimSavedGate : SaveChangesInterceptor
    {
        internal bool Armed { get; set; }
        internal TenantDbContext? Context { get; private set; }
        internal int Calls { get; private set; }
        private int _selected;
        internal TaskCompletionSource<bool> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource<bool> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken ct = default)
        {
            if (Armed && eventData.Context is TenantDbContext db && db.ChangeTracker.Entries<ArtimationJobAttempt>()
                .Any(value => value.State == EntityState.Added && value.Entity.WorkloadClaimRequestId != null) &&
                Interlocked.CompareExchange(ref _selected, 1, 0) == 0)
                Context = db;
            return ValueTask.FromResult(result);
        }
        public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken ct = default)
        {
            if (ReferenceEquals(Context, eventData.Context) && Interlocked.CompareExchange(ref _selected, 2, 1) == 1)
            {
                Calls++; Assert.True(result > 0); Assert.NotNull(Context!.Database.CurrentTransaction);
                Entered.TrySetResult(true); await Release.Task.WaitAsync(TimeSpan.FromSeconds(15), ct);
            }
            return result;
        }
    }
    private sealed class RunnerClaimCommitFault(bool afterCommit) : DbTransactionInterceptor
    {
        internal bool Armed { get; set; }
        internal int Calls { get; private set; }
        private int _selected;
        private bool ShouldThrow(DbContext? context)
        {
            if (!Armed || context is not TenantDbContext db || !db.ChangeTracker.Entries<ArtimationJobAttempt>()
                .Any(value => value.Entity.WorkloadClaimRequestId != null)) return false;
            if (Interlocked.CompareExchange(ref _selected, 1, 0) != 0) return false;
            Calls++; return true;
        }
        public override ValueTask<InterceptionResult> TransactionCommittingAsync(DbTransaction transaction, TransactionEventData eventData,
            InterceptionResult result, CancellationToken ct = default)
        {
            if (!afterCommit && ShouldThrow(eventData.Context)) throw new InvalidOperationException("Synthetic request commit initiation failure.");
            return ValueTask.FromResult(result);
        }
        public override Task TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData eventData, CancellationToken ct = default)
        {
            if (afterCommit && ShouldThrow(eventData.Context)) throw new InvalidOperationException("Synthetic request durable commit callback failure.");
            return Task.CompletedTask;
        }
    }
    private static async Task AwaitRunnerClaimGateAsync(Task entered, Task pending, CancellationToken ct)
    {
        await Task.WhenAny(entered, pending).WaitAsync(TimeSpan.FromSeconds(15), ct);
        if (!entered.IsCompleted) { await pending; Assert.Fail("The request operation ended before reaching its deterministic gate."); }
        await entered;
    }
    private static async Task<string> RunnerClaimHistoryAsync(Fixture f, CancellationToken ct)
    {
        await using var db = f.OpenTenant();
        return ArtimationFingerprint.ComputeObject(new
        {
            Receipts = await db.ArtimationRunAdmissions.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Bindings = await db.ArtimationExecutionBindings.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Jobs = await db.ArtimationJobs.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Attempts = await db.ArtimationJobAttempts.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Nodes = await db.ArtimationJobNodeStates.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Transitions = await db.ArtimationJobTransitions.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Invocations = await db.ArtimationActionInvocations.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Events = await db.ArtimationInvocationEvents.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Audits = await db.ArtimationAuditEvents.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct)
        });
    }
}