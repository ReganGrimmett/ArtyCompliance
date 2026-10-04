using System.Data;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationDispatcherTenantService
{
    /// <summary>Transport completion has no caller success, retry, failure, plan or evidence assertion.</summary>
    internal async Task<ArtimationJobState> CompleteWorkflowAsync(TenantDbContext db,
        ArtimationInvocationLease lease, ArtimationWorkflowExecutionTenantService workflow,
        Func<CancellationToken, Task> requireWorkload, CancellationToken cancellationToken = default,
        Func<CancellationToken, Task>? requireTerminalFailureWorkload = null)
    {
        if (db.ChangeTracker.HasChanges() || db.Database.CurrentTransaction is not null ||
            System.Transactions.Transaction.Current is not null)
            throw new ArtimationDispatchException("artimation.dispatch.unit_of_work.invalid", "A clean owned completion scope is required.");
        var context = await LoadLeaseAsync(db, lease.JobId, lease.AttemptId, lease.RunnerInstanceId,
            lease.LeaseToken, cancellationToken);
        var job = context.Job; var attempt = context.Attempt;
        EnsureLeaseAlive(attempt, DateTime.UtcNow);
        if (attempt.AttemptNumber != job.AttemptCount || attempt.WorkloadBindingId is null ||
            attempt.WorkloadIdentityFingerprint is null)
            throw new ArtimationDispatchException("artimation.dispatch.workload.required", "Original workload lease authority is required.");

        if (job.CancellationRequestedAtUtc.HasValue && !ArtimationAttemptStates.Terminal.Contains(attempt.State))
        {
            await requireWorkload(cancellationToken);
            try { return await CompleteCoreAsync(db, job.Id, attempt.Id, lease.RunnerInstanceId, lease.LeaseToken,
                new ArtimationAttemptCompletion(false, false, null, null), requireWorkload, cancellationToken); }
            catch { db.ChangeTracker.Clear(); throw; }
        }
        var failed = await TryCompleteFailedPlanAsync(db, lease, job, attempt, workflow, requireWorkload, requireTerminalFailureWorkload, cancellationToken);
        if (failed is not null) return failed;
        await using var connectionAuthority = await AcquireJobConnectionAsync(db, job, cancellationToken);
        IDbContextTransaction? legacyTransaction = null;
        var committed = false;
        try
        {
            // Legacy Connection versions still require a write fence across server planning and the tenant commit.
            if (!connectionAuthority.OwnsTenantTransaction && db.Database.IsRelational())
            {
                if (db.Database.CurrentTransaction is not null)
                    throw new ArtimationDispatchException("artimation.dispatch.transaction_conflict", "An owned completion transaction is required.");
                legacyTransaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
                var bindingId = job.ExecutionBindingId;
                var binding = await db.ArtimationExecutionBindings.AsNoTracking()
                    .SingleAsync(value => value.Id == bindingId, cancellationToken);
                _ = await db.ArtimationConnections.FromSqlInterpolated(
                    $"SELECT * FROM artimation_connections WHERE \"Id\" = {binding.ConnectionId} FOR UPDATE")
                    .AsNoTracking().SingleAsync(cancellationToken);
                await _connectionAuthority.RequireAsync(db, job.TargetOrganizationId, binding.ConnectionId,
                    binding.ConnectionVersionId, binding.ConnectionFingerprint, cancellationToken);
            }

            if (job.State == ArtimationJobStates.Succeeded && attempt.State == ArtimationAttemptStates.Succeeded)
            {
                // Only this server-derived completion path emits this immutable transition. Legacy dispatcher success is not proof.
                if (!await db.ArtimationJobTransitions.AsNoTracking().AnyAsync(value => value.JobId == job.Id &&
                    value.AttemptId == attempt.Id && value.RunnerInstanceId == lease.RunnerInstanceId &&
                    value.ToState == ArtimationJobStates.Succeeded && value.ReasonCode == "dispatch.workflow_succeeded", cancellationToken))
                    throw new ArtimationDispatchException("artimation.dispatch.workflow.proof_required", "Server workflow completion proof is required.");
                await requireWorkload(cancellationToken);
                return ArtimationJobTenantService.State(job);
            }
            if (job.State != ArtimationJobStates.Running || attempt.State != ArtimationAttemptStates.Running)
                throw new ArtimationDispatchException("artimation.dispatch.state.invalid", "A current Running workflow lease is required.");

            if (job.CancellationRequestedAtUtc.HasValue)
            {
                // Cancellation is cleanup, independent of successful completion or live source authority.
                throw new ArtimationDispatchException("artimation.dispatch.cancelled", "The workflow has a cancellation request.");
            }
            var decision = await workflow.PlanAsync(db, job.TargetOrganizationId, lease, cancellationToken);
            if (decision.State != ArtimationScheduleStates.Succeeded || decision.ActiveInvocationCount != 0 ||
                decision.Actions.Count != 0 || decision.Reviews.Count != 0 ||
                decision.ExecutionContractFingerprint != job.ExecutionContractFingerprint ||
                await ArtimationInvocationRecovery.HasUnsettledAsync(db, job.Id, cancellationToken))
                throw new ArtimationDispatchException("artimation.dispatch.workflow.incomplete", "The durable workflow has not succeeded.");

            // This reload occurs after source/Target/history reads and immediately before accepting success.
            await requireWorkload(cancellationToken);
            EnsureLeaseAlive(attempt, DateTime.UtcNow);
            var result = await CompleteOutcomeAsync(db, job, attempt, lease.RunnerInstanceId,
                new ArtimationAttemptCompletion(true, false, null, null), new DateTime(DateTime.UtcNow.Ticks / 10 * 10, DateTimeKind.Utc),
                async token =>
                {
                    await requireWorkload(token);
                    EnsureLeaseAlive(attempt, DateTime.UtcNow);
                    if (legacyTransaction is not null) await legacyTransaction.CommitAsync(token);
                    await connectionAuthority.CommitAsync(token);
                    committed = true;
                }, cancellationToken, "dispatch.workflow_succeeded", async token =>
                {
                    await requireWorkload(token);
                    EnsureLeaseAlive(attempt, DateTime.UtcNow);
                });
            return result;
        }
        finally
        {
            if (legacyTransaction is not null)
            {
                if (!committed) db.ChangeTracker.Clear();
                await legacyTransaction.DisposeAsync();
            }
        }
    }
}