using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Scheduling;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<ArtimationRunScheduleOccurrence> ArtimationRunScheduleOccurrences => Set<ArtimationRunScheduleOccurrence>();

    private bool IsOccurrenceCursorAdvance(EntityEntry<ArtimationRunSchedule> entry) =>
        entry.State == EntityState.Modified && entry.Entity.Status == "Active" &&
        entry.OriginalValues.GetValue<string>(nameof(ArtimationRunSchedule.Status)) == "Active" &&
        entry.OriginalValues.GetValue<int>(nameof(ArtimationRunSchedule.CurrentVersionNumber)) == entry.Entity.CurrentVersionNumber &&
        ChangeTracker.Entries<ArtimationRunScheduleOccurrence>().Any(value => value.State == EntityState.Added && value.Entity.ScheduleId == entry.Entity.Id);

    private void RequireOccurrenceCursorAdvance(EntityEntry<ArtimationRunSchedule> entry)
    {
        var root = entry.Entity;
        var candidates = ChangeTracker.Entries<ArtimationRunScheduleOccurrence>().Where(value => value.State == EntityState.Added &&
            value.Entity.TargetOrganizationId == root.TargetOrganizationId && value.Entity.ScheduleId == root.Id).ToArray();
        if (candidates.Length != 1 || ChangeTracker.Entries<ArtimationRunScheduleVersion>().Any(value => value.State == EntityState.Added && value.Entity.ScheduleId == root.Id) ||
            ChangeTracker.Entries<ArtimationRunScheduleAudit>().Any(value => value.State == EntityState.Added && value.Entity.ScheduleId == root.Id))
            throw new InvalidOperationException("A cursor advance requires exactly one immutable occurrence and no management transition.");
        var occurrence = candidates[0].Entity;
        var wasInitialized = entry.OriginalValues.GetValue<bool>(nameof(ArtimationRunSchedule.CursorInitialized));
        var version = ChangeTracker.Entries<ArtimationRunScheduleVersion>().Where(value => value.State == EntityState.Unchanged &&
            value.Entity.Id == occurrence.ScheduleVersionId).Select(value => value.Entity).SingleOrDefault();
        var expectedFrom = wasInitialized ? entry.OriginalValues.GetValue<DateTime?>(nameof(ArtimationRunSchedule.NextOccurrenceUtc)) :
            version is null ? null : ArtimationRunOccurrenceRules.FirstAtOrAfter(Recurrence(version), version.AnchorUtc);
        if (!root.CursorInitialized || expectedFrom != occurrence.EvaluationFromUtc ||
            entry.OriginalValues.GetValue<Guid>(nameof(ArtimationRunSchedule.ConcurrencyToken)) != occurrence.PreviousScheduleConcurrencyToken ||
            root.ConcurrencyToken != occurrence.ResultScheduleConcurrencyToken || root.CursorVersionNumber != root.CurrentVersionNumber ||
            entry.OriginalValues.GetValue<int>(nameof(ArtimationRunSchedule.CursorVersionNumber)) != root.CurrentVersionNumber ||
            root.NextOccurrenceUtc != occurrence.NextOccurrenceUtc || root.NextEvaluationAtUtc != occurrence.NextOccurrenceUtc ||
            root.UpdatedAtUtc != occurrence.CreatedAtUtc)
            throw new InvalidOperationException("The occurrence and cursor transition must commit together.");
    }

    private void EnforceArtimationRunScheduleOccurrenceHistory()
    {
        if (ChangeTracker.Entries<ArtimationRunScheduleOccurrence>().Any(value => value.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Schedule occurrence and range decisions are immutable.");
        foreach (var entry in ChangeTracker.Entries<ArtimationRunSchedule>())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified)) continue;
            var root = entry.Entity;
            if (root.CursorVersionNumber != root.CurrentVersionNumber || root.NextOccurrenceUtc is { Kind: not DateTimeKind.Utc } ||
                root.NextEvaluationAtUtc is { Kind: not DateTimeKind.Utc } || root.NextOccurrenceUtc is { } due && due.Ticks % 10 != 0 ||
                root.NextEvaluationAtUtc is { } evaluation && evaluation.Ticks % 10 != 0) throw new InvalidOperationException("The cursor must belong to the exact current immutable version.");
            if (IsOccurrenceCursorAdvance(entry)) { RequireOccurrenceCursorAdvance(entry); continue; }
            var published = ChangeTracker.Entries<ArtimationRunScheduleVersion>().Where(value => value.State == EntityState.Added &&
                value.Entity.ScheduleId == root.Id && value.Entity.VersionNumber == root.CurrentVersionNumber).Select(value => value.Entity).SingleOrDefault();
            if (published is not null)
            {
                var first = ArtimationRunOccurrenceRules.FirstAtOrAfter(Recurrence(published), published.AnchorUtc);
                if (!root.CursorInitialized || root.NextOccurrenceUtc != first) throw new InvalidOperationException("Publication must reset the cursor from its exact sealed recurrence.");
            }
            else if (entry.State == EntityState.Added || entry.Property(value => value.NextOccurrenceUtc).IsModified || entry.Property(value => value.CursorVersionNumber).IsModified || entry.Property(value => value.CursorInitialized).IsModified)
                throw new InvalidOperationException("Only an immutable publication or occurrence may change the due cursor.");
            if (root.NextEvaluationAtUtc != (root.Status == "Active" ? root.NextOccurrenceUtc : null))
                throw new InvalidOperationException("Only active scheduling intent has a due evaluation cursor.");
        }
        foreach (var receipt in ChangeTracker.Entries<ArtimationRunAdmission>().Where(value => value.State == EntityState.Added).Select(value => value.Entity))
        {
            var scheduledPins = receipt.ScheduleId.HasValue || receipt.ScheduleVersionId.HasValue || receipt.ScheduleFingerprint is not null || receipt.ScheduledForUtc.HasValue;
            if (receipt.OperationKind == "Scheduled")
            {
                if (!receipt.ScheduleId.HasValue || !receipt.ScheduleVersionId.HasValue || receipt.ScheduleFingerprint is null || !receipt.ScheduledForUtc.HasValue ||
                    ChangeTracker.Entries<ArtimationRunScheduleOccurrence>().Count(value => value.State == EntityState.Added && value.Entity.Outcome == "Queued" &&
                        value.Entity.RunAdmissionId == receipt.Id && value.Entity.TargetOrganizationId == receipt.TargetOrganizationId) != 1)
                    throw new InvalidOperationException("A Scheduled receipt cannot commit without its exact immutable occurrence.");
            }
            else if (scheduledPins) throw new InvalidOperationException("Released Manual/Retry/Rerun receipt identity cannot acquire schedule pins.");
        }
        foreach (var row in ChangeTracker.Entries<ArtimationRunScheduleOccurrence>().Where(value => value.State == EntityState.Added).Select(value => value.Entity))
        {
            if (row.Id == Guid.Empty || row.TargetOrganizationId == Guid.Empty || row.ScheduleId == Guid.Empty || row.ScheduleVersionId == Guid.Empty ||
                !IsUtcMicrosecond(row.EvaluationFromUtc) || !IsUtcMicrosecond(row.ScheduledForUtc) ||
                !IsUtcMicrosecond(row.CreatedAtUtc) || row.SkippedThroughUtc.HasValue && !IsUtcMicrosecond(row.SkippedThroughUtc.Value) ||
                row.NextOccurrenceUtc.HasValue && !IsUtcMicrosecond(row.NextOccurrenceUtc.Value))
                throw new InvalidOperationException("Immutable occurrence instants must be exact UTC microseconds.");
            var rootEntry = ChangeTracker.Entries<ArtimationRunSchedule>().SingleOrDefault(value => value.Entity.Id == row.ScheduleId && value.Entity.TargetOrganizationId == row.TargetOrganizationId);
            var version = ChangeTracker.Entries<ArtimationRunScheduleVersion>().Where(value => value.Entity.Id == row.ScheduleVersionId &&
                value.State == EntityState.Unchanged).Select(value => value.Entity).SingleOrDefault();
            if (rootEntry is null || !IsOccurrenceCursorAdvance(rootEntry) || version is null || version.Fingerprint != row.ScheduleFingerprint ||
                version.TargetOrganizationId != row.TargetOrganizationId || version.ScheduleId != row.ScheduleId ||
                version.VersionNumber != rootEntry.Entity.CurrentVersionNumber || row.Fingerprint != ArtimationRunScheduleOccurrenceFingerprint.Compute(row) ||
                row.RequestedByUserId != version.RequestedByUserId || row.ActorOrganizationId != version.ActorOrganizationId ||
                row.AccessPath != version.AccessPath || row.Designation != version.Designation || row.AccessGrantId != version.AccessGrantId)
                throw new InvalidOperationException("The occurrence requires exact verified schedule and creator provenance.");
            var decision = ArtimationRunOccurrenceRules.Decide(Recurrence(version), row.EvaluationFromUtc, row.CreatedAtUtc);
            if (decision.ScheduledForUtc != row.ScheduledForUtc || decision.SkippedThroughUtc != row.SkippedThroughUtc ||
                decision.RangeDisposition != row.RangeDisposition || decision.NextOccurrenceUtc != row.NextOccurrenceUtc ||
                decision.SkipMisfire != (row.Outcome == "SkippedMisfire")) throw new InvalidOperationException("The occurrence range decision must match its sealed policy.");
            var receipts = ChangeTracker.Entries<ArtimationRunAdmission>().Where(value => value.State == EntityState.Added && value.Entity.Id == row.RunAdmissionId).Select(value => value.Entity).ToArray();
            if (row.Outcome == "Queued")
            {
                if (receipts.Length != 1) throw new InvalidOperationException("A queued occurrence requires its new atomic receipt.");
                var receipt = receipts[0];
                if (receipt.OperationKind != "Scheduled" || receipt.ParentJobId.HasValue || receipt.TargetOrganizationId != row.TargetOrganizationId ||
                    receipt.ScheduleId != row.ScheduleId || receipt.ScheduleVersionId != row.ScheduleVersionId || receipt.ScheduleFingerprint != row.ScheduleFingerprint ||
                    receipt.ScheduledForUtc != row.ScheduledForUtc || receipt.JobId != row.JobId || receipt.ExecutionBindingId != row.ExecutionBindingId ||
                    receipt.CreatedAtUtc != row.CreatedAtUtc || !IsUtcMicrosecond(receipt.CreatedAtUtc) || receipt.RequestedByUserId != row.RequestedByUserId || receipt.ActorOrganizationId != row.ActorOrganizationId ||
                    receipt.AccessPath != row.AccessPath || receipt.Designation != row.Designation || receipt.AccessGrantId != row.AccessGrantId ||
                    receipt.AssessmentId != version.AssessmentId || receipt.ArtifactDefinitionId != version.ArtifactDefinitionId ||
                    receipt.ArtifactDefinitionVersionId != version.ArtifactDefinitionVersionId || receipt.ArtimationDefinitionId != version.ArtimationDefinitionId ||
                    receipt.ArtimationVersionId != version.ArtimationVersionId || receipt.RecipeSourceType != version.RecipeSourceType ||
                    receipt.RecipeOwnerOrganizationId != version.RecipeOwnerOrganizationId || receipt.ConnectionId != version.ConnectionId ||
                    receipt.ConnectionVersionId != version.ConnectionVersionId ||
                    !ChangeTracker.Entries<ArtimationJob>().Any(value => value.State == EntityState.Added && value.Entity.Id == receipt.JobId && value.Entity.ExecutionBindingId == receipt.ExecutionBindingId && value.Entity.TargetOrganizationId == row.TargetOrganizationId) ||
                    !ChangeTracker.Entries<ArtimationExecutionBinding>().Any(value => value.State == EntityState.Added && value.Entity.Id == receipt.ExecutionBindingId && value.Entity.TargetOrganizationId == row.TargetOrganizationId &&
                        value.Entity.RequestedByUserId == row.RequestedByUserId && value.Entity.ActorOrganizationId == row.ActorOrganizationId &&
                        value.Entity.AccessPath == row.AccessPath && value.Entity.Designation == row.Designation && value.Entity.AccessGrantId == row.AccessGrantId &&
                        value.Entity.AssessmentId == version.AssessmentId && value.Entity.ArtifactDefinitionId == version.ArtifactDefinitionId &&
                        value.Entity.ArtifactDefinitionVersionId == version.ArtifactDefinitionVersionId && value.Entity.ArtifactDefinitionFingerprint == version.ArtifactFingerprint &&
                        value.Entity.ArtimationDefinitionId == version.ArtimationDefinitionId && value.Entity.ArtimationVersionId == version.ArtimationVersionId &&
                        value.Entity.RecipeSourceType == version.RecipeSourceType && value.Entity.RecipeOwnerOrganizationId == version.RecipeOwnerOrganizationId &&
                        value.Entity.RecipeFingerprint == version.RecipeFingerprint && value.Entity.ConnectionId == version.ConnectionId &&
                        value.Entity.ConnectionVersionId == version.ConnectionVersionId && value.Entity.ConnectionFingerprint == version.ConnectionFingerprint) ||
                    ChangeTracker.Entries<ArtimationAuditEvent>().Count(value => value.State == EntityState.Added && value.Entity.EventType == "artimation.run.admitted" &&
                        value.Entity.ExecutionBindingId == receipt.ExecutionBindingId && value.Entity.TargetOrganizationId == row.TargetOrganizationId &&
                        value.Entity.UserId == row.RequestedByUserId && value.Entity.ActorOrganizationId == row.ActorOrganizationId &&
                        value.Entity.AccessPath == row.AccessPath && value.Entity.Designation == row.Designation && value.Entity.AccessGrantId == row.AccessGrantId &&
                        value.Entity.AssessmentId == version.AssessmentId && value.Entity.ConnectionId == version.ConnectionId && value.Entity.ConnectionVersionId == version.ConnectionVersionId &&
                        value.Entity.ArtimationDefinitionId == version.ArtimationDefinitionId && value.Entity.ArtimationVersionId == version.ArtimationVersionId &&
                        value.Entity.OccurredAtUtc == row.CreatedAtUtc && value.Entity.OccurredAtUtc.Kind == DateTimeKind.Utc) != 1)
                    throw new InvalidOperationException("Occurrence, receipt, Binding, Job and run audit are one atomic write.");
            }
            else if (row.Outcome is not ("SkippedMisfire" or "SkippedOverlap") || row.RunAdmissionId.HasValue || row.JobId.HasValue || row.ExecutionBindingId.HasValue || receipts.Length != 0)
                throw new InvalidOperationException("A skipped occurrence cannot create an execution.");
        }
    }
    private static bool IsUtcMicrosecond(DateTime value) => value.Kind == DateTimeKind.Utc && value.Ticks % 10 == 0;
    private static ArtimationRunRecurrence Recurrence(ArtimationRunScheduleVersion value) => new(value.AnchorUtc, value.TimeZoneId,
        value.RecurrenceRule, value.EndsAtUtc, value.MisfirePolicy, value.MaximumCatchUpOccurrences, value.OverlapPolicy,
        value.MaximumConcurrentRuns, value.MisfireGraceSeconds);
}