using Arty.Api.Data.Deployment;
using Arty.Api.Data.Authority;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data;

public partial class ArtyDbContext : DbContext
{
    public ArtyDbContext(DbContextOptions options)
        : base(options)
    {
    }


    public DbSet<User> Users =>
        Set<User>();


    public DbSet<UserExternalIdentity> UserExternalIdentities =>
        Set<UserExternalIdentity>();

    public DbSet<Organization> Organizations =>
        Set<Organization>();


    public DbSet<OrganizationIdentityProvider> OrganizationIdentityProviders =>
        Set<OrganizationIdentityProvider>();

    public DbSet<TenantDatabase> TenantDatabases =>
        Set<TenantDatabase>();


    public DbSet<OrganizationMembership> OrganizationMemberships =>
        Set<OrganizationMembership>();


    public DbSet<OrganizationRelationship> OrganizationRelationships =>
        Set<OrganizationRelationship>();


    public DbSet<ThirdPartyAccessGrant> ThirdPartyAccessGrants =>
        Set<ThirdPartyAccessGrant>();


    public DbSet<ArtyRole> ArtyRoles =>
        Set<ArtyRole>();


    public DbSet<Permission> Permissions =>
        Set<Permission>();


    public DbSet<RolePermission> RolePermissions =>
        Set<RolePermission>();


    public DbSet<SecurityAuditEvent> SecurityAuditEvents =>
        Set<SecurityAuditEvent>();


    public DbSet<ArtimationRunnerRegistration>
        ArtimationRunnerRegistrations =>
            Set<ArtimationRunnerRegistration>();

    public DbSet<ArtimationRunnerCapacityLease>
        ArtimationRunnerCapacityLeases =>
            Set<ArtimationRunnerCapacityLease>();
    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        ConfigureApplicationUserSyncSources(modelBuilder);

        modelBuilder.ConfigureArtimationRunnerPersistence();

        Step181AuthorityModelConfiguration.Configure(modelBuilder);
        ArtimationRunScheduleWorkerModelConfiguration.Configure(modelBuilder);
        ArtimationRunBatchModelConfiguration.Configure(modelBuilder);

        Step182DeploymentModelConfiguration.Configure(modelBuilder);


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



        modelBuilder.Entity<UserExternalIdentity>(entity =>
    {
        entity.ToTable("user_external_identities");

        entity.HasKey(x => x.Id);

        entity.Property(x => x.UserId)
            .HasMaxLength(450)
            .IsRequired();

        entity.Property(x => x.ProviderType)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        entity.Property(x => x.Issuer)
            .HasMaxLength(500)
            .IsRequired();

        entity.Property(x => x.Subject)
            .HasMaxLength(500)
            .IsRequired();

        entity.Property(x => x.ExternalTenantId)
            .HasMaxLength(200);

        entity.Property(x => x.ExternalObjectId)
            .HasMaxLength(500);

        entity.Property(x => x.CreatedAtUtc)
            .IsRequired();

        entity.HasOne(x => x.User)
            .WithMany(x => x.ExternalIdentities)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasIndex(x => x.UserId)
            .HasDatabaseName("IX_user_ext_identity_user");

        entity.HasIndex(x => new
        {
            x.ProviderType,
            x.Issuer,
            x.Subject
        })
        .IsUnique()
        .HasDatabaseName("UX_user_ext_identity_provider_issuer_subject");

        entity.HasIndex(x => new
        {
            x.ProviderType,
            x.ExternalTenantId,
            x.ExternalObjectId
        })
        .IsUnique()
        .HasDatabaseName("UX_user_ext_identity_provider_tenant_object");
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



        modelBuilder.Entity<OrganizationIdentityProvider>(entity =>
    {
        entity.ToTable("organization_identity_providers");

        entity.HasKey(x => x.Id);

        entity.Property(x => x.ProviderType)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();

        entity.Property(x => x.Issuer)
            .HasMaxLength(500)
            .IsRequired();

        entity.Property(x => x.ExternalTenantId)
            .HasMaxLength(200);

        entity.Property(x => x.IsEnabled)
            .IsRequired();

        entity.Property(x => x.RequireSso)
            .IsRequired();

        entity.Property(x => x.CreatedAtUtc)
            .IsRequired();

        entity.HasOne(x => x.Organization)
            .WithMany(x => x.IdentityProviders)
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasIndex(x => new
        {
            x.OrganizationId,
            x.ProviderType,
            x.Issuer
        })
        .IsUnique()
        .HasDatabaseName("UX_org_idp_org_provider_issuer");

        entity.HasIndex(x => new
        {
            x.OrganizationId,
            x.ProviderType,
            x.ExternalTenantId
        })
        .IsUnique()
        .HasDatabaseName("UX_org_idp_org_provider_tenant");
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



                modelBuilder.Entity<OrganizationRelationship>(entity =>
        {
            entity.ToTable("organization_relationships");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.RelationshipType)
                .HasConversion<string>()
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.IsActive)
                .IsRequired();

            entity.Property(x => x.EffectiveFromUtc)
                .IsRequired();

            entity.Property(x => x.CreatedAtUtc)
                .IsRequired();

            entity.HasOne(x => x.SourceOrganization)
                .WithMany()
                .HasForeignKey(x => x.SourceOrganizationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.TargetOrganization)
                .WithMany()
                .HasForeignKey(x => x.TargetOrganizationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new
            {
                x.SourceOrganizationId,
                x.TargetOrganizationId,
                x.RelationshipType
            })
            .HasDatabaseName(
                "IX_org_relationship_source_target_type");

            entity.HasIndex(x => x.IsActive)
                .HasDatabaseName(
                    "IX_org_relationship_active");
        });


        modelBuilder.Entity<ThirdPartyAccessGrant>(entity =>
        {
            entity.ToTable("third_party_access_grants");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.UserId)
                .HasMaxLength(450)
                .IsRequired();

            entity.Property(x => x.AccessPath)
                .HasConversion<string>()
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.Designation)
                .HasConversion<string>()
                .HasMaxLength(50);

            entity.Property(x => x.IsActive)
                .IsRequired();

            entity.Property(x => x.EffectiveFromUtc)
                .IsRequired();

            entity.Property(x => x.CreatedAtUtc)
                .IsRequired();

            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.TargetOrganization)
                .WithMany()
                .HasForeignKey(x => x.TargetOrganizationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.ActorOrganization)
                .WithMany()
                .HasForeignKey(x => x.ActorOrganizationId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.OrganizationRelationship)
                .WithMany()
                .HasForeignKey(x => x.OrganizationRelationshipId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Role)
                .WithMany()
                .HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new
            {
                x.UserId,
                x.TargetOrganizationId
            })
            .HasDatabaseName(
                "IX_access_grant_user_target");

            entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.AssessmentId,
                        x.IsActive
                    })
                .HasDatabaseName(
                    "IX_access_grant_target_assessment_active");
            entity.HasIndex(x => x.ActorOrganizationId)
                .HasDatabaseName(
                    "IX_access_grant_actor_org");

            entity.HasIndex(x => x.OrganizationRelationshipId)
                .HasDatabaseName(
                    "IX_access_grant_relationship");

            entity.HasIndex(x => x.IsActive)
                .HasDatabaseName(
                    "IX_access_grant_active");
        });

        modelBuilder.Entity<SecurityAuditEvent>(entity =>
        {
            entity.ToTable(
                "security_audit_events");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.EventType)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.Outcome)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.UserId)
                .HasMaxLength(450);

            entity.Property(x => x.AccessPath)
                .HasMaxLength(50);

            entity.Property(x => x.Designation)
                .HasMaxLength(50);

            entity.Property(x => x.Permission)
                .HasMaxLength(150);

            entity.Property(x => x.Reason)
                .HasMaxLength(500);

            entity.Property(x => x.CorrelationId)
                .HasMaxLength(100);

            entity.Property(x => x.RequestMethod)
                .HasMaxLength(20);

            entity.Property(x => x.RequestPath)
                .HasMaxLength(1000);

            entity.Property(x => x.OccurredAtUtc)
                .IsRequired();

            entity.HasIndex(x =>
                    x.OccurredAtUtc)
                .HasDatabaseName(
                    "IX_security_audit_event_occurred");

            entity.HasIndex(x => new
                {
                    x.TargetOrganizationId,
                    x.OccurredAtUtc
                })
                .HasDatabaseName(
                    "IX_security_audit_target_occurred");

            entity.HasIndex(x => new
                {
                    x.UserId,
                    x.OccurredAtUtc
                })
                .HasDatabaseName(
                    "IX_security_audit_user_occurred");

            entity.HasIndex(x => new
                {
                    x.EventType,
                    x.Outcome,
                    x.OccurredAtUtc
                })
                .HasDatabaseName(
                    "IX_security_audit_type_outcome_occurred");

            entity.HasIndex(x =>
                    x.AccessGrantId)
                .HasDatabaseName(
                    "IX_security_audit_access_grant");

            entity.HasIndex(x =>
                    x.CorrelationId)
                .HasDatabaseName(
                    "IX_security_audit_correlation");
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
