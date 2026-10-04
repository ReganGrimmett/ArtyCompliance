using System.Data.Common;
using Arty.Api.Data;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    private static async Task<ArtimationAdmittedAction> ObserveRunnerFailedPlanAsync(Fixture f,
        ArtimationRunnerLeaseOperationService service, HttpContext request, ArtimationInvocationLease lease,
        ArtimationRunnerLeaseRequest envelope, CancellationToken ct)
    {
        await service.StartAsync(request, f.Target, lease.JobId, lease.AttemptId, envelope, ct);
        var action = Assert.Single((await service.AdmitNextAsync(request, f.Target, lease.JobId, lease.AttemptId, envelope, ct)).Actions);
        var outcome = await service.CompleteInvocationAsync(request, f.Target, lease.JobId, lease.AttemptId, envelope,
            new(action.Request.InvocationId, action.Request.InvocationConcurrencyToken, false, "{}", "collection.failed", "Synthetic observed failure."), ct);
        Assert.Equal(ArtimationScheduleStates.Failed, outcome.Decision.State);
        Assert.Empty(outcome.Decision.Actions); Assert.Empty(outcome.Decision.Reviews); Assert.Equal(0, outcome.Decision.ActiveInvocationCount);
        await using var outside = f.OpenTenant();
        Assert.Equal(ArtimationJobStates.Running, (await outside.ArtimationJobs.AsNoTracking().SingleAsync(v => v.Id == lease.JobId, ct)).State);
        var observed = await outside.ArtimationActionInvocations.AsNoTracking().SingleAsync(v => v.Id == action.Request.InvocationId, ct);
        Assert.Equal(ArtimationInvocationStates.Failed, observed.State);
        Assert.Equal(ArtimationInvocationRules.OutcomeFingerprint(false, "{}", observed.FailureCode, observed.FailureMessage), observed.OutcomeFingerprint);
        return action;
    }
    private static async Task RetireRunnerFailedPlanAuthorityAsync(Fixture f, bool legacy, CancellationToken ct)
    {
        await using (var central = await f.ControlPlanes.OpenAsync(ct))
        {
            (await central.Db.ApplicationUserSyncSources.SingleAsync(v => v.Id == f.SourceId, ct)).ConcurrencyToken = Guid.NewGuid();
            await central.Db.SaveChangesAsync(ct);
        }
        await using var target = f.OpenTenant();
        var connection = await target.ArtimationConnections.SingleAsync(v => v.Id == (legacy ? f.LegacyId : f.RuntimeId), ct);
        connection.Status = ArtimationConnectionStatuses.Disabled; connection.ConcurrencyToken = Guid.NewGuid();
        await target.SaveChangesAsync(ct);
    }
    private static async Task<ArtimationRunnerWorkloadPrincipal> SeededRunnerPrincipalAsync(ArtyDbContext db, CancellationToken ct)
    {
        var binding = await db.ArtimationRunnerWorkloadBindings.AsNoTracking().SingleAsync(ct);
        return new(binding.AuthorityProfileKey, binding.Issuer, binding.TenantId, binding.ServicePrincipalObjectId, binding.ApplicationId);
    }
    private static async Task GrantRunnerFailedPlanContinuationPermissionsAsync(Fixture f, CancellationToken ct)
    {
        await using var central = await f.ControlPlanes.OpenAsync(ct);
        var role = (await central.Db.ThirdPartyAccessGrants.AsNoTracking().SingleAsync(v => v.Id == f.AccessGrantId, ct)).RoleId;
        foreach (var name in ContinuationCurrent(f).Permissions.Except(f.Current.Permissions, StringComparer.Ordinal))
        {
            var permission = new Permission { Name = name, Module = "Artimation", Description = "Synthetic exact continuation authority." };
            central.Db.AddRange(permission, new RolePermission { RoleId = role, PermissionId = permission.Id });
        }
        await central.Db.SaveChangesAsync(ct);
    }

    private static ArtimationRunnerLeaseOperationService RunnerFailedPlanRequestService(Fixture f, ArtyDbContext central,
        IArtimationConnectionRuntimeTenantScopeFactory tenants)
    {
        var registry = new ArtimationRunnerRegistryService(central);
        var capacity = new ArtimationRunnerCapacityLeaseService(central);
        var dispatcher = new ArtimationDispatcherTenantService(registry, capacity, f.Authority);
        var journal = new ArtimationInvocationJournalTenantService(f.Authority);
        var review = new ArtimationHumanReviewRuntimeTenantService(new RunnerPostSaveNoHumanContext(),
            new ArtimationReviewCapacityLeaseReleaser(capacity), TimeProvider.System);
        var workflow = new ArtimationWorkflowExecutionTenantService(journal, TimeProvider.System, review, null, f.Authority);
        var authority = new ArtimationRunnerLeaseOperationAuthority(new(central, registry), f.ControlPlanes, tenants);
        return new(authority, dispatcher, workflow, f.Authority);
    }

    private sealed class RunnerFailedPlanSavedGate : SaveChangesInterceptor
    {
        internal bool Armed { get; set; }
        internal int Calls { get; private set; }
        internal bool HadOwnedTransaction { get; private set; }
        internal int SavedCount { get; private set; }
        private TenantDbContext? _selected;
        private int _claimed;
        internal TaskCompletionSource<bool> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource<bool> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken ct = default)
        {
            if (Armed && eventData.Context is TenantDbContext db &&
                db.ChangeTracker.Entries<ArtimationJobTransition>().Any(v => v.State == EntityState.Added && v.Entity.ReasonCode == "dispatch.workflow_failed") &&
                Interlocked.CompareExchange(ref _claimed, 1, 0) == 0)
            { _selected = db; HadOwnedTransaction = db.Database.CurrentTransaction is not null; }
            return ValueTask.FromResult(result);
        }
        public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken ct = default)
        {
            if (ReferenceEquals(_selected, eventData.Context) && Interlocked.CompareExchange(ref _claimed, 2, 1) == 1)
            {
                Calls++; SavedCount = result; Entered.TrySetResult(true);
                await Release.Task.WaitAsync(TimeSpan.FromSeconds(15), ct);
            }
            return result;
        }
    }
    private static async Task AwaitRunnerFailedPlanSavedAsync(RunnerFailedPlanSavedGate gate, Task pending, CancellationToken ct)
    {
        await Task.WhenAny(gate.Entered.Task, pending).WaitAsync(TimeSpan.FromSeconds(15), ct);
        if (!gate.Entered.Task.IsCompleted)
        {
            await pending;
            Assert.Fail("The genuine failed settlement completed before its SavedChanges gate.");
        }
        await gate.Entered.Task;
    }
    private sealed class RunnerFailedPlanCommitFault(bool afterCommit) : DbTransactionInterceptor
    {
        internal bool Armed { get; set; }
        internal int Calls { get; private set; }
        private bool Select(DbContext? context)
        {
            if (!Armed || Calls != 0 || context is not TenantDbContext db ||
                !db.ChangeTracker.Entries<ArtimationJobTransition>().Any(v => v.Entity.ReasonCode == "dispatch.workflow_failed")) return false;
            Calls++; return true;
        }
        public override ValueTask<InterceptionResult> TransactionCommittingAsync(DbTransaction transaction,
            TransactionEventData data, InterceptionResult result, CancellationToken ct = default)
        {
            if (!afterCommit && Select(data.Context)) throw new InvalidOperationException("Synthetic failed settlement commit initiation failure.");
            return ValueTask.FromResult(result);
        }
        public override Task TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData data, CancellationToken ct = default)
        {
            if (afterCommit && Select(data.Context)) throw new InvalidOperationException("Synthetic failed settlement durable commit callback failure.");
            return Task.CompletedTask;
        }
    }
}