using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;
using Arty.Api.Data.Tenant.Artifacts;

namespace Arty.Api.Data.Tenant;

internal static class ArtifactLifecycleModelConfiguration
{
    public static void ConfigureArtifactLifecyclePersistence(
        this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Artifact>(
            entity =>
            {
                entity.Property(x => x.Status)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.PublicationState)
                    .HasMaxLength(40)
                    .HasDefaultValue(
                        OrganizationArtifactPublicationStates.Draft)
                    .IsRequired();

                entity.HasIndex(
                    x => x.PublicationState);

                entity.Property(x => x.ArchivedFromStatus)
                    .HasMaxLength(50);

                entity.Property(x => x.ArchiveReason)
                    .HasMaxLength(2000);

                entity.Property(x => x.ConcurrencyToken)
                    .HasDefaultValueSql(
                        "gen_random_uuid()")
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                    x => x.CurrentFinalizedVersionId);

                entity.HasIndex(
                    x => x.Status);
            });

        modelBuilder.Entity<ArtifactVersion>(
            entity =>
            {
                entity.Property(x => x.LifecycleState)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.ReplacementReason)
                    .HasMaxLength(2000);

                entity.HasIndex(x => x.LifecycleState);

                entity.HasIndex(x => x.FinalizedAtUtc);

                entity.HasIndex(x => x.ExpiresAtUtc);

                entity.HasIndex(x => x.ReplacesVersionId);
            });

        modelBuilder.Entity<
            Arty.Api.Data.Tenant.Entities.OrganizationArtifactPublicationRevision>(
            entity =>
            {
                entity.ToTable(
                    "organization_artifact_publication_revisions");

                entity.HasKey(
                    x => x.Id);

                entity.Property(
                        x => x.VersionNumber)
                    .IsRequired();

                entity.Property(
                        x => x.ReviewState)
                    .HasMaxLength(40)
                    .IsRequired();

                entity.Property(
                        x => x.SnapshotJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(
                        x => x.ContentFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(
                        x => x.ChangeSummary)
                    .HasMaxLength(4000)
                    .IsRequired();

                entity.Property(
                        x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        x => x.Designation)
                    .HasMaxLength(100);

                entity.Property(
                        x => x.ReviewComment)
                    .HasMaxLength(4000);

                entity.Property(
                        x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.TargetOrganizationId,
                            x.ArtifactId,
                            x.VersionNumber
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.ReviewState
                    });

                /*
                 * Database-level defense against two simultaneous
                 * pending publication submissions for one Artifact.
                 */
                entity.HasIndex(
                        x => x.ArtifactId)
                    .HasDatabaseName(
                        "IX_org_artifact_publication_one_pending")
                    .HasFilter(
                        "\"ReviewState\" = 'Pending Approval'")
                    .IsUnique();

                entity.HasIndex(
                    x => x.BaseApprovedRevisionId);

                entity.HasIndex(
                    x => x.PublishedAtUtc);

                entity.HasOne(
                        x => x.Artifact)
                    .WithMany()
                    .HasForeignKey(
                        x => x.ArtifactId)
                    .OnDelete(
                        DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ArtifactLifecycleEvent>(
            entity =>
            {
                entity.ToTable(
                    "artifact_lifecycle_events");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.EventType)
                    .HasMaxLength(80)
                    .IsRequired();

                entity.Property(x => x.PreviousState)
                    .HasMaxLength(50);

                entity.Property(x => x.NewState)
                    .HasMaxLength(50);

                entity.Property(x => x.Reason)
                    .HasMaxLength(2000);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(x => x.MetadataJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.OccurredAtUtc)
                    .IsRequired();

                entity.HasIndex(x => x.AssessmentId);

                entity.HasIndex(x => x.ArtifactId);

                entity.HasIndex(x => x.ArtifactVersionId);

                entity.HasIndex(x => x.OccurredAtUtc);

                entity.HasIndex(
                    x => new
                    {
                        x.ArtifactId,
                        x.OccurredAtUtc
                    });
            });

        modelBuilder.Entity<AssessmentArtifactVersionBinding>(
            entity =>
            {
                entity.ToTable(
                    "assessment_artifact_version_bindings");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.BindingType)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(x => x.BoundAtUtc)
                    .IsRequired();

                entity.HasIndex(x => x.AssessmentId);

                entity.HasIndex(
                    x => x.AssessmentArtifactRequirementId);

                entity.HasIndex(x => x.ArtifactId);

                entity.HasIndex(x => x.ArtifactVersionId);

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.ArtifactId,
                            x.ArtifactVersionId,
                            x.BindingType,
                            x.AssessmentArtifactRequirementId
                        })
                    .IsUnique();

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Artifact>()
                    .WithMany()
                    .HasForeignKey(x => x.ArtifactId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ArtifactVersion>()
                    .WithMany()
                    .HasForeignKey(x => x.ArtifactVersionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<AssessmentArtifactRequirement>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.AssessmentArtifactRequirementId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }
}
