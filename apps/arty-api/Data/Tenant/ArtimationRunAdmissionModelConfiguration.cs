using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Arty.Api.Data.Tenant;

internal static class ArtimationRunAdmissionModelConfiguration
{
    internal static void ConfigureArtimationRunAdmissionPersistence(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtimationConnection>().HasAlternateKey(value => new { value.TargetOrganizationId, value.Id });
        modelBuilder.Entity<ArtimationExecutionBinding>().HasAlternateKey(value => new { value.TargetOrganizationId, value.Id });
        modelBuilder.Entity<ArtimationJob>().HasAlternateKey(value => new { value.TargetOrganizationId, value.Id });
        modelBuilder.Entity<ArtimationJob>().HasAlternateKey(value => new { value.TargetOrganizationId, value.Id, value.ExecutionBindingId });
        modelBuilder.Entity<ArtimationRunAdmission>(entity =>
        {
            entity.ToTable("artimation_run_admissions", table =>
            {
                table.HasCheckConstraint("CK_artimation_run_admissions_request", "\"RequestSchemaVersion\" = 1 AND \"RequestFingerprint\" ~ '^[0-9a-f]{64}$'");
                table.HasCheckConstraint("CK_artimation_run_admissions_operation",
                    """((("OperationKind" IN ('Manual','Bulk') AND "ParentJobId" IS NULL) OR ("OperationKind" IN ('Retry','Rerun') AND "ParentJobId" IS NOT NULL AND "ParentJobId" <> "JobId")) AND "ScheduleId" IS NULL AND "ScheduleVersionId" IS NULL AND "ScheduleFingerprint" IS NULL AND "ScheduledForUtc" IS NULL) OR ("OperationKind" = 'Scheduled' AND "ParentJobId" IS NULL AND "ScheduleId" IS NOT NULL AND "ScheduleVersionId" IS NOT NULL AND "ScheduleFingerprint" IS NOT NULL AND "ScheduledForUtc" IS NOT NULL)""");
            });
            entity.HasKey(value => value.Id);
            entity.Property(value => value.Id).ValueGeneratedNever();
            entity.Property(value => value.IdempotencyKey).HasMaxLength(128).IsRequired();
            entity.Property(value => value.RequestFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(value => value.AccessPath).HasMaxLength(50).IsRequired();
            entity.Property(value => value.Designation).HasMaxLength(50);
            entity.Property(value => value.RecipeSourceType).HasMaxLength(50).IsRequired();
            entity.Property(value => value.OperationKind).HasMaxLength(20).IsRequired();
            entity.HasIndex(value => new { value.TargetOrganizationId, value.IdempotencyKey }).IsUnique();
            entity.HasIndex(value => value.JobId).IsUnique();
            entity.HasIndex(value => value.ExecutionBindingId).IsUnique();
            entity.HasIndex(value => new { value.TargetOrganizationId, value.ParentJobId });
            entity.HasOne<ArtimationConnection>().WithMany()
                .HasForeignKey(value => new { value.TargetOrganizationId, value.ConnectionId })
                .HasPrincipalKey(value => new { value.TargetOrganizationId, value.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtimationExecutionBinding>().WithMany()
                .HasForeignKey(value => new { value.TargetOrganizationId, value.ExecutionBindingId })
                .HasPrincipalKey(value => new { value.TargetOrganizationId, value.Id }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtimationJob>().WithMany()
                .HasForeignKey(value => new { value.TargetOrganizationId, value.JobId, value.ExecutionBindingId })
                .HasPrincipalKey(value => new { value.TargetOrganizationId, value.Id, value.ExecutionBindingId })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtimationJob>().WithMany()
                .HasForeignKey(value => new { value.TargetOrganizationId, value.ParentJobId })
                .HasPrincipalKey(value => new { value.TargetOrganizationId, value.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtifactDefinitionVersion>().WithMany()
                .HasForeignKey(value => new { value.ArtifactDefinitionVersionId, value.ArtifactDefinitionId })
                .HasPrincipalKey(value => new { value.Id, value.ArtifactDefinitionId }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtimationConnectionVersion>().WithMany()
                .HasForeignKey(value => new { value.ConnectionVersionId, value.ConnectionId })
                .HasPrincipalKey(value => new { value.Id, value.ArtimationConnectionId }).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Assessment>().WithMany().HasForeignKey(value => value.AssessmentId).OnDelete(DeleteBehavior.Restrict);
            foreach (var property in entity.Metadata.GetProperties())
                if (!property.IsPrimaryKey()) property.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        });
    }
}