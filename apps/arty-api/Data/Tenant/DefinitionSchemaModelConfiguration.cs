using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

internal static class DefinitionSchemaModelConfiguration
{
    public static void ConfigureDefinitionSchemaPersistence(
        this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DefinitionSchemaRegistry>(
            entity =>
            {
                entity.ToTable(
                    "definition_schema_registries");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.Key)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(x => x.Name)
                    .HasMaxLength(200)
                    .IsRequired();

                entity.Property(x => x.TargetType)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(x => x.Status)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(x => x.Description)
                    .HasMaxLength(2000);

                entity.Property(x => x.DraftSchemaJson)
                    .HasColumnType("jsonb");

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(x => x.Key)
                    .IsUnique();

                entity.HasIndex(x => x.TargetType);

                entity.HasIndex(x => x.Status);

                entity.HasMany(x => x.Versions)
                    .WithOne(x => x.Registry)
                    .HasForeignKey(
                        x =>
                            x.DefinitionSchemaRegistryId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasMany(x => x.ValueSets)
                    .WithOne(x => x.Registry)
                    .HasForeignKey(
                        x =>
                            x.DefinitionSchemaRegistryId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

        modelBuilder.Entity<DefinitionSchemaVersion>(
            entity =>
            {
                entity.ToTable(
                    "definition_schema_versions");

                entity.HasKey(x => x.Id);

                /*
                 * Composite alternate identity enables
                 * revision FKs to prove that a referenced
                 * schema version belongs to the same
                 * registry as its value set.
                 */
                entity.HasAlternateKey(
                    x => new
                    {
                        x.Id,
                        x.DefinitionSchemaRegistryId
                    });

                entity.Property(x => x.VersionNumber)
                    .IsRequired();

                entity.Property(x => x.TargetType)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(x => x.SchemaJson)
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
                            x.DefinitionSchemaRegistryId,
                            x.VersionNumber
                        })
                    .IsUnique();

                entity.HasIndex(
                        x => new
                        {
                            x.DefinitionSchemaRegistryId,
                            x.Fingerprint
                        })
                    .IsUnique();
            });

        modelBuilder.Entity<CustomFieldValueSet>(
            entity =>
            {
                entity.ToTable(
                    "custom_field_value_sets");

                entity.HasKey(x => x.Id);

                entity.HasAlternateKey(
                    x => new
                    {
                        x.Id,
                        x.DefinitionSchemaRegistryId
                    });

                entity.Property(x => x.TargetType)
                    .HasMaxLength(128)
                    .IsRequired();

                entity.Property(
                        x => x.CurrentRevisionNumber)
                    .IsRequired();

                entity.Property(x => x.ConcurrencyToken)
                    .IsConcurrencyToken()
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.DefinitionSchemaRegistryId,
                            x.TargetType,
                            x.TargetId
                        })
                    .IsUnique();

                entity.HasIndex(
                    x => new
                    {
                        x.TargetType,
                        x.TargetId
                    });
            });

        modelBuilder.Entity<CustomFieldValueRevision>(
            entity =>
            {
                entity.ToTable(
                    "custom_field_value_revisions");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.RevisionNumber)
                    .IsRequired();

                entity.Property(x => x.ValuesJson)
                    .HasColumnType("jsonb")
                    .IsRequired();

                entity.Property(x => x.ValuesHash)
                    .HasMaxLength(64)
                    .IsFixedLength()
                    .IsRequired();

                entity.Property(x => x.ChangeReason)
                    .HasMaxLength(2000);

                entity.Property(x => x.AccessPath)
                    .HasMaxLength(50);

                entity.Property(x => x.Designation)
                    .HasMaxLength(50);

                entity.Property(x => x.CreatedAtUtc)
                    .IsRequired();

                entity.HasIndex(
                        x => new
                        {
                            x.CustomFieldValueSetId,
                            x.RevisionNumber
                        })
                    .IsUnique();

                entity.HasIndex(
                    x =>
                        x.DefinitionSchemaVersionId);

                entity.HasIndex(x => x.CreatedAtUtc);

                entity.HasIndex(x => x.ChangedByUserId);

                entity.HasOne(x => x.ValueSet)
                    .WithMany(x => x.Revisions)
                    .HasForeignKey(
                        x => new
                        {
                            x.CustomFieldValueSetId,
                            x.DefinitionSchemaRegistryId
                        })
                    .HasPrincipalKey(
                        x => new
                        {
                            x.Id,
                            x.DefinitionSchemaRegistryId
                        })
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.SchemaVersion)
                    .WithMany(x => x.ValueRevisions)
                    .HasForeignKey(
                        x => new
                        {
                            x.DefinitionSchemaVersionId,
                            x.DefinitionSchemaRegistryId
                        })
                    .HasPrincipalKey(
                        x => new
                        {
                            x.Id,
                            x.DefinitionSchemaRegistryId
                        })
                    .OnDelete(DeleteBehavior.Restrict);
            });
    }
}