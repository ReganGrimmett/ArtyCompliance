using System.Data;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Services.Artimation;

public sealed record ArtimationRunnerRequestSettlementControl(Guid RequestId, Guid TargetOrganizationId, Guid JobId,
    Guid AttemptId, Guid ExecutionId, Guid RunnerInstanceId, string LeaseFingerprint, string AttemptState, DateTime CompletedAtUtc);

public sealed class ArtimationRunnerRequestSettlementService(ArtimationRunnerWorkloadIdentityResolver identities,
    IArtimationConnectionControlPlaneScopeFactory controlPlanes, IArtimationConnectionRuntimeTenantScopeFactory runtimeTenants,
    ArtimationRunnerLeaseOperationAuthority operationAuthority)
{
    internal async Task<ArtimationRunnerRequestSettlementControl?> ReadAsync(HttpContext request, Guid target, Guid requestId,
        ArtimationRunnerRecoveryRequest envelope, CancellationToken ct = default)
    {
        var principal = ArtimationRunnerPrincipalValidator.FromRequest(request) ?? throw ArtimationRunnerLeaseOperationAuthority.Denied();
        var pin = await ArtimationRunnerWorkloadClaimPin.CreateAsync(request, identities, controlPlanes, ct);
        var claim = new ArtimationRunnerClaimRequestEnvelope(requestId, envelope.ProtocolVersion, envelope.ApplicationVersion, envelope.BuildSha256);
        _ = ArtimationRunnerWorkloadClaimRequestPin.Create(pin, target, claim);
        await operationAuthority.RequireTargetScopeAsync(pin.Registration, target, ct);
        await using var tenant = await runtimeTenants.OpenAsync(target, ct); var db = tenant.Db;
        if (db.ChangeTracker.HasChanges() || db.Database.CurrentTransaction is not null ||
            System.Transactions.Transaction.Current is not null || db.Database.AutoTransactionBehavior == AutoTransactionBehavior.Never)
            throw new ArtimationDispatchException("artimation.dispatch.unit_of_work.invalid", "A clean independently owned settlement scope is required.");
        await using var workloadFence = await pin.AcquireAsync(ct);
        var original = await db.ArtimationJobAttempts.AsNoTracking().SingleOrDefaultAsync(v =>
            v.WorkloadBindingId == pin.BindingId && v.WorkloadClaimRequestId == requestId, ct);
        if (original is null)
        {
            if (await db.ArtimationJobAttempts.AsNoTracking().AnyAsync(v => v.RunnerInstanceId == pin.Registration.RunnerInstanceId &&
                v.WorkloadClaimRequestId == requestId && v.WorkloadBindingId != pin.BindingId, ct))
                throw ArtimationRunnerLeaseOperationAuthority.Denied();
            await operationAuthority.RequireTargetScopeAsync(pin.Registration, target, ct);
            await pin.RequireCurrentAsync(pin.Registration, ct);
            return null; // Absence is never permission to clear a native-begun selector.
        }
        IDbContextTransaction? transaction = null;
        try
        {
            if (db.Database.IsRelational()) transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
            var job = db.Database.IsRelational()
                ? await db.ArtimationJobs.FromSqlInterpolated($"SELECT * FROM artimation_jobs WHERE \"Id\"={original.JobId} AND \"TargetOrganizationId\"={target} FOR SHARE")
                    .AsNoTracking().Include(v => v.ExecutionBinding).SingleOrDefaultAsync(ct)
                : await db.ArtimationJobs.AsNoTracking().Include(v => v.ExecutionBinding).SingleOrDefaultAsync(v => v.Id == original.JobId && v.TargetOrganizationId == target, ct);
            var attempt = db.Database.IsRelational()
                ? await db.ArtimationJobAttempts.FromSqlInterpolated($"SELECT * FROM artimation_job_attempts WHERE \"Id\"={original.Id} AND \"JobId\"={original.JobId} FOR SHARE")
                    .AsNoTracking().SingleOrDefaultAsync(ct)
                : await db.ArtimationJobAttempts.AsNoTracking().SingleOrDefaultAsync(v => v.Id == original.Id && v.JobId == original.JobId, ct);
            if (job is null || attempt is null) throw ArtimationRunnerRequestSettlementProof.Invalid();
            attempt.Job = job;
            ArtimationRunnerClaimRequestFingerprint.RequireReceipt(attempt, target, pin.BindingId, pin.IdentityFingerprint, claim);
            var ready = await ArtimationRunnerRequestSettlementProof.RequireAsync(db, job, attempt, ct);
            var authority = new ArtimationRunnerRecoveryAuthority(controlPlanes);
            await authority.RequireCurrentAsync(pin, principal, job, attempt, envelope, ct, requireLatestAttempt: false);
            ct.ThrowIfCancellationRequested();
            if (!ready) return null;
            return new(requestId, target, job.Id, attempt.Id, job.ExecutionId, attempt.RunnerInstanceId,
                ArtimationRunnerClaimLeaseFingerprint.Compute(requestId, target, job.Id, attempt.Id, job.ExecutionId,
                    attempt.RunnerInstanceId, attempt.AttemptNumber, attempt.LeaseToken, envelope.ProtocolVersion,
                    attempt.RunnerApplicationVersion, attempt.RunnerBuildSha256, job.TimeoutSeconds), attempt.State, attempt.CompletedAtUtc!.Value);
        }
        finally { if (transaction is not null) await transaction.DisposeAsync(); }
    }
}