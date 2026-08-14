using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class ArtifactRelationshipModelConfiguration
{
    public static void ConfigureArtifactRelationshipPersistence(
        this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtifactDefinitionRelationship>(
            entity =>
            {
                entity.Property(x => x.ReferenceMode)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.HasIndex(
                    x => new
                    {
                        x.ArtifactDefinitionVersionId,
                        x.RelationshipType,
                        x.TargetId,
                        x.ReferenceMode,
                        x.TargetVersionId,
                        x.LogicalNodeId
                    })
                    .IsUnique();

                entity.HasIndex(x => x.LogicalNodeId);

                entity.HasIndex(x => x.TargetVersionId);
            });

        modelBuilder.Entity<AssessmentArtifactRelationship>(
            entity =>
            {
                entity.ToTable(
                    "assessment_artifact_relationships");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.RelationshipType)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.ReferenceMode)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(x => x.ResolvedAtUtc)
                    .IsRequired();

                entity.Property(x => x.CreatedAtUtc)
                    .IsRequired();

                entity.HasIndex(
                    x => new
                    {
                        x.AssessmentArtifactRequirementId,
                        x.SourceDefinitionRelationshipId
                    })
                    .IsUnique();

                entity.HasIndex(x => x.AssessmentId);

                entity.HasIndex(x => x.ArtifactDefinitionVersionId);

                entity.HasIndex(x => x.RelationshipType);

                entity.HasIndex(x => x.TargetId);

                entity.HasIndex(x => x.ResolvedTargetId);

                entity.HasIndex(x => x.LogicalNodeId);

                entity.HasOne(x => x.Requirement)
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.AssessmentArtifactRequirementId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ArtifactRelationshipReplacement>(
            entity =>
            {
                entity.ToTable(
                    "artifact_relationship_replacements");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.RelationshipType)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.Reason)
                    .HasMaxLength(2000);

                entity.Property(x => x.EffectiveFromUtc)
                    .IsRequired();

                entity.HasIndex(
                    x => new
                    {
                        x.RelationshipType,
                        x.ReplacedTargetId,
                        x.EffectiveFromUtc
                    })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.RelationshipType,
                        x.ReplacementTargetId
                    });
            });
    }
}