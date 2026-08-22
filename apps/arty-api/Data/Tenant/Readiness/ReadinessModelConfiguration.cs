using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Readiness;

public static class ReadinessModelConfiguration
{
    public static void Configure(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AssessmentReadinessSnapshot>(
            entity =>
            {
                entity.ToTable(
                    "assessment_readiness_snapshots");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.PolicyProfile)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.StatusKey)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.CompletionPercent)
                    .HasPrecision(6, 2);

                entity.Property(
                        x =>
                            x.DeterminationHealthPercent)
                    .HasPrecision(6, 2);

                entity.Property(x => x.FindingHealthPercent)
                    .HasPrecision(6, 2);

                entity.Property(x => x.PoamHealthPercent)
                    .HasPrecision(6, 2);

                entity.Property(x => x.OverallPercent)
                    .HasPrecision(6, 2);

                entity.Property(x => x.EvidenceHealthPercent)
                    .HasPrecision(6, 2);

                entity.Property(x => x.DocumentHealthPercent)
                    .HasPrecision(6, 2);

                entity.Property(x => x.SspHealthPercent)
                    .HasPrecision(6, 2);

                entity.Property(x => x.InputFingerprint)
                    .HasMaxLength(64);

                entity.Property(x => x.IssuesJson)
                    .HasColumnType("jsonb");

                entity.Property(
                        x =>
                            x.CalculationSnapshotJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.Sequence
                        })
                    .IsUnique()
                    .HasDatabaseName(
                        "UX_assessment_readiness_sequence");

                entity.HasIndex(
                    x => new
                    {
                        x.AssessmentId,
                        x.CalculatedAtUtc
                    });

                entity.HasIndex(
                    x => new
                    {
                        x.AssessmentId,
                        x.PolicyProfile,
                        x.InputFingerprint
                    })
                    .HasDatabaseName(
                        "IX_assessment_readiness_fingerprint");

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<AssessmentReadinessHistory>(
            entity =>
            {
                entity.ToTable(
                    "assessment_readiness_history");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Action)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.SnapshotJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.HasIndex(x => x.AssessmentId);

                entity.HasIndex(x => x.ReadinessSnapshotId);

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.CreatedAtUtc
                    });

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<AssessmentReadinessSnapshot>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.ReadinessSnapshotId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }
}