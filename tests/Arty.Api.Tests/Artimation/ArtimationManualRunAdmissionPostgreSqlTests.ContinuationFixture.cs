using System.Data.Common;
using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    private static ActiveSecurityContext ContinuationCurrent(Fixture f)
    {
        var current = f.Current;
        return current with
        {
            Permissions = new HashSet<string>(current.Permissions, StringComparer.Ordinal)
            {
                ArtyPermissions.Artimation.Runs.View,
                ArtyPermissions.Artimation.Runs.Retry,
                ArtyPermissions.Artimation.Runs.Rerun
            }
        };
    }

    private static async Task<ArtimationJobState> CreateContinuationParentAsync(Fixture f, string key,
        bool legacy, bool syntheticFailure, CancellationToken ct)
    {
        ArtimationRunAdmissionResult admitted;
        await using (var db = f.OpenTenant())
            admitted = await f.Service().AdmitManualAsync(db, f.Target, f.Command(key, legacy), f.Current, ct);
        if (!syntheticFailure)
        {
            await using var db = f.OpenTenant();
            return await new ArtimationJobTenantService(f.Authority).CancelAsync(db, f.Target,
                new(admitted.Job.Id, admitted.Job.ConcurrencyToken, ArtimationRequestActorResolver.Require(f.Current, f.Target)), ct);
        }
        // Test-owned synthetic terminal history for the admission boundary only.
        // This does NOT claim Dispatcher claim/start/completion, runner/capacity or external execution acceptance.
        // Seed ordinary start/outcome rows through the existing EF append-only invariants;
        // no existing terminal record, identity, version, receipt or seal is rewritten.
        await using var terminal = f.OpenTenant();
        var job = await terminal.ArtimationJobs.SingleAsync(value => value.Id == admitted.Job.Id, ct);
        var node = await terminal.ArtimationJobNodeStates.SingleAsync(value => value.JobId == job.Id, ct);
        var start = DateTime.UtcNow;
        var attempt = new ArtimationJobAttempt
        {
            JobId = job.Id, Job = job, AttemptNumber = 1, RunnerInstanceId = Guid.NewGuid(),
            RunnerApplicationVersion = "acceptance.synthetic", RunnerBuildSha256 = new string('c', 64),
            State = ArtimationAttemptStates.Running, LeaseToken = Guid.NewGuid(), LeaseAcquiredAtUtc = start,
            LeaseExpiresAtUtc = start.AddMinutes(1), StartedAtUtc = start, LastHeartbeatAtUtc = start
        };
        var invocation = new ArtimationActionInvocation
        {
            JobId = job.Id, Job = job, AttemptId = attempt.Id, Attempt = attempt,
            InvocationKey = ArtimationInvocationRules.InvocationKey(job.Id, job.ExecutablePlanFingerprint!, "root"),
            FramePath = "root", NodeId = node.NodeId, ActionType = "windows.system-info", ActionVersion = 1,
            PlanFingerprint = job.ExecutablePlanFingerprint!, InputsJson = "{}", InputFingerprint = ArtimationInvocationRules.Hash("{}"),
            State = ArtimationInvocationStates.Running, StartedAtUtc = start
        };
        job.State = ArtimationJobStates.Running;
        job.AttemptCount = 1;
        job.StartedAtUtc = start;
        job.ConcurrencyToken = Guid.NewGuid();
        node.State = ArtimationWorkflowNodeStates.Running;
        node.ExecutionCount = 1;
        node.LastAttemptId = attempt.Id;
        node.CheckpointJson = """{"fixture":"synthetic-terminal-history"}""";
        node.UpdatedAtUtc = start;
        node.ConcurrencyToken = Guid.NewGuid();
        terminal.ArtimationJobAttempts.Add(attempt);
        terminal.ArtimationActionInvocations.Add(invocation);
        terminal.ArtimationInvocationEvents.Add(new()
        {
            InvocationId = invocation.Id, Invocation = invocation, AttemptId = attempt.Id, Attempt = attempt,
            SequenceNumber = 1, State = ArtimationInvocationStates.Running, OccurredAtUtc = start
        });
        await ArtimationJobTenantService.AddTransitionAsync(terminal, job, attempt.Id, ArtimationJobStates.Queued,
            ArtimationJobStates.Running, "acceptance.synthetic.started", f.UserId, attempt.RunnerInstanceId, start, ct);
        await terminal.SaveChangesAsync(ct);
        var completed = start.AddMilliseconds(10);
        job.State = ArtimationJobStates.Failed;
        job.CompletedAtUtc = completed;
        job.NextAttemptAtUtc = null;
        job.ConcurrencyToken = Guid.NewGuid();
        attempt.State = ArtimationAttemptStates.Failed;
        attempt.CompletedAtUtc = completed;
        attempt.FailureCode = "acceptance.synthetic.failure";
        attempt.FailureMessage = "Synthetic terminal history for admission acceptance.";
        attempt.Retryable = false;
        attempt.ConcurrencyToken = Guid.NewGuid();
        invocation.State = ArtimationInvocationStates.Failed;
        invocation.CompletedAtUtc = completed;
        invocation.OutputsJson = "{}";
        invocation.FailureCode = attempt.FailureCode;
        invocation.FailureMessage = attempt.FailureMessage;
        invocation.OutcomeFingerprint = ArtimationInvocationRules.OutcomeFingerprint(false,
            invocation.OutputsJson, invocation.FailureCode, invocation.FailureMessage);
        invocation.ConcurrencyToken = Guid.NewGuid();
        node.State = ArtimationWorkflowNodeStates.Failed;
        node.FailureCode = attempt.FailureCode;
        node.FailureMessage = attempt.FailureMessage;
        node.UpdatedAtUtc = completed;
        node.ConcurrencyToken = Guid.NewGuid();
        terminal.ArtimationInvocationEvents.Add(new()
        {
            InvocationId = invocation.Id, Invocation = invocation, AttemptId = attempt.Id, Attempt = attempt,
            SequenceNumber = 2, State = ArtimationInvocationStates.Failed,
            OutcomeFingerprint = invocation.OutcomeFingerprint, OccurredAtUtc = completed
        });
        await ArtimationJobTenantService.AddTransitionAsync(terminal, job, attempt.Id, ArtimationJobStates.Running,
            ArtimationJobStates.Failed, "acceptance.synthetic.failure", f.UserId, attempt.RunnerInstanceId, completed, ct);
        await terminal.SaveChangesAsync(ct);
        return ArtimationJobTenantService.State(job);
    }

    private static async Task AssertContinuationChildAsync(Fixture f, ArtimationJobState parent,
        ArtimationRunAdmissionResult result, ActiveSecurityContext current, string operationKind, CancellationToken ct)
    {
        await using var db = f.OpenTenant();
        var child = await db.ArtimationJobs.AsNoTracking().SingleAsync(value => value.Id == result.Job.Id, ct);
        var parentJob = await db.ArtimationJobs.AsNoTracking().SingleAsync(value => value.Id == parent.Id, ct);
        var childBinding = await db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(value => value.Id == child.ExecutionBindingId, ct);
        var parentBinding = await db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(value => value.Id == parentJob.ExecutionBindingId, ct);
        var receipt = await db.ArtimationRunAdmissions.AsNoTracking().SingleAsync(value => value.Id == result.AdmissionId, ct);
        Assert.NotEqual(parent.Id, child.Id);
        Assert.NotEqual(parent.ExecutionBindingId, child.ExecutionBindingId);
        Assert.NotEqual(parent.ExecutionId, child.ExecutionId);
        Assert.NotEqual(parent.CorrelationId, child.CorrelationId);
        Assert.Equal(operationKind, receipt.OperationKind);
        Assert.Equal(parent.Id, receipt.ParentJobId);
        Assert.Equal(child.Id, receipt.JobId);
        Assert.Equal(child.ExecutionBindingId, receipt.ExecutionBindingId);
        Assert.Equal(f.Target, receipt.TargetOrganizationId);
        Assert.Equal(current.UserId, receipt.RequestedByUserId);
        Assert.Equal(current.ActorOrganizationId, receipt.ActorOrganizationId);
        Assert.NotEqual(receipt.ActorOrganizationId, receipt.TargetOrganizationId);
        Assert.Equal(current.AccessGrantId, receipt.AccessGrantId);
        Assert.Equal(receipt.RequestedByUserId, childBinding.RequestedByUserId);
        Assert.Equal(receipt.ActorOrganizationId, childBinding.ActorOrganizationId);
        Assert.Equal(receipt.AccessGrantId, childBinding.AccessGrantId);
        Assert.Equal(parentBinding.ArtifactDefinitionId, childBinding.ArtifactDefinitionId);
        Assert.Equal(parentBinding.ArtifactDefinitionVersionId, childBinding.ArtifactDefinitionVersionId);
        Assert.Equal(parentBinding.ArtifactDefinitionFingerprint, childBinding.ArtifactDefinitionFingerprint);
        Assert.Equal(parentBinding.ArtifactMappingFingerprint, childBinding.ArtifactMappingFingerprint);
        Assert.Equal(parentBinding.ArtimationDefinitionId, childBinding.ArtimationDefinitionId);
        Assert.Equal(parentBinding.ArtimationVersionId, childBinding.ArtimationVersionId);
        Assert.Equal(parentBinding.RecipeSourceType, childBinding.RecipeSourceType);
        Assert.Equal(parentBinding.RecipeOwnerOrganizationId, childBinding.RecipeOwnerOrganizationId);
        Assert.Equal(parentBinding.RecipeFingerprint, childBinding.RecipeFingerprint);
        Assert.Equal(parentBinding.ConnectionId, childBinding.ConnectionId);
        Assert.Equal(parentBinding.ConnectionVersionId, childBinding.ConnectionVersionId);
        Assert.Equal(parentBinding.ConnectionFingerprint, childBinding.ConnectionFingerprint);
        Assert.Equal(parentBinding.DestinationProfileFingerprint, childBinding.DestinationProfileFingerprint);
        Assert.Equal(parentJob.AssessmentId, child.AssessmentId);
        Assert.Equal(parentJob.MaxAttempts, child.MaxAttempts);
        Assert.Equal(parentJob.RetryBaseDelaySeconds, child.RetryBaseDelaySeconds);
        Assert.Equal(parentJob.TimeoutSeconds, child.TimeoutSeconds);
        Assert.Equal(parentJob.ExecutablePlanJson, child.ExecutablePlanJson);
        Assert.Equal(parentJob.ExecutablePlanFingerprint, child.ExecutablePlanFingerprint);
        Assert.Equal(parentJob.SchedulingContractVersion, child.SchedulingContractVersion);
        Assert.Equal(parentJob.SchedulingLimitsJson, child.SchedulingLimitsJson);
        Assert.Equal(parentJob.InitialVariablesJson, child.InitialVariablesJson);
        Assert.Equal(parentJob.ExecutionContractFingerprint, child.ExecutionContractFingerprint);
        Assert.Equal(parentJob.RuntimeContextFingerprint, child.RuntimeContextFingerprint);
        Assert.Equal(ArtimationExecutionBindingFingerprint.Compute(childBinding), childBinding.BindingFingerprint);
        Assert.Equal(childBinding.BindingFingerprint, child.BindingFingerprint);
        Assert.Equal(ArtimationJobStates.Queued, child.State);
        Assert.Equal(0, child.AttemptCount);
        Assert.Null(child.StartedAtUtc);
        Assert.Null(child.CompletedAtUtc);
        Assert.Null(child.CancellationRequestedAtUtc);
        Assert.Null(child.CancellationRequestedByUserId);
        Assert.Empty(await db.ArtimationJobAttempts.AsNoTracking().Where(value => value.JobId == child.Id).ToArrayAsync(ct));
        Assert.Empty(await db.ArtimationActionInvocations.AsNoTracking().Where(value => value.JobId == child.Id).ToArrayAsync(ct));
        Assert.Empty(await db.ArtimationEvidenceMaterializations.AsNoTracking().Where(value => value.JobId == child.Id).ToArrayAsync(ct));
        var transition = Assert.Single(await db.ArtimationJobTransitions.AsNoTracking().Where(value => value.JobId == child.Id).ToArrayAsync(ct));
        Assert.Equal(1, transition.SequenceNumber);
        Assert.Equal("job.queued", transition.ReasonCode);
        Assert.Equal(current.UserId, transition.UserId);
        var node = Assert.Single(await db.ArtimationJobNodeStates.AsNoTracking().Where(value => value.JobId == child.Id).ToArrayAsync(ct));
        Assert.Equal(ArtimationWorkflowNodeStates.Ready, node.State);
        Assert.Equal("{}", node.CheckpointJson);
        Assert.Null(node.LastAttemptId);
        Assert.Equal(0, node.ExecutionCount);
        Assert.Equal(0, node.RetryCount);
        Assert.Equal(0, node.IterationCount);
        var audit = await db.ArtimationAuditEvents.AsNoTracking().SingleAsync(value =>
            value.EventType == "artimation.run.admitted" && value.ExecutionBindingId == child.ExecutionBindingId, ct);
        using var metadata = JsonDocument.Parse(audit.MetadataJson);
        Assert.Equal(operationKind, metadata.RootElement.GetProperty("operationKind").GetString());
        Assert.Equal(parent.Id, metadata.RootElement.GetProperty("parentJobId").GetGuid());
        Assert.Equal(parent.ConcurrencyToken, metadata.RootElement.GetProperty("expectedParentConcurrencyToken").GetGuid());
        Assert.Equal(receipt.RequestFingerprint, metadata.RootElement.GetProperty("requestFingerprint").GetString());
    }

    private static async Task AssertContinuationDurableRowsAsync(TenantDbContext db, int expected, CancellationToken ct)
    {
        Assert.Equal(expected, await db.ArtimationRunAdmissions.CountAsync(ct));
        Assert.Equal(expected, await db.ArtimationExecutionBindings.CountAsync(ct));
        Assert.Equal(expected, await db.ArtimationJobs.CountAsync(ct));
        Assert.Equal(expected, await db.ArtimationJobNodeStates.CountAsync(ct));
        Assert.Equal(expected, await db.ArtimationAuditEvents.CountAsync(value => value.EventType == "artimation.run.admitted", ct));
        Assert.Equal(expected, await db.ArtimationAuditEvents.CountAsync(value => value.EventType == "artimation.execution.authorized", ct));
        Assert.Empty(await db.ArtimationEvidenceMaterializations.AsNoTracking().ToArrayAsync(ct));
        Assert.Empty(await db.ArtimationEvidenceOutputs.AsNoTracking().ToArrayAsync(ct));
    }

    private sealed record ContinuationHistory(string Job, string Binding, string Receipt, string Attempts,
        string Transitions, string Nodes, string Invocations, string InvocationEvents, string Reviews,
        string Decisions, string Materializations, string Outputs, string Mappings, string Audits);

    private static async Task<ContinuationHistory> ReadContinuationHistoryAsync(Fixture f, Guid jobId, CancellationToken ct)
    {
        await using var db = f.OpenTenant();
        var job = await db.ArtimationJobs.AsNoTracking().SingleAsync(value => value.Id == jobId, ct);
        var invocationIds = await db.ArtimationActionInvocations.AsNoTracking().Where(value => value.JobId == jobId).Select(value => value.Id).ToArrayAsync(ct);
        var materializationIds = await db.ArtimationEvidenceMaterializations.AsNoTracking().Where(value => value.JobId == jobId).Select(value => value.Id).ToArrayAsync(ct);
        return new(JsonSerializer.Serialize(job),
            JsonSerializer.Serialize(await db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(value => value.Id == job.ExecutionBindingId, ct)),
            JsonSerializer.Serialize(await db.ArtimationRunAdmissions.AsNoTracking().SingleOrDefaultAsync(value => value.JobId == jobId, ct)),
            JsonSerializer.Serialize(await db.ArtimationJobAttempts.AsNoTracking().Where(value => value.JobId == jobId).OrderBy(value => value.Id).ToArrayAsync(ct)),
            JsonSerializer.Serialize(await db.ArtimationJobTransitions.AsNoTracking().Where(value => value.JobId == jobId).OrderBy(value => value.Id).ToArrayAsync(ct)),
            JsonSerializer.Serialize(await db.ArtimationJobNodeStates.AsNoTracking().Where(value => value.JobId == jobId).OrderBy(value => value.Id).ToArrayAsync(ct)),
            JsonSerializer.Serialize(await db.ArtimationActionInvocations.AsNoTracking().Where(value => value.JobId == jobId).OrderBy(value => value.Id).ToArrayAsync(ct)),
            JsonSerializer.Serialize(await db.ArtimationInvocationEvents.AsNoTracking().Where(value => invocationIds.Contains(value.InvocationId)).OrderBy(value => value.Id).ToArrayAsync(ct)),
            JsonSerializer.Serialize(await db.ArtimationHumanReviewRequests.AsNoTracking().Where(value => value.JobId == jobId).OrderBy(value => value.Id).ToArrayAsync(ct)),
            JsonSerializer.Serialize(await db.ArtimationHumanReviewDecisions.AsNoTracking().Where(value => value.JobId == jobId).OrderBy(value => value.Id).ToArrayAsync(ct)),
            JsonSerializer.Serialize(await db.ArtimationEvidenceMaterializations.AsNoTracking().Where(value => value.JobId == jobId).OrderBy(value => value.Id).ToArrayAsync(ct)),
            JsonSerializer.Serialize(await db.ArtimationEvidenceOutputs.AsNoTracking().Where(value => materializationIds.Contains(value.MaterializationId)).OrderBy(value => value.Id).ToArrayAsync(ct)),
            JsonSerializer.Serialize(await db.ArtimationEvidenceMappingSnapshots.AsNoTracking().Where(value => materializationIds.Contains(value.MaterializationId)).OrderBy(value => value.Id).ToArrayAsync(ct)),
            JsonSerializer.Serialize(await db.ArtimationAuditEvents.AsNoTracking().Where(value => value.ExecutionBindingId == job.ExecutionBindingId).OrderBy(value => value.Id).ToArrayAsync(ct)));
    }

    private static async Task<ArtimationJobState> CreateForeignContinuationFkFixtureAsync(Fixture f, Guid originalJobId, CancellationToken ct)
    {
        await using var db = f.OpenTenant();
        var original = await db.ArtimationJobs.AsNoTracking().SingleAsync(value => value.Id == originalJobId, ct);
        var originalBinding = await db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(value => value.Id == original.ExecutionBindingId, ct);
        // New synthetic legacy rows exist solely to prove that ParentJobId must match Target,
        // even when a foreign principal Job ID exists in this isolated test database.
        // No runtime scope is opened for ForeignTarget and these rows are never execution authority.
        var binding = JsonSerializer.Deserialize<ArtimationExecutionBinding>(JsonSerializer.Serialize(originalBinding))!;
        binding.Id = Guid.NewGuid(); binding.ExecutionId = Guid.NewGuid(); binding.CorrelationId = Guid.NewGuid();
        binding.ActorOrganizationId = f.ForeignTarget; binding.TargetOrganizationId = f.ForeignTarget;
        binding.AccessPath = "DirectMember"; binding.Designation = null; binding.AccessGrantId = null;
        binding.BindingFingerprint = ArtimationExecutionBindingFingerprint.Compute(binding);
        var job = JsonSerializer.Deserialize<ArtimationJob>(JsonSerializer.Serialize(original))!;
        job.Id = Guid.NewGuid(); job.TargetOrganizationId = f.ForeignTarget; job.ExecutionBindingId = binding.Id;
        job.ExecutionId = binding.ExecutionId; job.CorrelationId = binding.CorrelationId;
        job.BindingFingerprint = binding.BindingFingerprint; job.IdempotencyKey = "continuation-foreign-fk-principal";
        job.ConcurrencyToken = Guid.NewGuid(); job.AttemptCount = 0;
        db.AddRange(binding, job);
        await db.SaveChangesAsync(ct);
        return ArtimationJobTenantService.State(job);
    }

    private sealed class ContinuationReceiptReadBarrier(string key) : DbCommandInterceptor
    {
        private readonly TaskCompletionSource<bool> _bothRead = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _readCount;
        public int InitialReadCount => Math.Min(Volatile.Read(ref _readCount), 2);
        public int TotalReadCount => Volatile.Read(ref _readCount);
        public override async ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command,
            CommandExecutedEventData eventData, DbDataReader result, CancellationToken cancellationToken = default)
        {
            // Parent receipt/ancestor reads are deliberately excluded. Both real
            // child target/key SELECT statements must execute before either can save.
            if (command.CommandText.Contains("artimation_run_admissions", StringComparison.Ordinal) &&
                command.CommandText.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase) &&
                command.Parameters.Cast<DbParameter>().Any(value => value.Value is string parameter && parameter == key))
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

    private sealed class ContinuationParentReadGate(Guid parentId) : DbCommandInterceptor
    {
        private readonly TaskCompletionSource<bool> _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _reads;
        public Task Entered => _entered.Task;
        public void Release() => _release.TrySetResult(true);
        public override async ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command,
            CommandExecutedEventData eventData, DbDataReader result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("artimation_jobs", StringComparison.Ordinal) &&
                command.CommandText.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase) &&
                command.Parameters.Cast<DbParameter>().Any(value => value.Value is Guid parameter && parameter == parentId) &&
                Interlocked.Increment(ref _reads) == 1)
            {
                _entered.TrySetResult(true);
                await _release.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
            }
            return result;
        }
    }
}
