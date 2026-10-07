using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Data.Tenant.Artimation;
public sealed record ArtifactAutomationRun(Guid Id, Guid ExecutionId, string State, string RunnerType, int AttemptCount,
    DateTime QueuedAtUtc, DateTime? StartedAtUtc, DateTime? CompletedAtUtc, bool CancellationRequested,
    Guid ArtifactDefinitionVersionId, Guid RecipeVersionId, Guid ConnectionId, Guid ConnectionVersionId,
    string? EvidenceState, int OutputCount, int CompletedOutputCount);
public sealed record ArtifactAutomationRuntime(Guid TargetOrganizationId, Guid ArtifactId, int ActiveRunCount,
    ArtimationWorkspacePage<ArtifactAutomationRun> Runs)
{
    public ArtifactAutomationRun? LastSuccessfulRun { get; init; }
    public ArtifactAutomationEvidenceSnapshot? LatestEvidence { get; init; }
    public int ActiveScheduleCount { get; init; }
    public ArtifactAutomationNextSchedule? NextSchedule { get; init; }
}
public sealed record ArtifactAutomationNextSchedule(Guid ScheduleId, string Name, DateTime ScheduledForUtc, string TimeZoneId);
public sealed record ArtifactAutomationEvidenceSnapshot(Guid ArtifactId, Guid JobId, Guid ArtifactVersionId, int VersionNumber,
    string StorageState, string LifecycleState, DateTime CollectedAtUtc, DateTime? ObservedAtUtc,
    DateTime? FreshUntilUtc, DateTime? ExpiresAtUtc);
public sealed partial class ArtifactAutomationExperienceTenantService
{
    public async Task<ArtifactAutomationRuntime> RuntimeAsync(Guid target, Guid id, ActiveSecurityContext current,
        int skip = 0, int take = 25, CancellationToken ct = default)
    {
        Require(current, target, false);
        ArtimationWorkspaceAuthority.Require(current, target, P.Runs.View);
        await ArtifactAsync(target, id, ct);
        if (skip is < 0 or > 1000000 || take is < 1 or > 100) throw Invalid();
        // Join the immutable origin, never the mutable Artifact/configuration selection or a client filter.
        var origins = db.Set<ArtifactArtimationOrigin>().AsNoTracking().Where(x => x.ArtifactId == id && x.TargetOrganizationId == target);
        var jobs = db.ArtimationJobs.AsNoTracking().Where(x => x.TargetOrganizationId == target &&
            x.ExecutionBinding.TargetOrganizationId == target && x.ExecutionId == x.ExecutionBinding.ExecutionId &&
            origins.Any(o => o.ArtifactDefinitionId == x.ExecutionBinding.ArtifactDefinitionId));
        var evidenceVisible = current.HasPermission(P.Evidence.View);
        var total = await jobs.CountAsync(ct);
        var active = await jobs.CountAsync(x => x.State == ArtimationJobStates.Queued || x.State == ArtimationJobStates.Running ||
            x.State == ArtimationJobStates.Dispatching || x.State == ArtimationJobStates.ReviewPending, ct);
        System.Linq.Expressions.Expression<Func<ArtimationJob, ArtifactAutomationRun>> snapshot = x => new ArtifactAutomationRun(x.Id, x.ExecutionId, x.State, x.RunnerType, x.AttemptCount, x.QueuedAtUtc,
                x.StartedAtUtc, x.CompletedAtUtc, x.CancellationRequestedAtUtc.HasValue, x.ExecutionBinding.ArtifactDefinitionVersionId,
                x.ExecutionBinding.ArtimationVersionId, x.ExecutionBinding.ConnectionId, x.ExecutionBinding.ConnectionVersionId,
                evidenceVisible ? db.ArtimationEvidenceMaterializations.Where(m => m.JobId == x.Id && m.TargetOrganizationId == target)
                    .Select(m => m.Outputs.Where(o => o.IsPrimary && o.ArtifactVersionId.HasValue)
                        .Select(o => o.ArtifactVersion!.StorageState).FirstOrDefault() ?? m.State).FirstOrDefault() : null,
                evidenceVisible ? db.ArtimationEvidenceMaterializations.Where(m => m.JobId == x.Id && m.TargetOrganizationId == target).Select(m => m.OutputCount).FirstOrDefault() : 0,
                evidenceVisible ? db.ArtimationEvidenceMaterializations.Where(m => m.JobId == x.Id && m.TargetOrganizationId == target).Select(m => m.CompletedOutputCount).FirstOrDefault() : 0);
        var selected = await jobs.OrderByDescending(x => x.QueuedAtUtc).ThenBy(x => x.Id).Skip(skip).Take(take).Select(snapshot).ToArrayAsync(ct);
        // Summary queries use the whole scoped stream, independently of the visible history page.
        var successful = await jobs.Where(x => x.State == ArtimationJobStates.Succeeded)
            .OrderByDescending(x => x.CompletedAtUtc).ThenBy(x => x.Id).Select(snapshot).FirstOrDefaultAsync(ct);
        ArtifactAutomationEvidenceSnapshot? latestEvidence = null;
        if (evidenceVisible)
        {
            latestEvidence = await (from materialization in db.ArtimationEvidenceMaterializations.AsNoTracking()
                join output in db.Set<ArtimationEvidenceOutput>().AsNoTracking() on materialization.Id equals output.MaterializationId
                join version in db.Set<ArtifactVersion>().AsNoTracking() on output.ArtifactVersionId equals (Guid?)version.Id
                where materialization.TargetOrganizationId == target && materialization.OriginArtifactId == id &&
                    jobs.Any(job => job.Id == materialization.JobId) && output.IsPrimary && output.ArtifactId == id &&
                    version.ArtifactId == id && output.CompletedAtUtc.HasValue
                orderby output.CompletedAtUtc descending, version.Id
                select new ArtifactAutomationEvidenceSnapshot(id, materialization.JobId, version.Id, version.VersionNumber,
                    version.StorageState, version.LifecycleState, output.CompletedAtUtc!.Value,
                    version.EvidenceObservedAtUtc, version.FreshUntilUtc, version.ExpiresAtUtc)).FirstOrDefaultAsync(ct);
        }
        var schedules = from root in db.ArtimationRunSchedules.AsNoTracking()
            join version in db.ArtimationRunScheduleVersions.AsNoTracking() on root.Id equals version.ScheduleId
            where root.TargetOrganizationId == target && version.TargetOrganizationId == target &&
                root.CurrentVersionNumber == version.VersionNumber && root.Status == "Active" &&
                origins.Any(origin => origin.ArtifactDefinitionId == version.ArtifactDefinitionId)
            select new { Root = root, Version = version };
        var activeSchedules = await schedules.CountAsync(ct);
        var nextSchedule = await schedules.Where(x => x.Root.CursorInitialized &&
                x.Root.CursorVersionNumber == x.Root.CurrentVersionNumber && x.Root.NextOccurrenceUtc.HasValue &&
                x.Root.NextEvaluationAtUtc.HasValue)
            .OrderBy(x => x.Root.NextOccurrenceUtc).ThenBy(x => x.Root.Id)
            .Select(x => new ArtifactAutomationNextSchedule(x.Root.Id, x.Version.Name,
                x.Root.NextOccurrenceUtc!.Value, x.Version.TimeZoneId)).FirstOrDefaultAsync(ct);
        return new(target, id, active, new(skip, take, total, selected))
            { LastSuccessfulRun = successful, LatestEvidence = latestEvidence, ActiveScheduleCount = activeSchedules, NextSchedule = nextSchedule };
    }
}