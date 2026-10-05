using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class ArtimationRecordingModelConfiguration
{
    public static void ConfigureArtimationRecordingPersistence(this ModelBuilder modelBuilder)
    {
        modelBuilder.ConfigureLiveRecording();
        modelBuilder.Entity<ArtimationDefinition>().Property<Guid>("RecordingFenceToken")
            .HasDefaultValue(Guid.Empty).IsConcurrencyToken();
        modelBuilder.Entity<ArtimationRecordingSession>(entity =>
        {
            entity.ToTable("artimation_recording_sessions", table =>
            {
                table.HasCheckConstraint("CK_artimation_recording_state",
                    "\"State\" IN ('Recording','Completed','Cancelled')");
                table.HasCheckConstraint("CK_artimation_recording_deadline",
                    "\"ExpiresAtUtc\" > \"CreatedAtUtc\" AND \"ExpiresAtUtc\" <= \"CreatedAtUtc\" + interval '15 minutes'");
                table.HasCheckConstraint("CK_artimation_recording_completion",
                    "(\"State\" = 'Completed' AND \"CompiledRecipeJson\" IS NOT NULL) OR " +
                    "(\"State\" <> 'Completed' AND \"CompiledRecipeJson\" IS NULL)");
            });
            entity.HasKey(value => value.Id);
            entity.Property(value => value.State).HasMaxLength(20).IsRequired();
            entity.Property(value => value.LiveRequested).HasDefaultValue(false);
            entity.Property(value => value.ContextJson).HasColumnType("jsonb").IsRequired();
            entity.Property(value => value.SnapshotJson).HasColumnType("jsonb").IsRequired();
            entity.Property(value => value.CompiledRecipeJson).HasColumnType("jsonb");
            entity.Property(value => value.ContextFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(value => value.SnapshotFingerprint).HasMaxLength(64).IsFixedLength().IsRequired();
            entity.Property(value => value.ConcurrencyToken).IsConcurrencyToken().IsRequired();
            entity.HasIndex(value => new { value.OwnerOrganizationId, value.ActorUserId, value.CreatedAtUtc });
            entity.HasIndex(value => new { value.RecipeDefinitionId, value.State });
            entity.HasIndex(value => new { value.RecipeDefinitionId, value.ActorUserId }).IsUnique()
                .HasFilter("\"State\" = 'Recording'");
            entity.HasOne<ArtimationDefinition>().WithMany().HasForeignKey(value => value.RecipeDefinitionId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtimationConnection>().WithMany().HasForeignKey(value => value.ConnectionId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtimationConnectionVersion>().WithMany().HasForeignKey(value => value.ConnectionVersionId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}