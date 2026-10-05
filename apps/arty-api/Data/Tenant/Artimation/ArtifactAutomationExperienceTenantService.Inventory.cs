using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;
namespace Arty.Api.Data.Tenant.Artimation;
public sealed partial class ArtifactAutomationExperienceTenantService
{
    // Bounded page aggregates: no per-row runtime requests or unbounded history loading.
    private async Task<IReadOnlyList<ArtifactAutomationInventoryItem>> EnrichInventoryAsync(Guid target,
        ArtifactAutomationInventoryItem[] items, ActiveSecurityContext current, CancellationToken ct)
    {
        if (items.Length == 0) return items;
        var ids = items.Select(x => x.ArtifactId).ToArray();
        var versionIds = items.Where(x => x.RecipeVersionId.HasValue).Select(x => x.RecipeVersionId!.Value).ToArray();
        var recipes = await db.ArtimationVersions.AsNoTracking().Where(x => versionIds.Contains(x.Id) &&
                x.Definition.OwnerOrganizationId == target && x.Definition.SourceType == "Organization")
            .Select(x => new { x.Id, x.ArtimationDefinitionId, x.Name, x.VersionNumber }).ToDictionaryAsync(x => x.Id, ct);
        var origins = db.Set<ArtifactArtimationOrigin>().AsNoTracking().Where(x => x.TargetOrganizationId == target && ids.Contains(x.ArtifactId));
        var artifacts = db.Artifacts.AsNoTracking().Where(x => ids.Contains(x.Id) && x.OwnerOrganizationId == target);
        var schedules = from root in db.ArtimationRunSchedules.AsNoTracking()
            join version in db.ArtimationRunScheduleVersions.AsNoTracking() on root.Id equals version.ScheduleId
            where root.TargetOrganizationId == target && version.TargetOrganizationId == target && root.CurrentVersionNumber == version.VersionNumber
            select new { Root = root, Version = version };
        var scheduleRows = await artifacts.Select(a => new {
            a.Id,
            Count = schedules.Count(x => origins.Any(o => o.ArtifactId == a.Id && o.ArtifactDefinitionId == x.Version.ArtifactDefinitionId)),
            Active = schedules.Count(x => x.Root.Status == "Active" && origins.Any(o => o.ArtifactId == a.Id && o.ArtifactDefinitionId == x.Version.ArtifactDefinitionId)),
            Next = schedules.Where(x => x.Root.Status == "Active" && x.Root.CursorInitialized &&
                    x.Root.CursorVersionNumber == x.Root.CurrentVersionNumber && x.Root.NextOccurrenceUtc.HasValue && x.Root.NextEvaluationAtUtc.HasValue &&
                    origins.Any(o => o.ArtifactId == a.Id && o.ArtifactDefinitionId == x.Version.ArtifactDefinitionId))
                .OrderBy(x => x.Root.NextOccurrenceUtc).ThenBy(x => x.Root.Id)
                .Select(x => new ArtifactAutomationNextSchedule(x.Root.Id, x.Version.Name, x.Root.NextOccurrenceUtc!.Value, x.Version.TimeZoneId)).FirstOrDefault()
        }).ToDictionaryAsync(x => x.Id, ct);
        var activeRuns = new Dictionary<Guid, int>();
        var latestRuns = new Dictionary<Guid, ArtifactAutomationInventoryRun>();
        var evidence = new Dictionary<Guid, ArtifactAutomationEvidenceSnapshot>();
        if (current.HasPermission(P.Runs.View))
        {
            var jobs = db.ArtimationJobs.AsNoTracking().Where(x => x.TargetOrganizationId == target &&
                x.ExecutionBinding.TargetOrganizationId == target && x.ExecutionId == x.ExecutionBinding.ExecutionId);
            var counts = await artifacts.Select(a => new {
                a.Id,
                Active = jobs.Count(x => (x.State == "Queued" || x.State == "Dispatching" || x.State == "Running" || x.State == "ReviewPending") &&
                    origins.Any(o => o.ArtifactId == a.Id && o.ArtifactDefinitionId == x.ExecutionBinding.ArtifactDefinitionId)),
                LatestId = jobs.Where(x => origins.Any(o => o.ArtifactId == a.Id && o.ArtifactDefinitionId == x.ExecutionBinding.ArtifactDefinitionId))
                    .OrderByDescending(x => x.QueuedAtUtc).ThenBy(x => x.Id).Select(x => (Guid?)x.Id).FirstOrDefault()
            }).ToArrayAsync(ct);
            activeRuns = counts.ToDictionary(x => x.Id, x => x.Active);
            var jobIds = counts.Where(x => x.LatestId.HasValue).Select(x => x.LatestId!.Value).ToArray();
            var snapshots = await jobs.Where(x => jobIds.Contains(x.Id)).Select(x => new ArtifactAutomationInventoryRun(x.Id, x.State,
                x.RunnerType, x.AttemptCount, x.QueuedAtUtc, x.StartedAtUtc, x.CompletedAtUtc, x.CancellationRequestedAtUtc.HasValue)).ToDictionaryAsync(x => x.Id, ct);
            foreach (var row in counts) if (row.LatestId.HasValue && snapshots.TryGetValue(row.LatestId.Value, out var snapshot)) latestRuns[row.Id] = snapshot;
            if (current.HasPermission(P.Evidence.View))
            {
                var outputs = from materialization in db.ArtimationEvidenceMaterializations.AsNoTracking()
                    join output in db.Set<ArtimationEvidenceOutput>().AsNoTracking() on materialization.Id equals output.MaterializationId
                    join version in db.Set<ArtifactVersion>().AsNoTracking() on output.ArtifactVersionId equals (Guid?)version.Id
                    where materialization.TargetOrganizationId == target && output.IsPrimary && output.CompletedAtUtc.HasValue &&
                        materialization.OriginArtifactId == output.ArtifactId && version.ArtifactId == output.ArtifactId &&
                        jobs.Any(job => job.Id == materialization.JobId && origins.Any(o => o.ArtifactId == output.ArtifactId && o.ArtifactDefinitionId == job.ExecutionBinding.ArtifactDefinitionId))
                    select new { Materialization = materialization, Output = output, Version = version };
                var evidenceRows = await artifacts.Select(a => new { a.Id, Evidence = outputs.Where(x => x.Output.ArtifactId == a.Id)
                    .OrderByDescending(x => x.Output.CompletedAtUtc).ThenBy(x => x.Version.Id)
                    .Select(x => new ArtifactAutomationEvidenceSnapshot(a.Id, x.Materialization.JobId, x.Version.Id, x.Version.VersionNumber,
                        x.Version.StorageState, x.Version.LifecycleState, x.Output.CompletedAtUtc!.Value, x.Version.EvidenceObservedAtUtc,
                        x.Version.FreshUntilUtc, x.Version.ExpiresAtUtc)).FirstOrDefault() }).ToArrayAsync(ct);
                foreach (var row in evidenceRows) if (row.Evidence is not null) evidence[row.Id] = row.Evidence;
            }
        }
        var now = DateTime.UtcNow;
        return items.Select(item => {
            var schedule = scheduleRows[item.ArtifactId];
            var version = item.RecipeVersionId.HasValue && recipes.TryGetValue(item.RecipeVersionId.Value, out var found) && found.ArtimationDefinitionId == item.RecipeId ? found : null;
            evidence.TryGetValue(item.ArtifactId, out var snapshot); latestRuns.TryGetValue(item.ArtifactId, out var run);
            return item with { RecipeName = version?.Name, RecipeVersionNumber = version?.VersionNumber,
                ScheduleCount = schedule.Count, ActiveScheduleCount = schedule.Active, NextSchedule = schedule.Next,
                ActiveRunCount = activeRuns.TryGetValue(item.ArtifactId, out var active) ? active : null, LatestRun = run, LatestEvidence = snapshot,
                EvidenceFreshnessState = snapshot is null ? null : ArtifactFreshnessEvaluator.Evaluate(new(snapshot.ObservedAtUtc, snapshot.FreshUntilUtc, snapshot.ExpiresAtUtc), now) };
        }).ToArray();
    }
}