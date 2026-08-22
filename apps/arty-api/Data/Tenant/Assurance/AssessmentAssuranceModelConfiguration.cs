using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Assurance;

public static class AssessmentAssuranceModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AssessmentAssuranceReview>(
            entity =>
            {
                entity.ToTable(
                    "assessment_assurance_reviews");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.ReviewKey)
                    .HasMaxLength(150)
                    .IsRequired();

                entity.Property(x => x.ReviewType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Title)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.Notes)
                    .HasMaxLength(8000);

                entity.Property(x => x.Status)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.OpenedAccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.OpenedDesignation)
                    .HasMaxLength(50);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.ReviewKey
                        })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_assurance_review_assessment_key");

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.OpenedAtUtc
                    });

                entity.HasIndex(x => x.Status);

                entity.HasIndex(
                    x => x.OpenedAccessGrantId);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            AssessmentAssuranceObservation>(
            entity =>
            {
                entity.ToTable(
                    "assessment_assurance_observations");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.ReferenceCode)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.TargetType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Category)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.SeverityKey)
                    .HasMaxLength(100);

                entity.Property(x => x.Title)
                    .HasMaxLength(500)
                    .IsRequired();

                entity.Property(x => x.Body)
                    .HasMaxLength(12000)
                    .IsRequired();

                entity.Property(x => x.Status)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Resolution)
                    .HasMaxLength(8000);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.ReviewId,
                            x.ReferenceCode
                        })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_assurance_observation_review_reference");

                entity.HasIndex(
                    x => new
                    {
                        x.AssessmentId,
                        x.Status
                    });

                entity.HasIndex(
                    x => new
                    {
                        x.TargetType,
                        x.TargetId,
                        x.TargetVersionId
                    });

                entity.HasIndex(x => x.AccessGrantId);

                entity.HasOne<
                        AssessmentAssuranceReview>()
                    .WithMany()
                    .HasForeignKey(x => x.ReviewId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<AssessmentAssuranceComment>(
            entity =>
            {
                entity.ToTable(
                    "assessment_assurance_comments");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Body)
                    .HasMaxLength(12000)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.HasIndex(
                    x => new
                    {
                        x.ReviewId,
                        x.CreatedAtUtc
                    });

                entity.HasIndex(x => x.ObservationId);

                entity.HasIndex(x => x.AccessGrantId);

                entity.HasOne<
                        AssessmentAssuranceReview>()
                    .WithMany()
                    .HasForeignKey(x => x.ReviewId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<
                        AssessmentAssuranceObservation>()
                    .WithMany()
                    .HasForeignKey(x => x.ObservationId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<AssessmentAssuranceHistory>(
            entity =>
            {
                entity.ToTable(
                    "assessment_assurance_history");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Action)
                    .HasMaxLength(150)
                    .IsRequired();

                entity.Property(x => x.FromState)
                    .HasMaxLength(50);

                entity.Property(x => x.ToState)
                    .HasMaxLength(50);

                entity.Property(x => x.SnapshotJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.DetailJson)
                    .HasColumnType("jsonb");

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.HasIndex(
                    x => new
                    {
                        x.ReviewId,
                        x.CreatedAtUtc
                    });

                entity.HasIndex(x => x.ObservationId);

                entity.HasIndex(x => x.AccessGrantId);

                entity.HasOne<
                        AssessmentAssuranceReview>()
                    .WithMany()
                    .HasForeignKey(x => x.ReviewId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<
                        AssessmentAssuranceObservation>()
                    .WithMany()
                    .HasForeignKey(x => x.ObservationId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }
}