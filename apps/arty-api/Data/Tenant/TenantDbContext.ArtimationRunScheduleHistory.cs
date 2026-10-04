using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<ArtimationRunSchedule> ArtimationRunSchedules => Set<ArtimationRunSchedule>();
    public DbSet<ArtimationRunScheduleVersion> ArtimationRunScheduleVersions => Set<ArtimationRunScheduleVersion>();
    public DbSet<ArtimationRunScheduleAudit> ArtimationRunScheduleAudits => Set<ArtimationRunScheduleAudit>();
    private void EnforceArtimationRunScheduleHistory()
    {
        if (ChangeTracker.Entries<ArtimationRunScheduleVersion>().Any(value => value.State is EntityState.Modified or EntityState.Deleted) ||
            ChangeTracker.Entries<ArtimationRunScheduleAudit>().Any(value => value.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Schedule versions and audit history are immutable.");
        var audits = ChangeTracker.Entries<ArtimationRunScheduleAudit>().Where(value => value.State == EntityState.Added).Select(value => value.Entity).ToArray();
        var versions = ChangeTracker.Entries<ArtimationRunScheduleVersion>().Where(value => value.State == EntityState.Added).Select(value => value.Entity).ToArray();
        foreach (var entry in ChangeTracker.Entries<ArtimationRunSchedule>())
        {
            if (entry.State == EntityState.Deleted) throw new InvalidOperationException("Schedule history cannot be deleted.");
            if (entry.State is not (EntityState.Added or EntityState.Modified)) continue;
            var root = entry.Entity;
            if (root.TargetOrganizationId == Guid.Empty || root.ConcurrencyToken == Guid.Empty ||
                root.CreatedAtUtc.Kind != DateTimeKind.Utc || root.UpdatedAtUtc.Kind != DateTimeKind.Utc ||
                root.Status is not ("Active" or "Paused" or "Retired"))
                throw new InvalidOperationException("Schedule lifecycle state is invalid.");
            var eventType = "Created";
            if (entry.State == EntityState.Added)
            {
                if (root.Status != "Active" || root.CurrentVersionNumber != 1 ||
                    !versions.Any(value => value.ScheduleId == root.Id && value.VersionNumber == 1))
                    throw new InvalidOperationException("A schedule starts with one active immutable publication.");
            }
            else
            {
                var originalStatus = entry.OriginalValues.GetValue<string>(nameof(ArtimationRunSchedule.Status));
                if (entry.Property(value => value.TargetOrganizationId).IsModified || entry.Property(value => value.Key).IsModified ||
                    entry.Property(value => value.CreatedAtUtc).IsModified || originalStatus == "Retired" ||
                    entry.OriginalValues.GetValue<Guid>(nameof(ArtimationRunSchedule.ConcurrencyToken)) == root.ConcurrencyToken)
                    throw new InvalidOperationException("Schedule identity, concurrency and retirement are immutable.");
                var originalVersion = entry.OriginalValues.GetValue<int>(nameof(ArtimationRunSchedule.CurrentVersionNumber));
                if (root.CurrentVersionNumber == originalVersion && IsOccurrenceCursorAdvance(entry))
                {
                    RequireOccurrenceCursorAdvance(entry);
                    continue;
                }
                if (root.CurrentVersionNumber != originalVersion)
                {
                    if (root.Status != originalStatus || root.CurrentVersionNumber != originalVersion + 1 ||
                        !versions.Any(value => value.ScheduleId == root.Id && value.VersionNumber == root.CurrentVersionNumber))
                        throw new InvalidOperationException("Schedule publication must append exactly one immutable version.");
                    eventType = "VersionPublished";
                }
                else eventType = (originalStatus, root.Status) switch
                {
                    ("Active", "Paused") => "Paused", ("Paused", "Active") => "Resumed",
                    ("Active" or "Paused", "Retired") => "Retired",
                    _ => throw new InvalidOperationException("Schedule lifecycle transition is invalid.")
                };
            }
            if (audits.Count(value => value.ScheduleId == root.Id && value.TargetOrganizationId == root.TargetOrganizationId && value.EventType == eventType) != 1)
                throw new InvalidOperationException("A schedule mutation requires its exact atomic audit event.");
        }
        foreach (var version in versions)
            if (!audits.Any(value => value.ScheduleId == version.ScheduleId && value.ScheduleVersionId == version.Id && value.Fingerprint == version.Fingerprint))
                throw new InvalidOperationException("Schedule publication requires its immutable audit pin.");
    }
}