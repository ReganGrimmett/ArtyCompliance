using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data;

public class ArtyDbContext : IdentityDbContext<User>
{
    public ArtyDbContext(DbContextOptions<ArtyDbContext> options)
        : base(options)
    {
    }

    public DbSet<Organization> Organizations => Set<Organization>();

    public DbSet<TenantDatabase> TenantDatabases => Set<TenantDatabase>();

    public DbSet<OrganizationMembership> OrganizationMemberships => Set<OrganizationMembership>();

    public DbSet<ArtyRole> ArtyRoles => Set<ArtyRole>();

    public DbSet<Permission> Permissions => Set<Permission>();

    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    public DbSet<ExternalIdentity> ExternalIdentities => Set<ExternalIdentity>();

    public DbSet<OrganizationIdentitySettings> OrganizationIdentitySettings => Set<OrganizationIdentitySettings>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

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


        modelBuilder.Entity<OrganizationMembership>(entity =>
        {
            entity.ToTable("organization_memberships");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.UserId)
                .HasMaxLength(450)
                .IsRequired();

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new
            {
                x.UserId,
                x.OrganizationId,
                x.RoleId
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
                .HasMaxLength(50)
                .IsRequired();
        });


        modelBuilder.Entity<Permission>(entity =>
        {
            entity.ToTable("permissions");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.Module)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Description)
                .HasMaxLength(500);
        });


        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.ToTable("role_permissions");

            entity.HasKey(x => x.Id);

            entity.HasOne<ArtyRole>()
                .WithMany()
                .HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Permission>()
                .WithMany()
                .HasForeignKey(x => x.PermissionId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new
            {
                x.RoleId,
                x.PermissionId
            })
            .IsUnique();
        });


        modelBuilder.Entity<ExternalIdentity>(entity =>
        {
            entity.ToTable("external_identities");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.UserId)
                .HasMaxLength(450)
                .IsRequired();

            entity.Property(x => x.Provider)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.ExternalUserId)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(x => x.Email)
                .HasMaxLength(320)
                .IsRequired();

            entity.Property(x => x.ExternalTenantId)
                .HasMaxLength(100);

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new
            {
                x.Provider,
                x.ExternalUserId
            })
            .IsUnique();
        });


        modelBuilder.Entity<OrganizationIdentitySettings>(entity =>
        {
            entity.ToTable("organization_identity_settings");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.AuthenticationMode)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.EntraTenantId)
                .HasMaxLength(100);

            entity.Property(x => x.EntraClientId)
                .HasMaxLength(100);

            entity.HasIndex(x => x.OrganizationId)
                .IsUnique();
        });
    }
}