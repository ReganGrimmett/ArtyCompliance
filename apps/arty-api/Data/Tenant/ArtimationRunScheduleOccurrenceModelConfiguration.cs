using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Arty.Api.Data.Tenant;

internal static class ArtimationRunScheduleOccurrenceModelConfiguration
{
    internal static void ConfigureArtimationRunScheduleOccurrencePersistence(this ModelBuilder builder)
    {
        builder.Entity<ArtimationRunSchedule>(entity =>
        {
            entity.ToTable("artimation_run_schedules", table =>
            {
                table.HasCheckConstraint("CK_artimation_run_schedules_cursor_version", "\"CursorVersionNumber\" = \"CurrentVersionNumber\"");
                table.HasCheckConstraint("CK_artimation_run_schedules_uninitialized", "\"CursorInitialized\" OR (\"NextOccurrenceUtc\" IS NULL AND \"NextEvaluationAtUtc\" IS NULL)");
                table.HasCheckConstraint("CK_artimation_run_schedules_cursor_state", "(\"Status\" = 'Active' AND ((\"NextOccurrenceUtc\" IS NULL AND \"NextEvaluationAtUtc\" IS NULL) OR (\"NextOccurrenceUtc\" IS NOT NULL AND \"NextEvaluationAtUtc\" IS NOT NULL))) OR (\"Status\" IN ('Paused','Retired') AND \"NextEvaluationAtUtc\" IS NULL)");
            });
            entity.Property(value => value.CursorInitialized).HasDefaultValue(false);
            entity.HasIndex(value => new { value.TargetOrganizationId, value.Status, value.CursorInitialized, value.NextEvaluationAtUtc, value.NextOccurrenceUtc });
        });
        builder.Entity<ArtimationRunAdmission>(entity =>
        {
            entity.HasAlternateKey(value => new { value.TargetOrganizationId, value.Id, value.ExecutionBindingId, value.JobId });
            entity.Property(value => value.ScheduleFingerprint).HasMaxLength(64).IsFixedLength();
            entity.HasIndex(value => new { value.TargetOrganizationId, value.ScheduleId, value.ScheduleVersionId, value.ScheduledForUtc });
            entity.HasOne<ArtimationRunScheduleVersion>().WithMany()
                .HasForeignKey(value => new { value.TargetOrganizationId, value.ScheduleId, value.ScheduleVersionId })
                .HasPrincipalKey(value => new { value.TargetOrganizationId, value.ScheduleId, value.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.ToTable("artimation_run_admissions", table => table.HasCheckConstraint("CK_artimation_run_admissions_schedule_hash",
                "\"ScheduleFingerprint\" IS NULL OR \"ScheduleFingerprint\" ~ '^[0-9a-f]{64}$'"));
        });
        builder.Entity<ArtimationRunScheduleOccurrence>(entity =>
        {
            entity.ToTable("artimation_run_schedule_occurrences", table =>
            {
                table.HasCheckConstraint("CK_artimation_run_schedule_occurrences_hash", "\"Fingerprint\" ~ '^[0-9a-f]{64}$' AND \"ScheduleFingerprint\" ~ '^[0-9a-f]{64}$'");
                table.HasCheckConstraint("CK_artimation_run_schedule_occurrences_outcome", "(\"Outcome\" = 'Queued' AND \"RunAdmissionId\" IS NOT NULL AND \"ExecutionBindingId\" IS NOT NULL AND \"JobId\" IS NOT NULL) OR (\"Outcome\" IN ('SkippedMisfire','SkippedOverlap') AND \"RunAdmissionId\" IS NULL AND \"ExecutionBindingId\" IS NULL AND \"JobId\" IS NULL)");
                table.HasCheckConstraint("CK_artimation_run_schedule_occurrences_range", "(\"RangeDisposition\" = 'None' AND \"ScheduledForUtc\" = \"EvaluationFromUtc\" AND \"SkippedThroughUtc\" IS NULL AND \"Outcome\" <> 'SkippedMisfire') OR (\"RangeDisposition\" = 'Coalesced' AND \"ScheduledForUtc\" > \"EvaluationFromUtc\" AND \"SkippedThroughUtc\" IS NOT NULL AND \"SkippedThroughUtc\" >= \"EvaluationFromUtc\" AND \"SkippedThroughUtc\" < \"ScheduledForUtc\" AND \"Outcome\" <> 'SkippedMisfire') OR (\"RangeDisposition\" = 'Missed' AND \"ScheduledForUtc\" = \"EvaluationFromUtc\" AND \"SkippedThroughUtc\" IS NOT NULL AND \"SkippedThroughUtc\" >= \"EvaluationFromUtc\" AND \"Outcome\" = 'SkippedMisfire')");
                table.HasCheckConstraint("CK_artimation_run_schedule_occurrences_cursor", "\"ScheduledForUtc\" >= \"EvaluationFromUtc\" AND \"CreatedAtUtc\" >= \"ScheduledForUtc\" AND (\"NextOccurrenceUtc\" IS NULL OR \"NextOccurrenceUtc\" > GREATEST(\"ScheduledForUtc\", COALESCE(\"SkippedThroughUtc\", \"ScheduledForUtc\")))");
                table.HasCheckConstraint("CK_artimation_run_schedule_occurrences_tokens", "\"PreviousScheduleConcurrencyToken\" <> '00000000-0000-0000-0000-000000000000' AND \"ResultScheduleConcurrencyToken\" <> '00000000-0000-0000-0000-000000000000' AND \"PreviousScheduleConcurrencyToken\" <> \"ResultScheduleConcurrencyToken\"");
            });
            entity.HasKey(value => value.Id); entity.Property(value => value.Id).ValueGeneratedNever();
            entity.HasIndex(value => new { value.TargetOrganizationId, value.ScheduleVersionId, value.EvaluationFromUtc }).IsUnique();
            entity.HasIndex(value => new { value.TargetOrganizationId, value.ScheduleVersionId, value.ScheduledForUtc }).IsUnique();
            entity.HasIndex(value => value.RunAdmissionId).IsUnique();
            entity.HasIndex(value => new { value.TargetOrganizationId, value.ScheduleId, value.CreatedAtUtc, value.Id });
            entity.HasOne<ArtimationRunScheduleVersion>().WithMany()
                .HasForeignKey(value => new { value.TargetOrganizationId, value.ScheduleId, value.ScheduleVersionId })
                .HasPrincipalKey(value => new { value.TargetOrganizationId, value.ScheduleId, value.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtimationRunAdmission>().WithMany()
                .HasForeignKey(value => new { value.TargetOrganizationId, value.RunAdmissionId, value.ExecutionBindingId, value.JobId })
                .HasPrincipalKey(value => new { value.TargetOrganizationId, value.Id, value.ExecutionBindingId, value.JobId }).OnDelete(DeleteBehavior.Restrict);
            entity.Property(value => value.Fingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(value => value.ScheduleFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(value => value.RangeDisposition).HasMaxLength(20).IsRequired(); entity.Property(value => value.Outcome).HasMaxLength(30).IsRequired();
            entity.Property(value => value.AccessPath).HasMaxLength(50).IsRequired(); entity.Property(value => value.Designation).HasMaxLength(50);
            foreach (var property in entity.Metadata.GetProperties())
                if (!property.IsPrimaryKey()) property.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        });
    }
}