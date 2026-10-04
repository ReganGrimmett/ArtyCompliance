using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Scheduling;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Services.Artimation;

public sealed partial class ArtimationRunScheduleService
{
    private static void StagePublishedCursor(ArtimationRunSchedule root, ArtimationRunScheduleVersion version)
    {
        root.CursorVersionNumber = version.VersionNumber;
        root.CursorInitialized = true;
        root.NextOccurrenceUtc = ArtimationRunOccurrenceRules.FirstAtOrAfter(OccurrenceRecurrence(version), version.AnchorUtc);
        root.NextEvaluationAtUtc = root.Status == "Active" ? root.NextOccurrenceUtc : null;
    }
    private static void StageStatusCursor(ArtimationRunSchedule root) =>
        root.NextEvaluationAtUtc = root.Status == "Active" ? root.NextOccurrenceUtc : null;

    internal static ArtimationRunRecurrence OccurrenceRecurrence(ArtimationRunScheduleVersion version) =>
        new(version.AnchorUtc, version.TimeZoneId, version.RecurrenceRule, version.EndsAtUtc, version.MisfirePolicy,
            version.MaximumCatchUpOccurrences, version.OverlapPolicy, version.MaximumConcurrentRuns, version.MisfireGraceSeconds);

    internal static async Task<(ArtimationRunSchedule Root, ArtimationRunScheduleVersion Version)> ReadOccurrenceSelectionAsync(
        TenantDbContext db, Guid target, AdmitScheduledArtimationRunCommand command, CancellationToken token)
    {
        var root = await ReadRootAsync(db, target, command.ScheduleId, token);
        return await RequireOccurrenceSelectionAsync(db, root, command, token);
    }
    internal static async Task<(ArtimationRunSchedule Root, ArtimationRunScheduleVersion Version)> LockOccurrenceSelectionAsync(
        TenantDbContext db, Guid target, AdmitScheduledArtimationRunCommand command, CancellationToken token)
    {
        var root = await LockRootAsync(db, target, command.ScheduleId, token);
        return await RequireOccurrenceSelectionAsync(db, root, command, token);
    }
    private static async Task<(ArtimationRunSchedule Root, ArtimationRunScheduleVersion Version)> RequireOccurrenceSelectionAsync(
        TenantDbContext db, ArtimationRunSchedule root, AdmitScheduledArtimationRunCommand command, CancellationToken token)
    {
        var version = await RequireHistoricalOccurrenceVersionAsync(db, root, command.ScheduleVersionId, command.ExpectedScheduleFingerprint, token);
        if (root.Status != "Active" || root.CurrentVersionNumber != version.VersionNumber || root.CursorVersionNumber != version.VersionNumber ||
            root.NextOccurrenceUtc is { Kind: not DateTimeKind.Utc } || root.NextEvaluationAtUtc is { Kind: not DateTimeKind.Utc } ||
            root.NextOccurrenceUtc.HasValue != root.NextEvaluationAtUtc.HasValue)
            throw Conflict("artimation.schedule.occurrence.state_conflict", "The same exact active schedule cursor is required.");
        return (root, version);
    }

    internal static async Task<ArtimationRunScheduleVersion> RequireHistoricalOccurrenceVersionAsync(TenantDbContext db,
        ArtimationRunSchedule root, Guid versionId, string fingerprint, CancellationToken token)
    {
        if (root.TargetOrganizationId == Guid.Empty || root.Id == Guid.Empty || root.ConcurrencyToken == Guid.Empty ||
            root.Status is not ("Active" or "Paused" or "Retired") || root.CurrentVersionNumber < 1) throw InvalidPersisted();
        var version = await db.ArtimationRunScheduleVersions.AsNoTracking().SingleOrDefaultAsync(value =>
            value.Id == versionId && value.TargetOrganizationId == root.TargetOrganizationId && value.ScheduleId == root.Id, token)
            ?? throw NotFound();
        RequireVersion(version, root);
        if (version.VersionNumber > root.CurrentVersionNumber || version.Fingerprint != fingerprint)
            throw InvalidPersisted();
        return version;
    }
}