using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public static class
    ArtifactApplicabilityMaterializationModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<
            AssessmentArtifactRequirementControlBinding>(
            entity =>
            {
                entity.ToTable(
                    "assessment_artifact_requirement_control_bindings");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.NodeKeySnapshot)
                    .HasMaxLength(150)
                    .IsRequired();

                entity.Property(x => x.CodeSnapshot)
                    .HasMaxLength(150)
                    .IsRequired();

                entity.Property(x => x.TitleSnapshot)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentArtifactRequirementId,
                            x.AssessmentFrameworkNodeId,
                            x.ArtifactDefinitionVersionId
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.AssessmentId,
                        x.LogicalNodeIdSnapshot
                    });

                entity.HasIndex(
                    x => x.ArtifactDefinitionVersionId);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<
                        AssessmentArtifactRequirement>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.AssessmentArtifactRequirementId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<
                        AssessmentFrameworkNode>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.AssessmentFrameworkNodeId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<
                        ArtifactDefinitionVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.ArtifactDefinitionVersionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }
}
