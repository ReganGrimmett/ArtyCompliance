using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Storage;
using Arty.Application.Artifacts;
using Arty.Application.Artimation.Evidence;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

// Metadata commits and provider calls are deliberately separate. No live operation,
// source/publication, workload, budget or tenant transaction crosses provider I/O.
public sealed partial class ArtimationInvocationOutputService
{
    private readonly ArtimationRunnerLeaseOperationAuthority _authority;
    private readonly IArtifactStorageAdmissionScopeFactory _scopes;
    private readonly ArtifactStorageQuotaTenantService _quota;
    private readonly IArtifactObjectStorageBindingSessionFactory _storage;
    private readonly IArtimationConnectionExecutionAuthority _connections;
    private readonly IArtimationPublishedOutputPolicySource _scripts;
    private readonly ArtifactUploadLimits _limits;
    internal ArtimationInvocationOutputService(ArtimationRunnerLeaseOperationAuthority authority,
        IArtifactStorageAdmissionScopeFactory scopes, ArtifactStorageQuotaTenantService quota,
        IArtifactObjectStorageBindingSessionFactory storage, IArtimationConnectionExecutionAuthority connections,
        IArtimationPublishedOutputPolicySource scripts, ArtifactUploadLimits limits)
    { _authority = authority; _scopes = scopes; _quota = quota; _storage = storage; _connections = connections; _scripts = scripts; _limits = limits; }

    private async Task<T> MetadataAsync<T>(HttpContext request, Guid target, Guid job, Guid attempt,
        ArtimationRunnerLeaseRequest envelope, Guid invocation,
        Func<LiveOutputContext, CancellationToken, Task<T>> action, CancellationToken ct)
    {
        await using var operation = await _authority.OpenAsync(request, target, job, attempt, envelope, true, ct);
        await using var scope = await _scopes.OpenInvocationAsync(operation, ct);
        await _quota.AcquireBudgetAsync(scope, ct);
        await using var policy = await ArtimationInvocationOutputPolicy.AcquireAsync(operation, invocation, _connections, _scripts, ct);
        scope.SetAdditionalAuthority(token => policy.RequireCurrentAsync(operation, token));
        await policy.RequireCurrentAsync(operation, ct);
        var result = await action(new(operation, scope, policy), ct);
        await policy.RequireCurrentAsync(operation, ct);
        ct.ThrowIfCancellationRequested(); return result;
    }

    private async Task<T> ProviderAsync<T>(HttpContext request, Guid target, Guid job, Guid attempt,
        ArtimationRunnerLeaseRequest envelope, Guid invocation, Guid stageId,
        Func<TenantDbContext, ArtimationInvocationOutputStage, ArtifactStorageAdmissionReservation,
            DateTime, CancellationToken, Task<T>> action, CancellationToken ct)
    {
        await using var operation = await _authority.OpenAsync(request, target, job, attempt, envelope, true, ct);
        ArtimationInvocationOutputStage stage; ArtifactStorageAdmissionReservation reservation; DateTime deadline;
        await using (var scope = await _scopes.OpenInvocationAsync(operation, ct))
        {
            await _quota.AcquireBudgetAsync(scope, ct);
            await using var policy = await ArtimationInvocationOutputPolicy.AcquireAsync(operation, invocation, _connections, _scripts, ct);
            scope.SetAdditionalAuthority(token => policy.RequireCurrentAsync(operation, token));
            var context = new LiveOutputContext(operation, scope, policy);
            stage = await LoadStageAsync(context, stageId, ct);
            reservation = await RequireReservationAsync(context, stage, ct);
            deadline = new[] { stage.ExpiresAtUtc, policy.Deadline }.Min();
            await scope.SaveAndCommitAsync(ct); // also proves current authority after awaits
        }
        await operation.ReleaseWorkloadForStorageIOAsync();
        ArtifactPinnedStorageTransferIdentity.RequireNoTenantFence(operation.Db);
        using var bounded = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var remaining = deadline - DateTime.UtcNow;
        if (remaining <= TimeSpan.Zero) throw Denied();
        bounded.CancelAfter(remaining);
        return await action(operation.Db, stage, reservation, deadline, bounded.Token);
    }

