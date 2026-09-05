using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class
    ArtifactApplicabilityConfigurationModelConfiguration
{
    public static void
        ConfigureArtifactApplicabilityConfigurationPersistence(
            this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtifactApplicabilityDefinition>(
            entity =>
            {
                entity.ToTable(
                    "artifact_applicability_definitions");

                entity.HasKey(
                    x => x.Id);

                entity.Property(
                        x => x.StableKey)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(
                        x => x.Name)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(
                        x => x.Description)
                    .HasMaxLength(2000);

                entity.Property(
                        x => x.SelectionMode)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(
                        x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.StableKey
                            })
                    .IsUnique();

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.IsArchived,
                            x.IsActive,
                            x.DisplayOrder
                        });
            });

        modelBuilder.Entity<ArtifactApplicabilityValue>(
            entity =>
            {
                entity.ToTable(
                    "artifact_applicability_values");

                entity.HasKey(
                    x => x.Id);

                entity.Property(
                        x => x.StableKey)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(
                        x => x.Name)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(
                        x => x.Description)
                    .HasMaxLength(2000);

                entity.Property(
                        x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.ArtifactApplicabilityDefinitionId,
                                x.StableKey
                            })
                    .IsUnique();

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.ArtifactApplicabilityDefinitionId,
                            x.IsArchived,
                            x.IsActive,
                            x.DisplayOrder
                        });

                entity.HasOne<ArtifactApplicabilityDefinition>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.ArtifactApplicabilityDefinitionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            ArtifactApplicabilityConfigurationAuditEvent>(
            entity =>
            {
                entity.ToTable(
                    "artifact_applicability_configuration_audit_events");

                entity.HasKey(
                    x => x.Id);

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
                        x => x.MetadataJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.TargetOrganizationId,
                            x.OccurredAtUtc
                        });

                entity.HasIndex(
                    x =>
                        new
                        {
                            x.ArtifactApplicabilityDefinitionId,
                            x.OccurredAtUtc
                        });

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