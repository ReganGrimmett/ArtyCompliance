using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Arty.Api.Data.Tenant;

internal static class ArtimationRunScheduleModelConfiguration
{
    internal static void ConfigureArtimationRunSchedulePersistence(this ModelBuilder builder)
    {
        builder.Entity<ArtimationRunSchedule>(entity =>
        {
            entity.ToTable("artimation_run_schedules", table =>
            {
                table.HasCheckConstraint("CK_artimation_run_schedules_status", "\"Status\" IN ('Active','Paused','Retired')");
                table.HasCheckConstraint("CK_artimation_run_schedules_version", "\"CurrentVersionNumber\" >= 1");
                table.HasCheckConstraint("CK_artimation_run_schedules_key", "\"Key\" ~ '^[a-z][a-z0-9._-]{0,127}$'");
            });
            entity.HasKey(value => value.Id); entity.Property(value => value.Id).ValueGeneratedNever();
            entity.HasAlternateKey(value => new { value.TargetOrganizationId, value.Id });
            entity.HasIndex(value => new { value.TargetOrganizationId, value.Key }).IsUnique();
            entity.HasIndex(value => new { value.TargetOrganizationId, value.Status });
            entity.Property(value => value.Key).HasMaxLength(128).IsRequired();
            entity.Property(value => value.Status).HasMaxLength(20).IsRequired();
            entity.Property(value => value.ConcurrencyToken).IsConcurrencyToken().ValueGeneratedNever();
            entity.Property(value => value.TargetOrganizationId).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
            entity.Property(value => value.Key).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
            entity.Property(value => value.CreatedAtUtc).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        });
        builder.Entity<ArtimationRunScheduleVersion>(entity =>
        {
            entity.ToTable("artimation_run_schedule_versions", table =>
            {
                table.HasCheckConstraint("CK_artimation_run_schedule_versions_number", "\"VersionNumber\" >= 1 AND \"SchemaVersion\" = 1");
                table.HasCheckConstraint("CK_artimation_run_schedule_versions_hashes",
                    "\"Fingerprint\" ~ '^[0-9a-f]{64}$' AND \"ArtifactFingerprint\" ~ '^[0-9a-f]{64}$' AND \"RecipeFingerprint\" ~ '^[0-9a-f]{64}$' AND \"ExecutablePlanFingerprint\" ~ '^[0-9a-f]{64}$' AND \"ConnectionFingerprint\" ~ '^[0-9a-f]{64}$' AND (\"RuntimeContextFingerprint\" IS NULL OR \"RuntimeContextFingerprint\" ~ '^[0-9a-f]{64}$')");
                table.HasCheckConstraint("CK_artimation_run_schedule_versions_end", "\"EndsAtUtc\" IS NULL OR \"EndsAtUtc\" > \"AnchorUtc\"");
                table.HasCheckConstraint("CK_artimation_run_schedule_versions_authorizer_scope",
                    "\"AuthorizerAssessmentId\" IS NULL OR (\"AssessmentId\" IS NOT NULL AND \"AuthorizerAssessmentId\" = \"AssessmentId\")");
                table.HasCheckConstraint("CK_artimation_run_schedule_versions_policy",
                    "\"MisfireGraceSeconds\" BETWEEN 0 AND 86400 AND \"MaximumCatchUpOccurrences\" BETWEEN 1 AND 100 AND \"MaximumConcurrentRuns\" BETWEEN 1 AND 8 AND ((\"MisfirePolicy\" IN ('SkipMissed','CoalesceLatest') AND \"MaximumCatchUpOccurrences\" = 1) OR \"MisfirePolicy\" = 'CatchUpBounded') AND ((\"OverlapPolicy\" = 'SkipWhileActive' AND \"MaximumConcurrentRuns\" = 1) OR \"OverlapPolicy\" = 'AllowBounded')");
            });
            entity.HasKey(value => value.Id); entity.Property(value => value.Id).ValueGeneratedNever();
            entity.HasAlternateKey(value => new { value.TargetOrganizationId, value.ScheduleId, value.Id });
            entity.HasIndex(value => new { value.ScheduleId, value.VersionNumber }).IsUnique();
            entity.HasOne(value => value.Schedule).WithMany().HasForeignKey(value => new { value.TargetOrganizationId, value.ScheduleId })
                .HasPrincipalKey(value => new { value.TargetOrganizationId, value.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtimationConnection>().WithMany().HasForeignKey(value => new { value.TargetOrganizationId, value.ConnectionId })
                .HasPrincipalKey(value => new { value.TargetOrganizationId, value.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtimationConnectionVersion>().WithMany().HasForeignKey(value => new { value.ConnectionVersionId, value.ConnectionId })
                .HasPrincipalKey(value => new { value.Id, value.ArtimationConnectionId }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtifactDefinitionVersion>().WithMany().HasForeignKey(value => new { value.ArtifactDefinitionVersionId, value.ArtifactDefinitionId })
                .HasPrincipalKey(value => new { value.Id, value.ArtifactDefinitionId }).OnDelete(DeleteBehavior.Restrict);
            // Recipe owner may be a distinct canonical tenant; its immutable IDs/hashes are verified under an owner fence, not a cross-database FK.
            entity.HasOne<Assessment>().WithMany().HasForeignKey(value => value.AssessmentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Assessment>().WithMany().HasForeignKey(value => value.AuthorizerAssessmentId).OnDelete(DeleteBehavior.Restrict);
            entity.Property(value => value.Name).HasMaxLength(250).IsRequired();
            foreach (var name in new[] { nameof(ArtimationRunScheduleVersion.Fingerprint), nameof(ArtimationRunScheduleVersion.ArtifactFingerprint),
                nameof(ArtimationRunScheduleVersion.RecipeFingerprint), nameof(ArtimationRunScheduleVersion.ExecutablePlanFingerprint),
                nameof(ArtimationRunScheduleVersion.ConnectionFingerprint), nameof(ArtimationRunScheduleVersion.RuntimeContextFingerprint) })
                entity.Property<string>(name).HasMaxLength(64).IsFixedLength();
            entity.Property(value => value.InitialVariablesJson).HasColumnType("jsonb").IsRequired();
            entity.Property(value => value.SchedulingLimitsJson).HasColumnType("jsonb");
            entity.Property(value => value.TimeZoneId).HasMaxLength(128).IsRequired();
            entity.Property(value => value.RecurrenceRule).HasMaxLength(256);
            entity.Property(value => value.RecipeSourceType).HasMaxLength(50).IsRequired();
            entity.Property(value => value.RunnerType).HasMaxLength(50).IsRequired();
            entity.Property(value => value.ServiceType).HasMaxLength(128).IsRequired();
            entity.Property(value => value.MisfirePolicy).HasMaxLength(30).IsRequired();
            entity.Property(value => value.OverlapPolicy).HasMaxLength(30).IsRequired();
            entity.Property(value => value.AccessPath).HasMaxLength(50).IsRequired();
            entity.Property(value => value.Designation).HasMaxLength(50);
            foreach (var property in entity.Metadata.GetProperties())
                if (!property.IsPrimaryKey()) property.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        });
        builder.Entity<ArtimationRunScheduleAudit>(entity =>
        {
            entity.ToTable("artimation_run_schedule_audit", table => table.HasCheckConstraint("CK_artimation_run_schedule_audit_event",
                "\"EventType\" IN ('Created','VersionPublished','Paused','Resumed','Retired') AND \"Fingerprint\" ~ '^[0-9a-f]{64}$'"));
            entity.HasKey(value => value.Id); entity.Property(value => value.Id).ValueGeneratedNever();
            entity.HasIndex(value => new { value.TargetOrganizationId, value.ScheduleId, value.OccurredAtUtc, value.Id });
            entity.HasOne(value => value.Schedule).WithMany().HasForeignKey(value => new { value.TargetOrganizationId, value.ScheduleId })
                .HasPrincipalKey(value => new { value.TargetOrganizationId, value.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtimationRunScheduleVersion>().WithMany().HasForeignKey(value => new { value.TargetOrganizationId, value.ScheduleId, value.ScheduleVersionId })
                .HasPrincipalKey(value => new { value.TargetOrganizationId, value.ScheduleId, value.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.Property(value => value.EventType).HasMaxLength(30).IsRequired();
            entity.Property(value => value.AccessPath).HasMaxLength(50).IsRequired();
            entity.Property(value => value.Designation).HasMaxLength(50);
            entity.Property(value => value.Fingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            foreach (var property in entity.Metadata.GetProperties())
                if (!property.IsPrimaryKey()) property.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        });
    }
}