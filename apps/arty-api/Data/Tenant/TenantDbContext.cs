using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public class TenantDbContext : DbContext
{
    public TenantDbContext(DbContextOptions<TenantDbContext> options)
        : base(options)
    {
    }

    public DbSet<Assessment> Assessments => Set<Assessment>();

    public DbSet<Artifact> Artifacts => Set<Artifact>();

    public DbSet<ArtifactVersion> ArtifactVersions => Set<ArtifactVersion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Assessment>(entity =>
        {
            entity.ToTable("assessments");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(x => x.Framework)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Level)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.Revision)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.AssessmentType)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Status)
                .HasMaxLength(50)
                .IsRequired();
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

            entity.HasIndex(x => new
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