using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class TechnologyRegistryModelConfiguration
{
    public static void ConfigureTechnologyRegistryPersistence(
        this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TechnologyDefinition>(
            entity =>
            {
                entity.ToTable(
                    "technology_definitions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.StableKey)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.Scope)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.TargetOrganizationId,
                            x.StableKey
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.Scope,
                        x.IsArchived
                    });

                entity.HasIndex(
                    x => x.CurrentPublishedVersionId);
            });

        modelBuilder.Entity<TechnologyDefinitionVersion>(
            entity =>
            {
                entity.ToTable(
                    "technology_definition_versions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.State)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.Name)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.Vendor)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.Product)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.CategoryKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.TypeKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Description)
                    .HasMaxLength(4000);

                entity.Property(x => x.CustomFieldsJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.Fingerprint)
                    .HasMaxLength(64)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.HasIndex(
                        x => new
                        {
                            x.TechnologyDefinitionId,
                            x.VersionNumber
                        })
                    .IsUnique();

                entity.HasIndex(x => x.Fingerprint);

                entity.HasOne<TechnologyDefinition>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.TechnologyDefinitionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<TechnologyTaxonomyValue>(
            entity =>
            {
                entity.ToTable(
                    "technology_taxonomy_values");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Scope)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.Kind)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.Key)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.Name)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.Description)
                    .HasMaxLength(2000);

                entity.HasIndex(
                        x => new
                        {
                            x.TargetOrganizationId,
                            x.Kind,
                            x.Key
                        })
                    .IsUnique();
            });

        modelBuilder.Entity<TechnologyServiceOffering>(
            entity =>
            {
                entity.ToTable(
                    "technology_service_offerings");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.CloudEnvironment)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.ServiceModel)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.OfferingName)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.Availability)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.MetadataJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.TechnologyDefinitionVersionId,
                            x.CloudEnvironment,
                            x.OfferingName
                        })
                    .IsUnique();

                entity.HasOne<TechnologyDefinitionVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.TechnologyDefinitionVersionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<TechnologyConnectorCapability>(
            entity =>
            {
                entity.ToTable(
                    "technology_connector_capabilities");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.ConnectorKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.CapabilityKey)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.CapabilityType)
                    .HasMaxLength(50)
                    .IsRequired();

                entity.Property(x => x.Direction)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.MinimumEdition)
                    .HasMaxLength(200);

                entity.Property(x => x.MetadataJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.TechnologyDefinitionVersionId,
                            x.ConnectorKey,
                            x.CapabilityKey
                        })
                    .IsUnique();

                entity.HasOne<TechnologyDefinitionVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.TechnologyDefinitionVersionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<TechnologyMapping>(
            entity =>
            {
                entity.ToTable(
                    "technology_mappings");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.MappingType)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.ReferenceMode)
                    .HasMaxLength(30)
                    .IsRequired();

                entity.Property(x => x.Notes)
                    .HasMaxLength(2000);

                entity.HasIndex(
                        x => new
                        {
                            x.TechnologyDefinitionVersionId,
                            x.MappingType,
                            x.TargetId,
                            x.TargetVersionId,
                            x.LogicalNodeId,
                            x.ReferenceMode
                        })
                    .IsUnique();

                entity.HasOne<TechnologyDefinitionVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.TechnologyDefinitionVersionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<AssessmentTechnology>(
            entity =>
            {
                entity.ToTable(
                    "assessment_technologies");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.DisplayNameSnapshot)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.VendorSnapshot)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.CategoryKeySnapshot)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.TypeKeySnapshot)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.CloudEnvironmentSnapshot)
                    .HasMaxLength(30);

                entity.Property(x => x.ScopeReason)
                    .HasMaxLength(2000);

                entity.Property(x => x.Notes)
                    .HasMaxLength(4000);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.AssessmentId,
                            x.TechnologyDefinitionId,
                            x.TechnologyDefinitionVersionId,
                            x.TechnologyServiceOfferingId
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.AssessmentId,
                        x.IsInScope,
                        x.IsArchived
                    });

                entity.HasOne<Assessment>()
                    .WithMany()
                    .HasForeignKey(x => x.AssessmentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<TechnologyDefinition>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.TechnologyDefinitionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<TechnologyDefinitionVersion>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.TechnologyDefinitionVersionId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<TechnologyServiceOffering>()
                    .WithMany()
                    .HasForeignKey(
                        x =>
                            x.TechnologyServiceOfferingId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<TechnologyRegistryAuditEvent>(
            entity =>
            {
                entity.ToTable(
                    "technology_registry_audit_events");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.EventType)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(x => x.MetadataJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.HasIndex(
                    x => new
                    {
                        x.TargetOrganizationId,
                        x.OccurredAtUtc
                    });

                entity.HasIndex(x => x.TechnologyDefinitionId);

                entity.HasIndex(
                    x => x.TechnologyDefinitionVersionId);

                entity.HasIndex(x => x.AssessmentTechnologyId);
            });
    }
}