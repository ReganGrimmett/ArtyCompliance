using System.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

// Consumer authorization grants only an owned metadata mutation of already successful
// execution history. It carries no runner lease, credential or storage-I/O capability.
internal sealed class ArtimationSucceededEvidenceAuthority : IAsyncDisposable
{
    private readonly ArtimationStoredActorAuthorityLease _actor;
    internal ArtimationJob Job { get; }
    internal TenantDbContext Db { get; }
    internal Guid? OriginArtifactId { get; }
    internal Guid Target => Job.TargetOrganizationId;
    internal ActiveSecurityContext Context => _actor.Context;
    private ArtimationSucceededEvidenceAuthority(TenantDbContext db, ArtimationJob job, ArtimationStoredActorAuthorityLease actor, Guid? origin)
    { Db = db; Job = job; _actor = actor; OriginArtifactId = origin; }
    internal static async Task<ArtimationSucceededEvidenceAuthority> AcquireAsync(TenantDbContext db, Guid target, Guid job,
        ArtimationStoredActorAuthority actors, CancellationToken ct)
    {
        var selected = await RequireJobAsync(db, target, job, ct);
        var origin = await ArtifactArtimationOriginAuthority.RequireAsync(db, target, selected.ExecutionBinding.ArtifactDefinitionId, selected.ExecutionBinding.AssessmentId, ct);
        var actor = await actors.AcquireEvidenceActorAsync(db, selected, ct);
        return new(db, selected, actor, origin);
    }
    internal async Task RequireForCommitAsync(CancellationToken ct)
    {
        var current = await RequireJobAsync(Db, Target, Job.Id, ct);
        if (current.ExecutionBindingId != Job.ExecutionBindingId || current.ExecutionBinding.BindingFingerprint != Job.ExecutionBinding.BindingFingerprint ||
            current.Attempts.Single().Id != Job.Attempts.Single().Id) throw Invalid();
        var origin = await ArtifactArtimationOriginAuthority.RequireAsync(Db, Target, current.ExecutionBinding.ArtifactDefinitionId,
            current.ExecutionBinding.AssessmentId, ct, fence: Db.Database.CurrentTransaction is not null);
        if (origin != OriginArtifactId) throw Invalid();
        await _actor.RequireForCommitAsync(ct);
    }
    internal static async Task<ArtimationJob> RequireJobAsync(TenantDbContext db, Guid target, Guid jobId, CancellationToken ct)
    {
        var job = await db.ArtimationJobs.AsNoTracking().Include(value => value.ExecutionBinding).Include(value => value.Attempts)
            .SingleOrDefaultAsync(value => value.TargetOrganizationId == target && value.Id == jobId, ct) ?? throw Invalid();
        var binding = job.ExecutionBinding;
        var attempts = job.Attempts.Where(value => value.State == ArtimationAttemptStates.Succeeded).ToArray();
        if (target == Guid.Empty || job.State != ArtimationJobStates.Succeeded || !job.CompletedAtUtc.HasValue || job.CancellationRequestedAtUtc.HasValue ||
            binding.TargetOrganizationId != target || binding.Id != job.ExecutionBindingId || binding.ExecutionId != job.ExecutionId ||
            binding.CorrelationId != job.CorrelationId || !binding.RequestedByUserId.HasValue ||
            binding.BindingFingerprint != ArtimationExecutionBindingFingerprint.Compute(binding) || attempts.Length != 1 ||
            !attempts[0].CompletedAtUtc.HasValue || attempts[0].JobId != job.Id || attempts[0].RunnerInstanceId == Guid.Empty ||
            !attempts[0].WorkloadBindingId.HasValue || string.IsNullOrWhiteSpace(attempts[0].WorkloadIdentityFingerprint)) throw Invalid();
        var origin = await ArtifactArtimationOriginAuthority.RequireAsync(db, target, binding.ArtifactDefinitionId, binding.AssessmentId, ct);
        if (!binding.AssessmentId.HasValue && !origin.HasValue) throw Invalid();
        // Failed older attempts remain history; only the one successful original attempt is eligible.
        job.Attempts = attempts.ToList();
        return job;
    }
    internal static ArtimationEvidenceTenantException Invalid() => new(409, "artimation.evidence.success_authority.invalid",
        "Exact successful execution history and current original Actor/Target authority are required.");
    public ValueTask DisposeAsync() => _actor.DisposeAsync();
}

public sealed partial class ArtimationStoredActorAuthority
{
    internal async Task<ArtimationStoredActorAuthorityLease> AcquireEvidenceActorAsync(TenantDbContext tenant,
        ArtimationJob selected, CancellationToken token)
    {
        var resources = new List<IAsyncDisposable>();
        try
        {
            var control = await controlPlanes.OpenAsync(token); resources.Add(control); var db = control.Db;
            ArtimationRunAdmissionFences.RequireProvider(db);
            if (db.ChangeTracker.HasChanges() || db.Database.CurrentTransaction is not null || System.Transactions.Transaction.Current is not null) throw Unavailable();
            if (db.Database.IsRelational()) resources.Add(await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, token));
            var binding = selected.ExecutionBinding;
            foreach (var organization in new[] { binding.TargetOrganizationId, binding.ActorOrganizationId }.Distinct().Order())
                await ArtimationRunAdmissionFences.LockAsync<Organization>(db, organization, token);
            await LockStringIdAsync<User>(db, binding.RequestedByUserId!.Value.ToString("D"), token);
            Guid? authorizerAssessment = null;
            if (binding.AccessGrantId.HasValue)
            {
                await ArtimationRunAdmissionFences.LockAsync<ThirdPartyAccessGrant>(db, binding.AccessGrantId.Value, token);
                var grant = await db.ThirdPartyAccessGrants.AsNoTracking().SingleOrDefaultAsync(value => value.Id == binding.AccessGrantId, token) ?? throw Denied();
                authorizerAssessment = grant.AssessmentId;
            }
            var pins = new StoredActorPins(binding.RequestedByUserId.Value, binding.ActorOrganizationId, binding.TargetOrganizationId,
                binding.AssessmentId, authorizerAssessment, binding.AccessPath, binding.Designation, binding.AccessGrantId);
            void Require(ActiveSecurityContext context) => ArtimationRunAdmissionAuthority.Require(context, binding.TargetOrganizationId, binding.AssessmentId);
            var snapshot = await ReadAuthorityAsync(db, pins, Require, null, true, token);
            async Task RequireCommit(CancellationToken ct)
            {
                if (db.Database.IsRelational() && db.Database.CurrentTransaction is null) throw Unavailable();
                var current = await ArtimationSucceededEvidenceAuthority.RequireJobAsync(tenant, selected.TargetOrganizationId, selected.Id, ct);
                if (current.ExecutionBinding.BindingFingerprint != binding.BindingFingerprint) throw Denied();
                await ReadAuthorityAsync(db, pins, Require, snapshot, false, ct);
                ct.ThrowIfCancellationRequested();
            }
            var lease = new ArtimationStoredActorAuthorityLease(snapshot.Context, resources.ToArray(), RequireCommit);
            resources.Clear(); return lease;
        }
        finally { foreach (var resource in resources.AsEnumerable().Reverse()) await resource.DisposeAsync(); }
    }
}