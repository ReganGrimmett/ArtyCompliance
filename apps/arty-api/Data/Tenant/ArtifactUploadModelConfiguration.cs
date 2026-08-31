using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class ArtifactUploadModelConfiguration
{
    public static void ConfigureArtifactUploadPersistence(
        this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtifactVersion>(
            entity =>
            {
                entity.Property(x => x.StorageState)
                    .HasMaxLength(30)
                    .HasDefaultValue("Released")
                    .IsRequired();

                entity.HasIndex(x => x.StorageState);
            });

        modelBuilder.Entity<ArtifactUploadSession>(
            entity =>
            {
                entity.ToTable(
                    "artifact_upload_sessions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Status)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.OriginalFileName)
                    .HasMaxLength(255)
                    .IsRequired();

                entity.Property(x => x.NormalizedExtension)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(x => x.ContentType)
                    .HasMaxLength(255)
                    .IsRequired();

                entity.Property(x => x.ExpectedSha256)
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(x => x.StorageObjectKey)
                    .HasMaxLength(900)
                    .IsRequired();

                entity.Property(x => x.ProviderSessionId)
                    .HasMaxLength(1000);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(x => x.OperationId)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.StorageObjectKey)
                    .IsUnique();

                /*
                 * Stable logical upload identity.
                 *
                 * AssessmentId is deliberately excluded because
                 * Organization Library ingestion has a null
                 * AssessmentId. Database uniqueness must not rely
                 * on provider-specific null semantics.
                 */
                entity.HasIndex(
                        x => new
                        {
                            x.OrganizationId,
                            x.ArtifactId,
                            x.OperationId
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.OrganizationId,
                        x.Status,
                        x.ExpiresAtUtc
                    });

                entity.HasIndex(
                    x => new
                    {
                        x.OrganizationId,
                        x.BatchId,
                        x.Status
                    });

                entity.HasIndex(
                    x => new
                    {
                        x.AssessmentId,
                        x.ArtifactId,
                        x.CreatedAtUtc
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
            });

        modelBuilder.Entity<ArtifactUploadPart>(
            entity =>
            {
                entity.ToTable(
                    "artifact_upload_parts");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Sha256)
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(x => x.ProviderETag)
                    .HasMaxLength(1000)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.ArtifactUploadSessionId,
                            x.PartNumber
                        })
                    .IsUnique();

                entity.HasOne(x => x.Session)
                    .WithMany(x => x.Parts)
                    .HasForeignKey(
                        x =>
                            x.ArtifactUploadSessionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }
}