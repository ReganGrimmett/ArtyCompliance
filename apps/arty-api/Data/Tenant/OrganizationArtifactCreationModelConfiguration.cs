using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class
    OrganizationArtifactCreationModelConfiguration
{
    public static void
        ConfigureOrganizationArtifactCreationPersistence(
            this ModelBuilder modelBuilder)
    {
        ConfigureObjectiveMappings(
            modelBuilder);

        ConfigureArtifactConfiguration(
            modelBuilder);
    }

    private static void ConfigureObjectiveMappings(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<
            OrganizationArtifactObjectiveMapping>(
            entity =>
            {
                entity.ToTable(
                    "organization_artifact_objective_mappings");

                entity.HasKey(
                    x => x.Id);

                entity.Property(
                        x => x.ObjectiveCodeSnapshot)
                    .HasMaxLength(150)
                    .IsRequired();

                entity.Property(
                        x => x.ObjectiveTitleSnapshot)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(
                        x => x.ControlCodeSnapshot)
                    .HasMaxLength(150);

                entity.Property(
                        x => x.ControlTitleSnapshot)
                    .HasMaxLength(500);

                entity.Property(
                        x => x.DomainTitleSnapshot)
                    .HasMaxLength(500);

                entity.Property(
                        x => x.MappingRationale)
                    .HasMaxLength(4000);

                entity.Property(
                        x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        x => x.Designation)
                    .HasMaxLength(100);

                entity.HasIndex(
                    x => x.TargetOrganizationId);

                entity.HasIndex(
                    x => x.ArtifactId);

                entity.HasIndex(
                    x => x.FrameworkId);

                entity.HasIndex(
                    x => x.FrameworkVersionId);

                entity.HasIndex(
                    x => x.FrameworkNodeId);

                entity.HasIndex(
                    x => x.LogicalNodeId);

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.ArtifactId,
                                x.FrameworkVersionId,
                                x.LogicalNodeId
                            })
                    .IsUnique();

                entity.HasOne<Artifact>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ArtifactId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<FrameworkDefinition>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.FrameworkId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<FrameworkVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.FrameworkVersionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<FrameworkNode>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.FrameworkNodeId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }

    private static void ConfigureArtifactConfiguration(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<
            OrganizationArtifactConfiguration>(
            entity =>
            {
                entity.ToTable(
                    "organization_artifact_configurations",
                    table =>
                    {
                        table.HasCheckConstraint(
                            "CK_organization_artifact_configuration_collection_rich_text_schema",
                            "\"CollectionInstructionsSchemaVersion\" IS NULL OR \"CollectionInstructionsSchemaVersion\" > 0");

                        table.HasCheckConstraint(
                            "CK_organization_artifact_configuration_reviewer_rich_text_schema",
                            "\"ReviewerGuidanceSchemaVersion\" IS NULL OR \"ReviewerGuidanceSchemaVersion\" > 0");
                    });

                entity.HasKey(
                    x => x.ArtifactId);

                entity.Property(
                        x => x.ExpectedFileNamePattern)
                    .HasMaxLength(500);

                entity.Property(
                        x => x.ExpectedFileExtensionsJson)
                    .HasColumnType("jsonb")
                    .HasDefaultValue("[]")
                    .IsRequired();

                entity.Property(
                        x => x.CollectionInstructions)
                    .HasMaxLength(12000);

                entity.Property(
                        x => x.ReviewerGuidance)
                    .HasMaxLength(12000);
                entity.Property(
                        x =>
                            x.CollectionInstructionsJson)
                    .HasColumnType(
                        "text");

                entity.Property(
                        x =>
                            x.ReviewerGuidanceJson)
                    .HasColumnType(
                        "text");

                entity.Property(
                        x => x.ScheduleExpression)
                    .HasMaxLength(500);

                entity.Property(
                        x => x.AutomationConfigurationJson)
                    .HasColumnType("jsonb")
                    .HasDefaultValue("{}")
                    .IsRequired();

                entity.Property(
                        x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        x => x.Designation)
                    .HasMaxLength(100);

                entity.Property(
                        x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                    x => x.TargetOrganizationId);

                entity.HasIndex(
                    x => x.ArtimationDefinitionId);

                entity.HasIndex(
                    x => x.ArtimationVersionId);

                entity.HasIndex(
                    x => x.IntegrationConnectionId);

                entity.HasOne<Artifact>()
                    .WithOne()
                    .HasForeignKey<
                        OrganizationArtifactConfiguration>(
                            x => x.ArtifactId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ArtimationDefinition>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ArtimationDefinitionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ArtimationVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ArtimationVersionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }
}
