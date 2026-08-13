using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class ArtifactDefinitionModelConfiguration
{
    public static void ConfigureArtifactDefinitionPersistence(
        this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtifactDefinition>(
            entity =>
            {
                entity.ToTable(
                    "artifact_definitions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Key)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(x => x.SourceType)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.Status)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(x => x.DraftDefinitionJson)
                    .HasColumnType("jsonb");

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.Key)
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.SourceType,
                        x.SourceOrganizationId
                    });

                entity.HasIndex(x => x.Status);

                entity.HasMany(x => x.Versions)
                    .WithOne(x => x.Definition)
                    .HasForeignKey(
                        x => x.ArtifactDefinitionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasMany(
                        x => x.AssessmentRequirements)
                    .WithOne(x => x.Definition)
                    .HasForeignKey(
                        x => x.ArtifactDefinitionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ArtifactDefinitionVersion>(
            entity =>
            {
                entity.ToTable(
                    "artifact_definition_versions");

                entity.HasKey(x => x.Id);

                entity.HasAlternateKey(
                    x => new
                    {
                        x.Id,
                        x.ArtifactDefinitionId
                    });

                entity.Property(x => x.VersionNumber)
                    .IsRequired();

                entity.Property(x => x.Name)
                    .HasMaxLength(250)
                    .IsRequired();

                entity.Property(x => x.Description)
                    .HasMaxLength(4000);

                entity.Property(x => x.ArtifactType)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(x => x.RequirementLevel)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(x => x.CollectionMethod)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(x => x.CollectionInstructions)
                    .HasMaxLength(12000);

                entity.Property(
                        x => x.ExpectedEvidenceMetadataJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.Fingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.PublishedAtUtc)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.ArtifactDefinitionId,
                            x.VersionNumber
                        })
                    .IsUnique();

                entity.HasIndex(
                        x => new
                        {
                            x.ArtifactDefinitionId,
                            x.Fingerprint
                        })
                    .IsUnique();

                entity.HasIndex(x => x.ArtifactType);

                entity.HasIndex(x => x.RequirementLevel);

                entity.HasIndex(x => x.CollectionMethod);

                entity.HasIndex(
                    x => x.CustomFieldSchemaRegistryId);

                entity.HasIndex(
                    x => x.ArtimationVersionId);

                entity.HasIndex(
                    x => new
                    {
                        x.EffectiveFromUtc,
                        x.EffectiveToUtc
                    });
            });

        modelBuilder.Entity<
            ArtifactDefinitionFrameworkMapping>(
            entity =>
            {
                entity.ToTable(
                    "artifact_definition_framework_mappings");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.MappingScope)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.ArtifactDefinitionVersionId,
                            x.FrameworkId,
                            x.FrameworkVersionId,
                            x.MappingScope,
                            x.LogicalNodeId
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => x.FrameworkVersionId);

                entity.HasIndex(
                    x => x.LogicalNodeId);

                entity.HasOne(x => x.Version)
                    .WithMany(
                        x => x.FrameworkMappings)
                    .HasForeignKey(
                        x =>
                            x.ArtifactDefinitionVersionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            ArtifactDefinitionRelationship>(
            entity =>
            {
                entity.ToTable(
                    "artifact_definition_relationships");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.RelationshipType)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.ArtifactDefinitionVersionId,
                            x.RelationshipType,
                            x.TargetId
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.RelationshipType,
                        x.TargetId
                    });

                entity.HasOne(x => x.Version)
                    .WithMany(
                        x => x.Relationships)
                    .HasForeignKey(
                        x =>
                            x.ArtifactDefinitionVersionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            AssessmentArtifactRequirement>(
            entity =>
            {
                entity.ToTable(
                    "assessment_artifact_requirements");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.DefinitionKey)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(x => x.Name)
                    .HasMaxLength(250)
                    .IsRequired();

                entity.Property(x => x.ArtifactType)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(x => x.RequirementLevel)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(x => x.CollectionMethod)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(x => x.CollectionInstructions)
                    .HasMaxLength(12000);

                entity.Property(
                        x => x.ExpectedEvidenceMetadataJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.Status)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.ArtifactDefinitionId
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => x.ArtifactDefinitionVersionId);

                entity.HasIndex(x => x.ArtifactId);

                entity.HasIndex(x => x.Status);

                entity.HasOne(x => x.Assessment)
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                /*
                 * Composite FK guarantees the selected
                 * version belongs to the selected definition.
                 */
                entity.HasOne(x => x.DefinitionVersion)
                    .WithMany(
                        x => x.AssessmentRequirements)
                    .HasForeignKey(
                        x => new
                        {
                            x.ArtifactDefinitionVersionId,
                            x.ArtifactDefinitionId
                        })
                    .HasPrincipalKey(
                        x => new
                        {
                            x.Id,
                            x.ArtifactDefinitionId
                        })
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.Artifact)
                    .WithMany()
                    .HasForeignKey(x => x.ArtifactId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }
}