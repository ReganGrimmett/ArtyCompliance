using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public override int SaveChanges(
        bool acceptAllChangesOnSuccess)
    {
        if (RequiresArtifactEvidencePackageFence()) return SaveArtifactEvidencePackages(acceptAllChangesOnSuccess);

        EnforceDefinitionHistoryInvariants();

        return base.SaveChanges(
            acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        if (RequiresArtifactEvidencePackageFence()) return SaveArtifactEvidencePackagesAsync(acceptAllChangesOnSuccess, cancellationToken);

        EnforceDefinitionHistoryInvariants();

        return base.SaveChangesAsync(
            acceptAllChangesOnSuccess,
            cancellationToken);
    }

    private void EnforceDefinitionHistoryInvariants()
    {
        ChangeTracker.DetectChanges();

        EnforceArtifactDefinitionHistoryInvariants();

        EnforceArtimationScriptHistoryInvariants();
        EnforceStep183CalendarHistoryInvariants();
        EnforceStep184ReadinessInvariants();
        EnforceArtimationHistoryInvariants();

        RejectPublishedVersionMutation();
        RejectValueRevisionMutation();
        RejectRegistryDeletion();
        RejectPublishedRegistryIdentityMutation();
        RejectRetiredRegistryReactivation();
        RejectValueSetDeletionOrRetargeting();
        EnforceStep180HistoryInvariants();
    }

    private void RejectPublishedVersionMutation()
    {
        var invalid =
            ChangeTracker
                .Entries<DefinitionSchemaVersion>()
                .FirstOrDefault(
                    x =>
                        x.State ==
                            EntityState.Modified ||
                        x.State ==
                            EntityState.Deleted);

        if (invalid is not null)
        {
            throw new InvalidOperationException(
                "Published definition schema versions are immutable.");
        }
    }

    private void RejectValueRevisionMutation()
    {
        var invalid =
            ChangeTracker
                .Entries<CustomFieldValueRevision>()
                .FirstOrDefault(
                    x =>
                        x.State ==
                            EntityState.Modified ||
                        x.State ==
                            EntityState.Deleted);

        if (invalid is not null)
        {
            throw new InvalidOperationException(
                "Custom field value revisions are immutable.");
        }
    }

    private void RejectRegistryDeletion()
    {
        if (ChangeTracker
            .Entries<DefinitionSchemaRegistry>()
            .Any(
                x =>
                    x.State ==
                    EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Definition schema registries cannot be deleted. Retire the registry instead.");
        }
    }

    private void RejectPublishedRegistryIdentityMutation()
    {
        foreach (
            var entry
            in ChangeTracker
                .Entries<DefinitionSchemaRegistry>()
                .Where(
                    x =>
                        x.State ==
                        EntityState.Modified))
        {
            var publishedVersion =
                entry.Property(
                        x =>
                            x.CurrentPublishedVersionNumber)
                    .OriginalValue;

            if (!publishedVersion.HasValue)
            {
                continue;
            }

            if (entry.Property(x => x.Key)
                    .IsModified ||
                entry.Property(x => x.TargetType)
                    .IsModified)
            {
                throw new InvalidOperationException(
                    "Published definition schema identity cannot be changed.");
            }
        }
    }

    private void RejectRetiredRegistryReactivation()
    {
        foreach (
            var entry
            in ChangeTracker
                .Entries<DefinitionSchemaRegistry>()
                .Where(
                    x =>
                        x.State ==
                        EntityState.Modified))
        {
            var originalStatus =
                entry.Property(x => x.Status)
                    .OriginalValue;

            if (!string.Equals(
                    originalStatus,
                    "Retired",
                    StringComparison.Ordinal))
            {
                continue;
            }

            if (!string.Equals(
                    entry.Entity.Status,
                    "Retired",
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Retired definition schema registries cannot be reactivated.");
            }
        }
    }

    private void RejectValueSetDeletionOrRetargeting()
    {
        foreach (
            var entry
            in ChangeTracker
                .Entries<CustomFieldValueSet>())
        {
            if (entry.State ==
                EntityState.Deleted)
            {
                throw new InvalidOperationException(
                    "Custom field value sets cannot be deleted because revision history must be preserved.");
            }

            if (entry.State !=
                EntityState.Modified)
            {
                continue;
            }

            if (entry.Property(
                        x =>
                            x.DefinitionSchemaRegistryId)
                    .IsModified ||
                entry.Property(x => x.TargetType)
                    .IsModified ||
                entry.Property(x => x.TargetId)
                    .IsModified)
            {
                throw new InvalidOperationException(
                    "Custom field value sets cannot be moved to another schema or target.");
            }
        }
    }
}