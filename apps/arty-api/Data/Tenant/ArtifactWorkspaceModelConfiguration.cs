using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class ArtifactWorkspaceModelConfiguration
{
    public static void ConfigureArtifactWorkspacePersistence(
        this ModelBuilder modelBuilder)
    {
        ConfigureArtifact(
            modelBuilder);

        ConfigureArtifactVersion(
            modelBuilder);

        ConfigureFiles(
            modelBuilder);

        ConfigureAssessmentAssociations(
            modelBuilder);

        ConfigureEvidenceRequests(
            modelBuilder);

        ConfigureReviews(
            modelBuilder);

        ConfigureCollections(
            modelBuilder);

        ConfigurePackages(
            modelBuilder);
    }

    private static void ConfigureArtifact(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Artifact>(
            entity =>
            {
                entity.Property(x => x.OwnershipKind)
                    .HasMaxLength(30)
                    .HasDefaultValue(
                        ArtifactOwnershipKinds.Organization)
                    .IsRequired();

                entity.Property(x => x.AccessClassification)
                    .HasMaxLength(40)
                    .HasDefaultValue(
                        ArtifactAccessClassifications.Standard)
                    .IsRequired();

                entity.Property(x => x.ArtifactType)
                    .HasMaxLength(128)
                    .HasDefaultValue("Evidence")
                    .IsRequired();

                entity.Property(x => x.SourceType)
                    .HasMaxLength(80)
                    .HasDefaultValue("Legacy")
                    .IsRequired();

                entity.Property(x => x.CollectionMethod)
                    .HasMaxLength(80)
                    .HasDefaultValue(
                        ArtifactCollectionMethods.Manual)
                    .IsRequired();

                entity.Property(x => x.SourceSystem)
                    .HasMaxLength(250);

                entity.Property(x => x.MetadataJson)
                    .HasColumnType("jsonb")
                    .HasDefaultValue("{}")
                    .IsRequired();

                entity.Property(x => x.ProvenanceJson)
                    .HasColumnType("jsonb")
                    .HasDefaultValue("{}")
                    .IsRequired();

                entity.HasIndex(
                    x => x.OwnerOrganizationId);

                entity.HasIndex(
                    x => x.OwnershipKind);

                entity.HasIndex(
                    x => x.AccessClassification);

                entity.HasIndex(
                    x => x.ArtifactDefinitionId);

                entity.HasIndex(
                    x => x.ArtifactDefinitionVersionId);

                entity.HasIndex(
                    x => x.SourceDataInstanceId);

                entity.HasIndex(
                        x => x.OriginOperationId)
                    .IsUnique();
            });
    }

    private static void ConfigureArtifactVersion(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtifactVersion>(
            entity =>
            {
                entity.Property(x => x.ObjectVersion)
                    .HasMaxLength(1000);

                entity.Property(x => x.ProvenanceJson)
                    .HasColumnType("jsonb")
                    .HasDefaultValue("{}")
                    .IsRequired();

                entity.HasIndex(
                    x => x.SourceDataInstanceId);

                entity.HasIndex(
                    x => new
                    {
                        x.SourceDataInstanceId,
                        x.AuthorityEpoch,
                        x.ReplicationSequence
                    });
            });
    }

    private static void ConfigureFiles(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtifactFile>(
            entity =>
            {
                entity.ToTable(
                    "artifact_files");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.FileName)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.StorageObjectKey)
                    .HasMaxLength(1000)
                    .IsRequired();

                entity.Property(x => x.ObjectVersion)
                    .HasMaxLength(1000);

                entity.Property(x => x.ContentType)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.Sha256Hash)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.StorageState)
                    .HasMaxLength(40)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.ArtifactVersionId,
                            x.Ordinal
                        })
                    .IsUnique();

                entity.HasIndex(
                        x => new
                        {
                            x.ArtifactVersionId,
                            x.StorageObjectKey
                        })
                    .IsUnique();

                entity.HasOne(
                        x => x.ArtifactVersion)
                    .WithMany(
                        x => x.Files)
                    .HasForeignKey(
                        x => x.ArtifactVersionId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }

    private static void ConfigureAssessmentAssociations(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AssessmentArtifactAssociation>(
            entity =>
            {
                entity.ToTable(
                    "assessment_artifact_associations");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.OwnershipKindSnapshot)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.ArtifactNameSnapshot)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.RelationshipType)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(x => x.LinkReason)
                    .HasMaxLength(4000);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(100);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                    x => x.ArtifactId);

                entity.HasIndex(
                    x => x.ArtifactVersionId);

                entity.HasIndex(
                    x => x.ArtifactOwnerOrganizationId);

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.ArtifactId,
                            x.ArtifactOwnerOrganizationId
                        })
                    .IsUnique();

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.AssessmentId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            AssessmentObjectiveArtifactAssociation>(
            entity =>
            {
                entity.ToTable(
                    "assessment_objective_artifact_associations");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.ObjectiveCodeSnapshot)
                    .HasMaxLength(250);

                entity.Property(x => x.RequirementCodeSnapshot)
                    .HasMaxLength(250);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(100);

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentArtifactAssociationId,
                            x.AssessmentFrameworkNodeId
                        })
                    .IsUnique();

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.AssessmentFrameworkNodeId
                        });

                entity.HasOne<
                        AssessmentArtifactAssociation>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.AssessmentArtifactAssociationId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.AssessmentId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<AssessmentFrameworkNode>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.AssessmentFrameworkNodeId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }

    private static void ConfigureEvidenceRequests(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtifactEvidenceRequest>(
            entity =>
            {
                entity.ToTable(
                    "artifact_evidence_requests");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.RequestNumber)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(x => x.Title)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.EvidenceNeeded)
                    .HasMaxLength(12000)
                    .IsRequired();

                entity.Property(x => x.Description)
                    .HasMaxLength(12000);

                entity.Property(x => x.FrameworkSnapshot)
                    .HasMaxLength(500);

                entity.Property(x => x.RequirementSnapshot)
                    .HasMaxLength(1000);

                entity.Property(x => x.ExpectedFormat)
                    .HasMaxLength(1000);

                entity.Property(x => x.CollectionMethod)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(x => x.Priority)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.Status)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Notes)
                    .HasMaxLength(12000);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => x.RequestNumber)
                    .IsUnique();

                entity.HasIndex(
                    x => x.AssessmentId);

                entity.HasIndex(
                    x => x.TargetOrganizationId);

                entity.HasIndex(
                    x => x.ArtifactDefinitionId);

                entity.HasIndex(
                    x => x.RequirementNodeId);

                entity.HasIndex(
                        x => new
                        {
                            x.Status,
                            x.DueAtUtc
                        });

                entity.HasIndex(
                    x => x.AssignedToUserId);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.AssessmentId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            ArtifactEvidenceRequestObjective>(
            entity =>
            {
                entity.ToTable(
                    "artifact_evidence_request_objectives");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.ObjectiveCodeSnapshot)
                    .HasMaxLength(250);

                entity.HasIndex(
                        x => new
                        {
                            x.EvidenceRequestId,
                            x.AssessmentFrameworkNodeId
                        })
                    .IsUnique();

                entity.HasOne<ArtifactEvidenceRequest>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.EvidenceRequestId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<AssessmentFrameworkNode>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.AssessmentFrameworkNodeId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            ArtifactEvidenceRequestAssociation>(
            entity =>
            {
                entity.ToTable(
                    "artifact_evidence_request_associations");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.OwnershipKindSnapshot)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(100);

                entity.HasIndex(
                        x => new
                        {
                            x.EvidenceRequestId,
                            x.ArtifactId,
                            x.ArtifactOwnerOrganizationId
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => x.ArtifactVersionId);

                entity.HasOne<ArtifactEvidenceRequest>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.EvidenceRequestId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }

    private static void ConfigureReviews(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtifactEvidenceReview>(
            entity =>
            {
                entity.ToTable(
                    "artifact_evidence_reviews");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.ReviewScope)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ReviewState)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(100);

                entity.Property(x => x.Notes)
                    .HasMaxLength(12000);

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.ArtifactId,
                            x.ArtifactVersionId,
                            x.ReviewScope,
                            x.CreatedAtUtc
                        });

                entity.HasIndex(
                    x => x.ArtifactOwnerOrganizationId);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.AssessmentId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }

    private static void ConfigureCollections(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtifactCollection>(
            entity =>
            {
                entity.ToTable(
                    "artifact_collections");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Name)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.CollectionMethod)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(x => x.SourceType)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(x => x.SourceSystem)
                    .HasMaxLength(250);

                entity.Property(x => x.ScheduleExpression)
                    .HasMaxLength(500);

                entity.Property(x => x.Status)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.FailureCode)
                    .HasMaxLength(250);

                entity.Property(x => x.FailureMessage)
                    .HasMaxLength(4000);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => x.OperationId)
                    .IsUnique();

                entity.HasIndex(
                    x => x.TargetOrganizationId);

                entity.HasIndex(
                    x => x.AssessmentId);

                entity.HasIndex(
                    x => x.EvidenceRequestId);

                entity.HasIndex(
                    x => x.ArtifactDefinitionId);

                entity.HasIndex(
                    x => x.OutputArtifactId);

                entity.HasIndex(
                        x => new
                        {
                            x.Status,
                            x.NextRunAtUtc
                        });

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.AssessmentId)
                    .OnDelete(
                        DeleteBehavior.Restrict);

                entity.HasOne<ArtifactEvidenceRequest>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.EvidenceRequestId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }

    private static void ConfigurePackages(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtifactEvidencePackage>(
            entity =>
            {
                entity.ToTable(
                    "artifact_evidence_packages");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.PackageType)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Name)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.State)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(100);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.PackageType,
                            x.VersionNumber
                        })
                    .IsUnique();

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.State
                        });

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.AssessmentId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            ArtifactEvidencePackageBinding>(
            entity =>
            {
                entity.ToTable(
                    "artifact_evidence_package_bindings");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.OwnershipKindSnapshot)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.ArtifactNameSnapshot)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.Sha256HashSnapshot)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.StorageObjectKeySnapshot)
                    .HasMaxLength(1000)
                    .IsRequired();

                entity.Property(x => x.ObjectVersionSnapshot)
                    .HasMaxLength(1000);

                entity.Property(x => x.FileNameSnapshot)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.ContentTypeSnapshot)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.FilesSnapshotJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.CollectionMethodSnapshot)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(x => x.SourceTypeSnapshot)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(x => x.RelationshipSnapshotJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.ReviewSnapshotJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.ArtifactEvidencePackageId,
                            x.ArtifactId
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => x.ArtifactVersionId);

                entity.HasIndex(
                    x => x.ArtifactOwnerOrganizationId);

                entity.HasIndex(
                    x => x.SourceDataInstanceId);

                entity.HasOne<ArtifactEvidencePackage>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ArtifactEvidencePackageId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });
    }
}