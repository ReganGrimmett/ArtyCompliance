using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class ArtimationReferenceImageModelConfiguration
{
    public static void ConfigureArtimationReferenceImages(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtimationReferenceImageAsset>(entity =>
        {
            entity.ToTable("artimation_reference_images", table =>
            {
                table.HasCheckConstraint("CK_artimation_reference_image_state", "\"State\" IN ('Created','Uploading','Completing','Ready','Aborted')");
                table.HasCheckConstraint("CK_artimation_reference_image_bounds",
                    "\"CaptureOrdinal\" BETWEEN 1 AND 200 AND \"Bytes\" BETWEEN 45 AND 4194304 AND \"Width\" BETWEEN 1 AND 3840 AND \"Height\" BETWEEN 1 AND 2160");
                table.HasCheckConstraint("CK_artimation_reference_image_deadline",
                    "\"ExpiresAtUtc\" > \"CreatedAtUtc\" AND \"ExpiresAtUtc\" <= \"CreatedAtUtc\" + interval '15 minutes'");
                table.HasCheckConstraint("CK_artimation_reference_image_ready",
                    "(\"State\" = 'Ready' AND \"CompletedAtUtc\" IS NOT NULL AND \"ProviderSessionId\" IS NOT NULL AND \"ProviderETag\" IS NOT NULL AND \"CompletedAtUtc\" >= \"CreatedAtUtc\" AND \"CompletedAtUtc\" <= \"ExpiresAtUtc\") OR " +
                    "(\"State\" <> 'Ready' AND \"CompletedAtUtc\" IS NULL)");
            });
            entity.HasKey(value => value.Id);
            entity.Property(value => value.State).HasMaxLength(20).IsRequired();
            entity.Property(value => value.NodeId).HasMaxLength(128).IsRequired();
            entity.Property(value => value.VersionJson).HasColumnType("jsonb").IsRequired();
            entity.Property(value => value.VersionFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(value => value.Sha256).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(value => value.StorageBindingFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(value => value.StorageObjectKey).HasMaxLength(512).IsRequired();
            entity.Property(value => value.ProviderSessionId).HasMaxLength(2048);
            entity.Property(value => value.ProviderETag).HasMaxLength(1024);
            entity.Property(value => value.ObjectVersion).HasMaxLength(1024);
            entity.Property(value => value.ConcurrencyToken).IsConcurrencyToken();
            entity.HasIndex(value => new { value.OwnerOrganizationId, value.RecipeDefinitionId, value.RequestId }).IsUnique();
            entity.HasIndex(value => new { value.RecipeDefinitionId, value.CreatedAtUtc });
            entity.HasIndex(value => value.StorageObjectKey).IsUnique();
            entity.HasIndex(value => new { value.RecordingSessionId, value.CaptureOrdinal }).IsUnique();
            entity.HasOne<ArtimationDefinition>().WithMany().HasForeignKey(value => value.RecipeDefinitionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtimationRecordingSession>().WithMany().HasForeignKey(value => value.RecordingSessionId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ArtimationRecipeReferenceImageBinding>(entity =>
        {
            entity.ToTable("artimation_recipe_reference_image_bindings");
            entity.HasKey(value => value.Id);
            entity.Property(value => value.NodeId).HasMaxLength(128).IsRequired();
            entity.Property(value => value.ImageFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.HasIndex(value => new { value.RecipeVersionId, value.NodeId }).IsUnique();
            entity.HasOne<ArtimationVersion>().WithMany().HasForeignKey(value => value.RecipeVersionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtimationReferenceImageAsset>().WithMany().HasForeignKey(value => value.ImageVersionId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}