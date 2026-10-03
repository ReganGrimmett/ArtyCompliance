using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class ArtimationModelConfiguration
{
    public static void ConfigureArtimationPersistence(
        this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ArtimationDefinition>(
            entity =>
            {
                entity.ToTable(
                    "artimation_definitions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Key)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(x => x.SourceType)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.Status)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(x => x.DraftRecipeJson)
                    .HasColumnType("jsonb");

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.Key)
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.SourceType,
                        x.OwnerOrganizationId
                    });

                entity.HasIndex(x => x.Status);

                entity.HasMany(x => x.Versions)
                    .WithOne(x => x.Definition)
                    .HasForeignKey(
                        x => x.ArtimationDefinitionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ArtimationVersion>(
            entity =>
            {
                entity.ToTable(
                    "artimation_versions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Name)
                    .HasMaxLength(250)
                    .IsRequired();

                entity.Property(x => x.Description)
                    .HasMaxLength(4000);

                entity.Property(x => x.RunnerType)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.ServiceType)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(x => x.RecipeJson)
                    .HasColumnType("jsonb")
                    .IsRequired();
                entity.Property(
                        x => x.ExecutablePlanJson)
                    .HasColumnType("jsonb");

                entity.Property(
                        x => x.ExecutablePlanFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength();

                entity.Property(
                        x => x.WorkflowCompatibilityMode)
                    .HasMaxLength(50);

                entity.Property(
                        x =>
                            x.SupportedCloudEnvironmentsJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.DestinationHostsJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.Fingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.PublishedAtUtc)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.ArtimationDefinitionId,
                            x.VersionNumber
                        })
                    .IsUnique();

                entity.HasIndex(
                        x => new
                        {
                            x.ArtimationDefinitionId,
                            x.Fingerprint
                        })
                    .IsUnique();

                entity.HasIndex(x => x.RunnerType);
                entity.HasIndex(x => x.ServiceType);
            });

        modelBuilder.Entity<ArtimationConnection>(
            entity =>
            {
                entity.ToTable(
                    "artimation_connections");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Key)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(x => x.ServiceType)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(x => x.Status)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.TargetOrganizationId,
                            x.Key
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => x.TargetOrganizationId);

                entity.HasIndex(x => x.Status);

                entity.HasMany(x => x.Versions)
                    .WithOne(x => x.Connection)
                    .HasForeignKey(
                        x => x.ArtimationConnectionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<
            ArtimationConnectionVersion>(
            entity =>
            {
                entity.ToTable(
                    "artimation_connection_versions");

                entity.HasKey(x => x.Id);

                entity.HasAlternateKey(
                    x => new
                    {
                        x.Id,
                        x.ArtimationConnectionId
                    });

                entity.Property(x => x.CloudEnvironment)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.AuthenticationMode)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.CredentialReference)
                    .HasMaxLength(256);

                entity.Property(x => x.ApprovedHostsJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.ApprovedScopesJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.ApprovedFileRootsJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(
                        x =>
                            x.ApprovedRegistryRootsJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.MetadataJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.Fingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.PublishedAtUtc)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.ArtimationConnectionId,
                            x.VersionNumber
                        })
                    .IsUnique();

                entity.HasIndex(
                        x => new
                        {
                            x.ArtimationConnectionId,
                            x.Fingerprint
                        })
                    .IsUnique();

                entity.HasIndex(x => x.CloudEnvironment);
            });

        modelBuilder.Entity<
            ArtimationExecutionBinding>(
            entity =>
            {
                entity.ToTable(
                    "artimation_execution_bindings");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(
                        x =>
                            x.ArtifactDefinitionFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(
                        x =>
                            x.ArtifactMappingFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.RecipeSourceType)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.RecipeFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();
                entity.Property(
                        x => x.ExecutablePlanJson)
                    .HasColumnType("jsonb");

                entity.Property(
                        x => x.ExecutablePlanFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength();

                entity.Property(
                        x => x.WorkflowCompatibilityMode)
                    .HasMaxLength(50);

                entity.Property(x => x.RunnerType)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.ServiceType)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(
                        x =>
                            x.ConnectionFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.CloudEnvironment)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(
                        x =>
                            x.DestinationProfileFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.BindingFingerprint)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.AuthorizedAtUtc)
                    .IsRequired();

                entity.HasIndex(x => x.ExecutionId)
                    .IsUnique();

                entity.HasIndex(x => x.CorrelationId);

                entity.HasIndex(
                    x => x.TargetOrganizationId);

                entity.HasIndex(
                    x => x.ActorOrganizationId);

                entity.HasIndex(x => x.AssessmentId);

                entity.HasIndex(
                    x => x.ArtifactDefinitionVersionId);

                entity.HasIndex(x => x.ArtimationVersionId);

                entity.HasIndex(x => x.ConnectionVersionId);

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ArtifactDefinitionVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x => new
                        {
                            x.ArtifactDefinitionVersionId,
                            x.ArtifactDefinitionId
                        })
                    .HasPrincipalKey(
                        x => new
                        {
                            x.Id,
                            x.ArtifactDefinitionId
                        })
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ArtimationConnectionVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x => new
                        {
                            x.ConnectionVersionId,
                            x.ConnectionId
                        })
                    .HasPrincipalKey(
                        x => new
                        {
                            x.Id,
                            x.ArtimationConnectionId
                        })
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<ArtimationAuditEvent>(
            entity =>
            {
                entity.ToTable(
                    "artimation_audit_events");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.EventType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(x => x.MetadataJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.OccurredAtUtc)
                    .IsRequired();

                entity.HasIndex(x => x.OccurredAtUtc);
                entity.HasIndex(x => x.ArtimationDefinitionId);
                entity.HasIndex(x => x.ArtimationScriptDefinitionId);
                entity.HasIndex(x => x.ArtimationScriptVersionId);
                entity.HasIndex(x => x.ConnectionId);
                entity.HasIndex(x => x.ExecutionBindingId);
                entity.HasIndex(x => x.AssessmentId);
                entity.HasIndex(x => x.TargetOrganizationId);
            });
    }
}