    private async Task<ArtimationInvocationOutputStage> LoadStageAsync(LiveOutputContext context, Guid id, CancellationToken ct)
    {
        var stage = await context.Db.ArtimationInvocationOutputStages.SingleOrDefaultAsync(value => value.Id == id &&
            value.TargetOrganizationId == context.Operation.Target && value.InvocationId == context.Policy.Invocation.Id, ct) ?? throw Denied();
        var admission = ArtimationInvocationOutputStageReader.ReadStage(stage);
        var operation = context.Operation;
        if (stage.JobId != operation.Job.Id || stage.AttemptId != operation.Attempt.Id || stage.RunnerInstanceId != operation.Lease.RunnerInstanceId ||
            stage.ExecutionBindingId != operation.Job.ExecutionBindingId || stage.ExecutionId != operation.Job.ExecutionId ||
            stage.WorkloadBindingId != operation.Attempt.WorkloadBindingId || stage.WorkloadIdentityFingerprint != operation.Attempt.WorkloadIdentityFingerprint ||
            admission.LeaseFingerprint != ArtimationInvocationOutputRules.LeaseFingerprint(operation.Lease) ||
            admission.AdmissionInvocationToken != context.Policy.Invocation.ConcurrencyToken || stage.ExpiresAtUtc <= DateTime.UtcNow ||
            stage.ExpiresAtUtc > context.Policy.Deadline || admission.Output != context.Policy.Observe(new(stage.OutputKey,
                admission.Output.FileSizeBytes, admission.Output.Sha256Hex, admission.Output.ObservedAtUtc))) throw Denied();
        ArtimationInvocationOutputStageReader.RequireNewPersistedParent(context.Db, stage);
        return stage;
    }

    private async Task<ArtifactStorageAdmissionReservation> RequireReservationAsync(LiveOutputContext context,
        ArtimationInvocationOutputStage stage, CancellationToken ct)
    {
        var row = await _quota.FindOperationAsync(context.Scope, ArtifactStorageQuotaOwnerKinds.InvocationStage,
            stage.InvocationId, stage.UploadOperationId, ct) ?? throw Denied();
        _ = ArtifactPinnedStorageTransferIdentity.FromStage(stage, row);
        return row;
    }
    private static void RequireToken(ArtimationInvocationOutputStage stage, Guid expected)
    { if (expected == Guid.Empty || expected != stage.ConcurrencyToken) throw new ArtifactUploadConcurrencyException("Invocation output changed concurrently."); }
    private static void Touch(ArtimationInvocationOutputStage stage, string state)
    {
        stage.State = state; stage.UpdatedAtUtc = ArtimationInvocationOutputRules.Microseconds(DateTime.UtcNow);
        stage.ConcurrencyToken = Guid.NewGuid();
        if (ArtimationInvocationOutputStageStates.IsTerminal(state)) stage.CompletedAtUtc = stage.UpdatedAtUtc;
    }
    private static async Task<ArtimationInvocationOutputTransferState> StateAsync(TenantDbContext db, ArtimationInvocationOutputStage stage, CancellationToken ct)
    {
        var parts = await db.ArtimationInvocationOutputParts.AsNoTracking().Where(value => value.StageId == stage.Id &&
            value.TargetOrganizationId == stage.TargetOrganizationId).OrderBy(value => value.PartNumber)
            .Select(value => new ArtimationInvocationOutputPartObservation(value.PartNumber, value.FileSizeBytes, value.Sha256Hex, value.ProviderETag)).ToArrayAsync(ct);
        ArtimationInvocationOutputReceiptReference? reference = null;
        if (stage.State == ArtimationInvocationOutputStageStates.Quarantined)
        {
            var receipt = await db.ArtimationInvocationOutputStageReceipts.AsNoTracking().SingleAsync(value => value.StageId == stage.Id, ct);
            reference = new(stage.Id, receipt.ReceiptFingerprint);
            _ = await ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(db, stage.TargetOrganizationId, reference, ct);
        }
        return new(stage.Id, stage.State, stage.OutputKey, stage.PartSizeBytes, stage.PartCount, stage.ExpiresAtUtc, stage.ConcurrencyToken, reference, parts, ArtimationInvocationOutputStageReader.ReadStage(stage).Output);
    }
    private sealed record LiveOutputContext(ArtimationRunnerLeaseOperationScope Operation, ArtifactStorageAdmissionScope Scope,
        ArtimationInvocationOutputPolicy Policy)
    { internal TenantDbContext Db => Operation.Db; }
    private static ArtimationRunnerWorkloadException Denied() => ArtimationRunnerLeaseOperationAuthority.Denied();
}