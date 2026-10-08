using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed partial class ArtimationDispatcherTenantService
{
    private static async Task<bool> CollectionSessionAllowsClaimAsync(TenantDbContext db,
        ArtimationJob job, Guid runnerInstanceId, CancellationToken cancellationToken)
    {
        var exists = await db.ArtimationAssessmentCollectionSessions.AsNoTracking()
            .AnyAsync(value => value.Id == job.CorrelationId &&
                value.TargetOrganizationId == job.TargetOrganizationId, cancellationToken);
        if (!exists) return true;

        if (db.Database.IsRelational() && db.Database.CurrentTransaction is not null)
            await db.Database.ExecuteSqlRawAsync(
                "SELECT 1 FROM artimation_assessment_collection_sessions WHERE \"Id\" = {0} FOR UPDATE",
                [job.CorrelationId], cancellationToken);

        var session = await db.ArtimationAssessmentCollectionSessions.AsNoTracking()
            .Include(value => value.Items)
            .SingleAsync(value => value.Id == job.CorrelationId &&
                value.TargetOrganizationId == job.TargetOrganizationId, cancellationToken);
        if (session.State != ArtimationAssessmentCollectionSessionStates.Ready)
            return session.ExpiresAtUtc <= DateTime.UtcNow;
        var item = session.Items.SingleOrDefault(value => value.JobId == job.Id);
        if (item is null) return false;
        var priorJobIds = session.Items.Where(value => value.Ordinal < item.Ordinal && value.JobId.HasValue)
            .OrderBy(value => value.Ordinal).Select(value => value.JobId!.Value).ToArray();
        if (priorJobIds.Length == 0) return true;

        var priorJobs = await db.ArtimationJobs.AsNoTracking().Where(value => priorJobIds.Contains(value.Id))
            .Select(value => new { value.Id, value.State }).ToArrayAsync(cancellationToken);
        if (priorJobs.Length != priorJobIds.Length || priorJobs.Any(value => !ArtimationJobStates.IsTerminal(value.State)))
            return false;

        if (session.ReusePolicyFingerprint is null || session.ExpiresAtUtc <= DateTime.UtcNow)
            return true;
        var latestSuccessful = priorJobIds.Reverse().FirstOrDefault(id =>
            priorJobs.Any(value => value.Id == id && value.State == ArtimationJobStates.Succeeded));
        if (latestSuccessful == Guid.Empty) return true;
        var previousRunner = await db.ArtimationJobAttempts.AsNoTracking()
            .Where(value => value.JobId == latestSuccessful)
            .OrderByDescending(value => value.AttemptNumber)
            .Select(value => (Guid?)value.RunnerInstanceId).FirstOrDefaultAsync(cancellationToken);
        return previousRunner == runnerInstanceId;
    }
}