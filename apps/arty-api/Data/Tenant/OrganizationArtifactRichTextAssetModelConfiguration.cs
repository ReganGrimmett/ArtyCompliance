using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class
    OrganizationArtifactRichTextAssetModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<
            OrganizationArtifactRichTextAsset>(
            entity =>
            {
                entity.ToTable(
                    "organization_artifact_rich_text_assets",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_org_artifact_rich_text_asset_bytes",
                            "\"ExpectedBytes\" > 0");

                        table.HasCheckConstraint(
                            "CK_org_artifact_rich_text_asset_parts",
                            "\"PartSizeBytes\" > 0 AND \"PartCount\" > 0");

                        table.HasCheckConstraint(
                            "CK_org_artifact_rich_text_asset_preview",
                            "(\"PreviewBytes\" IS NULL OR \"PreviewBytes\" > 0) AND " +
                            "(\"PreviewWidth\" IS NULL OR \"PreviewWidth\" > 0) AND " +
                            "(\"PreviewHeight\" IS NULL OR \"PreviewHeight\" > 0)");
                    });

                entity.HasKey(
                    x => x.Id);

                entity.Property(x => x.Status)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(
                        x => x.SecurityState)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(
                        x => x.OriginalFileName)
                    .HasMaxLength(255)
                    .IsRequired();

                entity.Property(
                        x => x.NormalizedExtension)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(
                        x => x.ContentType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(
                        x => x.ExpectedSha256)
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(
                        x => x.StorageObjectKey)
                    .HasMaxLength(900)
                    .IsRequired();

                entity.Property(
                        x => x.ObjectVersion)
                    .HasMaxLength(1000);

                entity.Property(
                        x => x.ProviderSessionId)
                    .HasMaxLength(1000);

                entity.Property(
                        x => x.ScanStatus)
                    .HasMaxLength(30);

                entity.Property(
                        x => x.ProviderScanId)
                    .HasMaxLength(1000);

                entity.Property(
                        x => x.EngineName)
                    .HasMaxLength(250);

                entity.Property(
                        x => x.EngineVersion)
                    .HasMaxLength(250);

                entity.Property(
                        x => x.SignatureVersion)
                    .HasMaxLength(250);

                entity.Property(
                        x => x.DetectionName)
                    .HasMaxLength(500);

                entity.Property(
                        x => x.ScanErrorCode)
                    .HasMaxLength(250);

                entity.Property(
                        x => x.ScanErrorMessage)
                    .HasMaxLength(2000);

                entity.Property(
                        x => x.VerifiedStorageObjectKey)
                    .HasMaxLength(900);

                entity.Property(
                        x => x.VerifiedSha256)
                    .HasMaxLength(64);

                entity.Property(
                        x => x.PreviewStatus)
                    .HasMaxLength(30);

                entity.Property(
                        x => x.PreviewStorageObjectKey)
                    .HasMaxLength(900);

                entity.Property(
                        x => x.PreviewObjectVersion)
                    .HasMaxLength(1000);

                entity.Property(
                        x => x.PreviewContentType)
                    .HasMaxLength(100);

                entity.Property(
                        x => x.PreviewSha256)
                    .HasMaxLength(64);

                entity.Property(
                        x => x.PreviewErrorCode)
                    .HasMaxLength(250);

                entity.Property(
                        x => x.PreviewErrorMessage)
                    .HasMaxLength(2000);

                entity.Property(
                        x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(
                        x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            x.StorageObjectKey)
                    .IsUnique();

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
                        x.ArtifactId,
                        x.SecurityState
                    });

                entity.HasIndex(
                    x => new
                    {
                        x.OrganizationId,
                        x.Status,
                        x.ExpiresAtUtc
                    });

                entity.HasOne(
                        x => x.Artifact)
                    .WithMany()
                    .HasForeignKey(
                        x => x.ArtifactId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            OrganizationArtifactRichTextAssetPart>(
            entity =>
            {
                entity.ToTable(
                    "organization_artifact_rich_text_asset_parts");

                entity.HasKey(
                    x => x.Id);

                entity.Property(
                        x => x.Sha256)
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(
                        x => x.ProviderETag)
                    .HasMaxLength(1000)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.OrganizationArtifactRichTextAssetId,
                            x.PartNumber
                        })
                    .IsUnique();

                entity.HasOne(
                        x => x.Asset)
                    .WithMany(
                        x => x.Parts)
                    .HasForeignKey(
                        x =>
                            x.OrganizationArtifactRichTextAssetId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }
}
