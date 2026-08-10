using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data;

public class ArtyDbContext : DbContext
{
    public ArtyDbContext(DbContextOptions options)
        : base(options)
    {
    }


    public DbSet<User> Users =>
        Set<User>();


    public DbSet<Organization> Organizations =>
        Set<Organization>();


    public DbSet<TenantDatabase> TenantDatabases =>
        Set<TenantDatabase>();


    public DbSet<OrganizationMembership> OrganizationMemberships =>
        Set<OrganizationMembership>();


    public DbSet<ArtyRole> ArtyRoles =>
        Set<ArtyRole>();


    public DbSet<Permission> Permissions =>
        Set<Permission>();


    public DbSet<RolePermission> RolePermissions =>
        Set<RolePermission>();


    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);


        modelBuilder.Entity<User>(entity =>
        {
            // Preserve the existing table during the Identity-removal migration.
            entity.ToTable("AspNetUsers");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Id)
                .IsRequired();

            entity.Property(x => x.Email)
                .HasMaxLength(256);

            entity.Property(x => x.DisplayName)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.IsActive)
                .IsRequired();

            entity.Property(x => x.CreatedAtUtc)
                .IsRequired();
        });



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


            entity.HasMany(x => x.Memberships)
                .WithOne(x => x.Organization)
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Cascade);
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
                .HasForeignKey<TenantDatabase>(
                    x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);
        });



        modelBuilder.Entity<OrganizationMembership>(entity =>
        {
            entity.ToTable("organization_memberships");


            entity.HasKey(x => x.Id);


            entity.Property(x => x.UserId)
                .HasMaxLength(450)
                .IsRequired();


            entity.HasOne(x => x.User)
                .WithMany(x => x.OrganizationMemberships)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);


            entity.HasOne(x => x.Organization)
                .WithMany(x => x.Memberships)
                .HasForeignKey(x => x.OrganizationId)
                .OnDelete(DeleteBehavior.Cascade);


            entity.HasOne(x => x.Role)
                .WithMany()
                .HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Restrict);


            entity.HasIndex(x => new
            {
                x.UserId,
                x.OrganizationId
            })
            .IsUnique();
        });



        modelBuilder.Entity<ArtyRole>(entity =>
        {
            entity.ToTable("arty_roles");

            entity.HasKey(x => x.Id);


            entity.Property(x => x.Name)
                .HasMaxLength(100)
                .IsRequired();


            entity.Property(x => x.Description)
                .HasMaxLength(500);


            entity.Property(x => x.Scope)
                .HasMaxLength(100);


            entity.HasIndex(x => x.Name)
                .IsUnique();
        });



        modelBuilder.Entity<Permission>(entity =>
        {
            entity.ToTable("permissions");

            entity.HasKey(x => x.Id);


            entity.Property(x => x.Name)
                .HasMaxLength(150)
                .IsRequired();


            entity.Property(x => x.Module)
                .HasMaxLength(100)
                .IsRequired();


            entity.Property(x => x.Description)
                .HasMaxLength(500);


            entity.HasIndex(x => x.Name)
                .IsUnique();
        });



        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.ToTable("role_permissions");

            entity.HasKey(x => x.Id);


            entity.HasOne(x => x.Role)
                .WithMany(x => x.RolePermissions)
                .HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Cascade);


            entity.HasOne(x => x.Permission)
                .WithMany(x => x.RolePermissions)
                .HasForeignKey(x => x.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);


            entity.HasIndex(x => new
            {
                x.RoleId,
                x.PermissionId
            })
            .IsUnique();
        });
    }
}
