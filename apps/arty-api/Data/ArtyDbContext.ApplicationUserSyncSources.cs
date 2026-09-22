using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Arty.Api.Data;

public partial class ArtyDbContext
{
    public DbSet<ApplicationUserSyncSource> ApplicationUserSyncSources => Set<ApplicationUserSyncSource>();
    public DbSet<ApplicationUserSyncSourceVersion> ApplicationUserSyncSourceVersions => Set<ApplicationUserSyncSourceVersion>();
    public DbSet<ApplicationUserSyncRun> ApplicationUserSyncRuns => Set<ApplicationUserSyncRun>();
    public DbSet<ApplicationUserSyncManagedPrincipal> ApplicationUserSyncManagedPrincipals => Set<ApplicationUserSyncManagedPrincipal>();

    private static void ConfigureApplicationUserSyncSources(ModelBuilder modelBuilder)
    {
        // Composite principal keys prevent a source/version from crossing its declared target.
        modelBuilder.Entity<OrganizationIdentityProvider>()
            .HasAlternateKey(value => new { value.OrganizationId, value.Id });

        modelBuilder.Entity<ApplicationUserSyncSource>(entity =>
        {
            entity.ToTable("application_user_sync_sources");
            entity.HasKey(value => value.Id);
            entity.Property(value => value.Id).ValueGeneratedNever();
            entity.HasAlternateKey(value => new { value.TargetOrganizationId, value.Id });
            entity.Property(value => value.ConcurrencyToken).IsConcurrencyToken();
            entity.HasIndex(value => new {
                value.TargetOrganizationId, value.IdentityProviderId, value.EnterpriseApplicationId
            }).IsUnique();
            entity.HasOne<OrganizationIdentityProvider>().WithMany()
                .HasForeignKey(value => new { value.TargetOrganizationId, value.IdentityProviderId })
                .HasPrincipalKey(value => new { value.OrganizationId, value.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ApplicationUserSyncSourceVersion>(entity =>
        {
            entity.ToTable("application_user_sync_source_versions");
            entity.HasKey(value => value.Id);
            entity.Property(value => value.Id).ValueGeneratedNever();
            entity.Property(value => value.RequestFingerprint).HasMaxLength(64).IsRequired();
            entity.Property(value => value.ConnectionFingerprint).HasMaxLength(256).IsRequired();
            entity.Property(value => value.AuthorityIssuer).HasMaxLength(500).IsRequired();
            entity.Property(value => value.ApplicationName).HasMaxLength(256).IsRequired();
            entity.Property(value => value.InitialRoleName).HasMaxLength(100).IsRequired();
            entity.Property(value => value.RolePermissionsFingerprint).HasMaxLength(64).IsRequired();
            entity.Property(value => value.AccessPath).HasMaxLength(50).IsRequired();
            entity.Property(value => value.Designation).HasMaxLength(50);
            entity.Property(value => value.Reason).HasMaxLength(400).IsRequired();
            entity.HasIndex(value => new { value.SourceId, value.VersionNumber }).IsUnique();
            entity.HasIndex(value => new { value.SourceId, value.IdempotencyKey }).IsUnique();
            entity.HasOne<ApplicationUserSyncSource>().WithMany()
                .HasForeignKey(value => new { value.TargetOrganizationId, value.SourceId })
                .HasPrincipalKey(value => new { value.TargetOrganizationId, value.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ArtyRole>().WithMany().HasForeignKey(value => value.InitialRoleId)
                .OnDelete(DeleteBehavior.Restrict);

            // A mistakenly tracked edit must not rewrite an approved snapshot.
            foreach (var property in entity.Metadata.GetProperties())
                if (!property.IsPrimaryKey())
                    property.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
        });

        modelBuilder.Entity<ApplicationUserSyncRun>(entity =>
        {
            entity.ToTable("application_user_sync_runs");
            entity.HasKey(value => value.Id);
            entity.Property(value => value.Id).ValueGeneratedNever();
            entity.Property(value => value.RequestFingerprint).HasMaxLength(64).IsRequired();
            entity.Property(value => value.Status).HasMaxLength(20).IsRequired();
            entity.Property(value => value.AccessPath).HasMaxLength(50).IsRequired();
            entity.Property(value => value.Designation).HasMaxLength(50);
            entity.Property(value => value.Reason).HasMaxLength(400).IsRequired();
            entity.Property(value => value.FailureCode).HasMaxLength(160);
            entity.Property(value => value.FailureMessage).HasMaxLength(400);
            entity.HasIndex(value => new { value.SourceId, value.IdempotencyKey }).IsUnique();
            entity.HasIndex(value => value.SourceId).IsUnique()
                .HasFilter("\"Status\" = 'Running'");
            entity.HasIndex(value => new { value.TargetOrganizationId, value.SourceId, value.StartedAtUtc });
            entity.HasOne<ApplicationUserSyncSource>().WithMany()
                .HasForeignKey(value => new { value.TargetOrganizationId, value.SourceId })
                .HasPrincipalKey(value => new { value.TargetOrganizationId, value.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUserSyncSourceVersion>().WithMany()
                .HasForeignKey(value => value.SourceVersionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ApplicationUserSyncManagedPrincipal>(entity =>
        {
            entity.ToTable("application_user_sync_managed_principals");
            entity.HasKey(value => value.Id);
            entity.Property(value => value.Id).ValueGeneratedNever();
            entity.Property(value => value.UserId).HasMaxLength(450).IsRequired();
            entity.HasIndex(value => new { value.SourceId, value.DirectoryObjectId }).IsUnique();
            entity.HasIndex(value => new { value.SourceId, value.UserId }).IsUnique();
            entity.HasIndex(value => new { value.TargetOrganizationId, value.UserId })
                .IsUnique().HasFilter("\"OwnsMembership\" = TRUE");
            entity.HasIndex(value => new { value.TargetOrganizationId, value.IsCurrent });
            entity.HasOne<ApplicationUserSyncSource>().WithMany()
                .HasForeignKey(value => new { value.TargetOrganizationId, value.SourceId })
                .HasPrincipalKey(value => new { value.TargetOrganizationId, value.Id })
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<User>().WithMany().HasForeignKey(value => value.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<OrganizationMembership>().WithMany().HasForeignKey(value => value.MembershipId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne<ArtyRole>().WithMany().HasForeignKey(value => value.ManagedRoleId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUserSyncRun>().WithMany().HasForeignKey(value => value.FirstSeenRunId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUserSyncRun>().WithMany().HasForeignKey(value => value.LastSeenRunId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
