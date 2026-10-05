using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class ArtimationEvidenceModelConfiguration
{
    public static void
        ConfigureArtimationEvidencePersistence(
            this ModelBuilder modelBuilder)
    {
        modelBuilder
            .Entity<ArtimationEvidenceMaterialization>(
                entity =>
                {
                    entity.ToTable(
                        "artimation_evidence_materializations", table => table.HasCheckConstraint(
                            "CK_artimation_evidence_scope",
                            "(\"AssessmentId\" IS NOT NULL AND \"AssessmentArtifactRequirementId\" IS NOT NULL) OR (\"AssessmentId\" IS NULL AND \"AssessmentArtifactRequirementId\" IS NULL AND \"OriginArtifactId\" IS NOT NULL)"));
                    entity.HasIndex(x => new { x.OriginArtifactId, x.CollectionVersionNumber }).IsUnique();
                    entity.HasOne<Artifact>().WithMany().HasForeignKey(x => x.OriginArtifactId).OnDelete(DeleteBehavior.Restrict);

                    entity.HasKey(x => x.Id);

                    entity.Property(
                            x => x.JobIdempotencyKey)
                        .HasMaxLength(128)
                        .IsRequired();

                    entity.Property(x => x.AccessPath)
                        .HasMaxLength(50)
                        .IsRequired();

                    entity.Property(x => x.Designation)
                        .HasMaxLength(50);

                    entity.Property(
                            x =>
                                x.ArtifactDefinitionFingerprint)
                        .HasMaxLength(64)
                        .IsFixedLength()
                        .IsRequired();

                    entity.Property(
                            x =>
                                x.ArtifactMappingFingerprint)
                        .HasMaxLength(64)
                        .IsFixedLength()
                        .IsRequired();

                    entity.Property(
                            x => x.RecipeFingerprint)
                        .HasMaxLength(64)
                        .IsFixedLength()
                        .IsRequired();

                    entity.Property(x => x.RecipeSourceType)
                        .HasMaxLength(30)
                        .IsRequired();

                    entity.Property(
                            x => x.ConnectionFingerprint)
                        .HasMaxLength(64)
                        .IsFixedLength()
                        .IsRequired();

                    entity.Property(
                            x =>
                                x.DestinationProfileFingerprint)
                        .HasMaxLength(64)
                        .IsFixedLength()
                        .IsRequired();

                    entity.Property(x => x.CloudEnvironment)
                        .HasMaxLength(50)
                        .IsRequired();

                    entity.Property(x => x.RunnerType)
                        .HasMaxLength(30)
                        .IsRequired();

                    entity.Property(
                            x =>
                                x.RunnerApplicationVersion)
                        .HasMaxLength(128)
                        .IsRequired();

                    entity.Property(
                            x => x.RunnerBuildSha256)
                        .HasMaxLength(64)
                        .IsFixedLength()
                        .IsRequired();

                    entity.Property(
                            x =>
                                x.OutputManifestFingerprint)
                        .HasMaxLength(64)
                        .IsFixedLength()
                        .IsRequired();

                    entity.Property(x => x.State)
                        .HasMaxLength(30)
                        .IsRequired();

                    entity.Property(x => x.ConcurrencyToken)
                        .IsConcurrencyToken()
                        .IsRequired();

                    entity.HasIndex(x => x.JobId)
                        .IsUnique();

                    entity.HasIndex(x => x.AttemptId)
                        .IsUnique();

                    entity.HasIndex(x => x.ExecutionId)
                        .IsUnique();

                    entity.HasIndex(
                            x =>
                                x.ExecutionBindingId)
                        .IsUnique();

                    entity.HasIndex(
                        x =>
                            new
                            {
                                x.AssessmentArtifactRequirementId,
                                x.CollectionVersionNumber
                            })
                        .IsUnique();

                    entity.HasIndex(
                        x =>
                            new
                            {
                                x.TargetOrganizationId,
                                x.AssessmentId
                            });

                    entity.HasIndex(
                        x =>
                            new
                            {
                                x.State,
                                x.CreatedAtUtc
                            });

                    entity.HasOne(x => x.Job)
                        .WithMany()
                        .HasForeignKey(x => x.JobId)
                        .OnDelete(DeleteBehavior.Restrict);

                    entity.HasOne(x => x.Attempt)
                        .WithMany()
                        .HasForeignKey(x => x.AttemptId)
                        .OnDelete(DeleteBehavior.Restrict);

                    entity.HasOne(x => x.ExecutionBinding)
                        .WithMany()
                        .HasForeignKey(
                            x => x.ExecutionBindingId)
                        .OnDelete(DeleteBehavior.Restrict);

                    entity.HasOne(
                            x =>
                                x.AssessmentArtifactRequirement)
                        .WithMany()
                        .HasForeignKey(
                            x =>
                                x.AssessmentArtifactRequirementId)
                        .OnDelete(DeleteBehavior.Restrict);

                    entity.HasMany(x => x.Outputs)
                        .WithOne(x => x.Materialization)
                        .HasForeignKey(
                            x => x.MaterializationId)
                        .OnDelete(DeleteBehavior.Restrict);

                    entity.HasMany(
                            x => x.MappingSnapshots)
                        .WithOne(x => x.Materialization)
                        .HasForeignKey(
                            x => x.MaterializationId)
                        .OnDelete(DeleteBehavior.Restrict);
                });

        modelBuilder.Entity<ArtimationEvidenceOutput>(
            entity =>
            {
                entity.ToTable(
                    "artimation_evidence_outputs");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.OutputKey)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(x => x.Kind)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.FileName)
                    .HasMaxLength(255)
                    .IsRequired();

                entity.Property(x => x.ContentType)
                    .HasMaxLength(255)
                    .IsRequired();

                entity.Property(x => x.ExpectedSha256)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.SourceMetadataJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.MaterializationId,
                                x.OutputKey
                            })
                    .IsUnique();

                entity.HasIndex(
                        x =>
                            new
                            {
                                x.MaterializationId,
                                x.FileName
                            })
                    .IsUnique();

                entity.HasIndex(x => x.UploadSessionId);

                entity.HasIndex(x => x.ArtifactVersionId)
                    .IsUnique();

                entity.HasIndex(x => x.ArtifactId);

                entity.HasOne(x => x.Artifact)
                    .WithMany()
                    .HasForeignKey(x => x.ArtifactId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.UploadSession)
                    .WithMany()
                    .HasForeignKey(
                        x => x.UploadSessionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.ArtifactVersion)
                    .WithMany()
                    .HasForeignKey(
                        x => x.ArtifactVersionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder
            .Entity<ArtimationEvidenceMappingSnapshot>(
                entity =>
                {
                    entity.ToTable(
                        "artimation_evidence_mapping_snapshots");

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
                            x =>
                                new
                                {
                                    x.MaterializationId,
                                    x.AssessmentFrameworkNodeId
                                })
                        .IsUnique();

                    entity.HasIndex(
                        x =>
                            x.SourceRequirementControlBindingId);

                    entity.HasOne<
                            AssessmentArtifactRequirementControlBinding>()
                        .WithMany()
                        .HasForeignKey(
                            x =>
                                x.SourceRequirementControlBindingId)
                        .OnDelete(DeleteBehavior.Restrict);
                });
    }
}