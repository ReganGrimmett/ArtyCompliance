using Arty.Api.Data.Tenant.Tags;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<TenantTag> TenantTags =>
        Set<TenantTag>();

    public DbSet<TenantTagAssignment> TenantTagAssignments =>
        Set<TenantTagAssignment>();

    partial void ConfigureTags(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TenantTag>(
            entity =>
            {
                entity.HasKey(
                    x => x.Id);

                entity.Property(
                    x => x.Name)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(
                    x => x.Description)
                    .HasMaxLength(1000);

                entity.Property(
                    x => x.Color)
                    .HasMaxLength(50);

                entity.HasIndex(
                    x => x.Name)
                    .IsUnique();
            });

        modelBuilder.Entity<TenantTagAssignment>(
            entity =>
            {
                entity.HasKey(
                    x => x.Id);

                entity.Property(
                    x => x.EntityType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.HasIndex(
                    x => new
                    {
                        x.TagId,
                        x.EntityType,
                        x.EntityId
                    })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.EntityType,
                        x.EntityId
                    });
            });
    }
}
