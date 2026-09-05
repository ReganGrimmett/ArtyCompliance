using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class
    OrganizationArtifactApplicabilitySelectionModelConfiguration
{
    public static void
        ConfigureOrganizationArtifactApplicabilitySelectionPersistence(
            this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<
            OrganizationArtifactApplicabilitySelection>(
            entity =>
            {
                entity.ToTable(
                    "organization_artifact_applicability_selections");

                entity.HasKey(
                    x => x.Id);

                entity.Property(
                        x => x.DefinitionStableKeySnapshot)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(
                        x => x.DefinitionNameSnapshot)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(
                        x => x.SelectionModeSnapshot)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(
                        x => x.ValueStableKeySnapshot)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(
                        x => x.ValueNameSnapshot)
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
                        x =>
                            new
                            {
                                x.ArtifactId,
                                x.ArtifactApplicabilityDefinitionId,
                                x.ArtifactApplicabilityValueId
                            })
                    .IsUnique();

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.ArtifactApplicabilityDefinitionId,
                            x.ArtifactApplicabilityValueId,
                            x.ArtifactId
                        });

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.DefinitionStableKeySnapshot,
                            x.ValueStableKeySnapshot,
                            x.ArtifactId
                        });

                entity.HasOne<Artifact>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ArtifactId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ArtifactApplicabilityDefinition>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.ArtifactApplicabilityDefinitionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ArtifactApplicabilityValue>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.ArtifactApplicabilityValueId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }
}
