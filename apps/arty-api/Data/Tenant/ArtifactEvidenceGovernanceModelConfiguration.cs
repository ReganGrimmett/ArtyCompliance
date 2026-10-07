using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public static class
    ArtifactEvidenceGovernanceModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<
            ArtifactEvidenceGovernanceSettings>(
            entity =>
            {
                entity.ToTable(
                    "artifact_evidence_governance_settings");

                entity.HasKey(x => x.Id);

                entity.Property(
                        x =>
                            x.RequireArtifactQaApproval)
                    .IsRequired();

                entity.Property(
                        x => x.HoldArtimationEvidenceForSecurityClearance)
                    .IsRequired();

                entity.Property(
                        x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                    x => x.UpdatedAtUtc);
            });

        modelBuilder.Entity<
            ArtifactEvidenceRetentionPolicy>(
            entity =>
            {
                entity.ToTable(
                    "artifact_evidence_retention_policies");

                entity.HasKey(
                    x => x.ArtifactVersionId);

                entity.Property(
                        x => x.LegalHold)
                    .IsRequired();

                entity.Property(
                        x => x.LegalHoldReason)
                    .HasMaxLength(4000);

                entity.Property(
                        x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                    x => new
                    {
                        x.AssessmentId,
                        x.ArtifactId
                    });

                entity.HasIndex(
                    x => x.RetainUntilUtc);

                entity.HasIndex(
                    x => x.LegalHold);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.AssessmentId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<Artifact>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ArtifactId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ArtifactVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.ArtifactVersionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            ArtifactEvidenceReuseLineage>(
            entity =>
            {
                entity.ToTable(
                    "artifact_evidence_reuse_lineage");

                entity.HasKey(x => x.Id);

                entity.Property(
                        x =>
                            x.SourceStorageObjectKeySnapshot)
                    .HasMaxLength(1000)
                    .IsRequired();

                entity.Property(
                        x => x.SourceSha256Snapshot)
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(
                        x => x.SourceFileNameSnapshot)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(
                        x => x.SourceContentTypeSnapshot)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(
                        x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        x => x.Designation)
                    .HasMaxLength(50);

                entity.HasIndex(
                        x => new
                        {
                            x.SourceArtifactVersionId,
                            x.TargetAssessmentArtifactRequirementId
                        })
                    .IsUnique();

                entity.HasIndex(
                        x => x.TargetArtifactVersionId)
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.TargetAssessmentId
                    });

                entity.HasIndex(
                    x => x.SourceArtifactVersionId);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.SourceAssessmentId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.TargetAssessmentId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<Artifact>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.SourceArtifactId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<Artifact>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.TargetArtifactId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ArtifactVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.SourceArtifactVersionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ArtifactVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.TargetArtifactVersionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<
                        AssessmentArtifactRequirement>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.TargetAssessmentArtifactRequirementId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
        modelBuilder.Entity<
            ArtifactEvidenceGovernanceAuditEvent>(
            entity =>
            {
                entity.ToTable(
                    "artifact_evidence_governance_audit_events");

                entity.HasKey(x => x.Id);

                entity.Property(
                        x => x.EventType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(
                        x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(
                        x => x.DetailsJson)
                    .HasColumnType("text")
                    .IsRequired();

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.OccurredAtUtc
                    });

                entity.HasIndex(
                    x => x.AssessmentId);

                entity.HasIndex(
                    x => x.ArtifactId);

                entity.HasIndex(
                    x => x.ArtifactVersionId);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.AssessmentId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<Artifact>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ArtifactId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ArtifactVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ArtifactVersionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }
}
