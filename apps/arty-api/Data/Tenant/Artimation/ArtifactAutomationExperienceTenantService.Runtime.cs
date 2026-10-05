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
    ArtimationWorkspacePage<ArtifactAutomationRun> Runs);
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
        var selected = await jobs.OrderByDescending(x => x.QueuedAtUtc).ThenBy(x => x.Id).Skip(skip).Take(take)
            .Select(x => new ArtifactAutomationRun(x.Id, x.ExecutionId, x.State, x.RunnerType, x.AttemptCount, x.QueuedAtUtc,
                x.StartedAtUtc, x.CompletedAtUtc, x.CancellationRequestedAtUtc.HasValue, x.ExecutionBinding.ArtifactDefinitionVersionId,
                x.ExecutionBinding.ArtimationVersionId, x.ExecutionBinding.ConnectionId, x.ExecutionBinding.ConnectionVersionId,
                evidenceVisible ? db.ArtimationEvidenceMaterializations.Where(m => m.JobId == x.Id && m.TargetOrganizationId == target).Select(m => m.State).FirstOrDefault() : null,
                evidenceVisible ? db.ArtimationEvidenceMaterializations.Where(m => m.JobId == x.Id && m.TargetOrganizationId == target).Select(m => m.OutputCount).FirstOrDefault() : 0,
                evidenceVisible ? db.ArtimationEvidenceMaterializations.Where(m => m.JobId == x.Id && m.TargetOrganizationId == target).Select(m => m.CompletedOutputCount).FirstOrDefault() : 0))
            .ToArrayAsync(ct);
        return new(target, id, active, new(skip, take, total, selected));
    }
}