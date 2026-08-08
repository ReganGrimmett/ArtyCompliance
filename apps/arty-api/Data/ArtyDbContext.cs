using Arty.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data;

public class ArtyDbContext : DbContext
{
    public ArtyDbContext(DbContextOptions<ArtyDbContext> options)
        : base(options)
    {
    }

    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<TenantDatabase> TenantDatabases => Set<TenantDatabase>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Organization>(entity =>
        {
            entity.ToTable("organizations");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.Slug)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(x => x.Slug)
                .IsUnique();
        });

        modelBuilder.Entity<TenantDatabase>(entity =>
        {
            entity.ToTable("tenant_databases");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.DatabaseName)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.ServerHost)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(x => x.ProvisioningStatus)
                .HasMaxLength(50)
                .IsRequired();

            entity.HasIndex(x => x.OrganizationId)
                .IsUnique();

            entity.HasIndex(x => x.DatabaseName)
                .IsUnique();

            entity.HasOne(x => x.Organization)
                .WithOne(x => x.TenantDatabase)
                .HasForeignKey<TenantDatabase>(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}