using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class ArtifactQuarantineModelConfiguration
{
    public static void ConfigureArtifactQuarantinePersistence(
        this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtifactMalwareScan>(
            entity =>
            {
                entity.ToTable(
                    "artifact_malware_scans");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Status)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.ReleaseGateRequired)
                    .IsRequired();

                entity.Property(x => x.ProviderScanId)
                    .HasMaxLength(1000);

                entity.Property(x => x.EngineName)
                    .HasMaxLength(200);

                entity.Property(x => x.EngineVersion)
                    .HasMaxLength(200);

                entity.Property(x => x.SignatureVersion)
                    .HasMaxLength(200);

                entity.Property(x => x.DetectionName)
                    .HasMaxLength(1000);

                entity.Property(x => x.ProviderResultCode)
                    .HasMaxLength(200);

                entity.Property(x => x.ErrorCode)
                    .HasMaxLength(200);

                entity.Property(x => x.ErrorMessage)
                    .HasMaxLength(4000);

                entity.Property(x => x.VerifiedStorageObjectKey)
                    .HasMaxLength(900);

                entity.Property(x => x.VerifiedSha256)
                    .HasMaxLength(64);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.ArtifactVersionId,
                            x.AttemptNumber
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.OrganizationId,
                        x.Status
                    });

                entity.HasIndex(x => x.AssessmentId);

                entity.HasIndex(x => x.ArtifactId);

                entity.HasIndex(x => x.ProviderScanId);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Artifact>()
                    .WithMany()
                    .HasForeignKey(x => x.ArtifactId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ArtifactVersion>()
                    .WithMany()
                    .HasForeignKey(x => x.ArtifactVersionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ArtifactStorageStateTransition>(
            entity =>
            {
                entity.ToTable(
                    "artifact_storage_state_transitions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.FromState)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.ToState)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.ReasonCode)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(x => x.MetadataJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.HasIndex(x => x.ArtifactVersionId);

                entity.HasIndex(x => x.ArtifactMalwareScanId);

                entity.HasIndex(
                    x => new
                    {
                        x.AssessmentId,
                        x.OccurredAtUtc
                    });

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Artifact>()
                    .WithMany()
                    .HasForeignKey(x => x.ArtifactId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ArtifactVersion>()
                    .WithMany()
                    .HasForeignKey(x => x.ArtifactVersionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ArtifactMalwareScan>()
                    .WithMany()
                    .HasForeignKey(x => x.ArtifactMalwareScanId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }
}
