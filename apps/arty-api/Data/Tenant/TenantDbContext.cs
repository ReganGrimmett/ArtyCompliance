using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public class TenantDbContext : DbContext
{
    public TenantDbContext(
        DbContextOptions<TenantDbContext> options)
        : base(options)
    {
    }

    public DbSet<Assessment> Assessments =>
        Set<Assessment>();

    public DbSet<AssessmentTeamMember>
        AssessmentTeamMembers =>
            Set<AssessmentTeamMember>();

    public DbSet<AssessmentCustomField>
        AssessmentCustomFields =>
            Set<AssessmentCustomField>();

    public DbSet<AssessmentRevision>
        AssessmentRevisions =>
            Set<AssessmentRevision>();

    public DbSet<AssessmentLineage>
        AssessmentLineageEntries =>
            Set<AssessmentLineage>();

    public DbSet<Artifact> Artifacts =>
        Set<Artifact>();

    public DbSet<ArtifactVersion> ArtifactVersions =>
        Set<ArtifactVersion>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Assessment>(entity =>
        {
            entity.ToTable("assessments");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(x => x.Description)
                .HasMaxLength(2000);

            entity.Property(x => x.Framework)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(x => x.Level)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Revision)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.AssessmentType)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Status)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.Outcome)
                .HasMaxLength(100);

            entity.Property(x => x.Determination)
                .HasMaxLength(250);

            entity.Property(x => x.ProgressPercent)
                .HasPrecision(5, 2);

            entity.Property(x => x.ReadinessPercent)
                .HasPrecision(5, 2);

            entity.Property(x => x.CreationMode)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.VersionNumber)
                .IsRequired();

            entity.Property(x => x.ConcurrencyToken)
                .IsConcurrencyToken()
                .IsRequired();

            entity.HasIndex(x => x.FrameworkId);

            entity.HasIndex(x => x.FrameworkVersionId);

            entity.HasIndex(x => x.Status);

            entity.HasIndex(x => x.AssessmentType);

            entity.HasIndex(x => x.SourceAssessmentId);
        });

        modelBuilder.Entity<AssessmentTeamMember>(
            entity =>
            {
                entity.ToTable(
                    "assessment_team_members");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Role)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.UserId
                        })
                    .IsUnique();

                entity.HasIndex(x => x.UserId);

                entity.HasOne(x => x.Assessment)
                    .WithMany(x => x.TeamMembers)
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

        modelBuilder.Entity<AssessmentCustomField>(
            entity =>
            {
                entity.ToTable(
                    "assessment_custom_fields");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Key)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Label)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.ValueType)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Value)
                    .HasMaxLength(8000);

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.Key
                        })
                    .IsUnique();

                entity.HasOne(x => x.Assessment)
                    .WithMany(x => x.CustomFields)
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

        modelBuilder.Entity<AssessmentRevision>(
            entity =>
            {
                entity.ToTable(
                    "assessment_revisions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.EventType)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.SnapshotJson)
                    .HasColumnType("text")
                    .IsRequired();

                entity.Property(x => x.Reason)
                    .HasMaxLength(4000);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.VersionNumber
                        })
                    .IsUnique();

                entity.HasIndex(x => x.OccurredAtUtc);

                entity.HasOne(x => x.Assessment)
                    .WithMany(x => x.Revisions)
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<AssessmentLineage>(
            entity =>
            {
                entity.ToTable(
                    "assessment_lineage");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.CreationMode)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.ReconciliationMode)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Notes)
                    .HasMaxLength(4000);

                entity.HasIndex(x => x.AssessmentId);

                entity.HasIndex(x => x.SourceAssessmentId);

                entity.HasOne(x => x.Assessment)
                    .WithMany(x => x.LineageEntries)
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<Artifact>(entity =>
        {
            entity.ToTable("artifacts");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(x => x.Description)
                .HasMaxLength(2000);

            entity.Property(x => x.Status)
                .HasMaxLength(50)
                .IsRequired();

            entity.HasIndex(x => x.AssessmentId);

            entity.HasIndex(x => x.CurrentVersionId);

            entity.HasIndex(x => x.IsDeleted);

            entity.HasOne(x => x.Assessment)
                .WithMany(x => x.Artifacts)
                .HasForeignKey(x => x.AssessmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ArtifactVersion>(entity =>
        {
            entity.ToTable("artifact_versions");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.VersionNumber)
                .IsRequired();

            entity.Property(x => x.FileName)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(x => x.StorageObjectKey)
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(x => x.ContentType)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.FileSizeBytes)
                .IsRequired();

            entity.Property(x => x.Sha256Hash)
                .HasMaxLength(64)
                .IsRequired();

            entity.Property(x => x.Notes)
                .HasMaxLength(4000);

            entity.Property(x => x.CreatedBy)
                .HasMaxLength(250);

            entity.HasIndex(x => x.ArtifactId);

            entity.HasIndex(
                    x => new
                    {
                        x.ArtifactId,
                        x.VersionNumber
                    })
                .IsUnique();

            entity.HasOne(x => x.Artifact)
                .WithMany(x => x.Versions)
                .HasForeignKey(x => x.ArtifactId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}