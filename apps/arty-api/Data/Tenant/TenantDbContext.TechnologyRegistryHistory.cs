using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    private void EnforceTechnologyRegistryInvariants()
    {
        if (ChangeTracker
            .Entries<TechnologyRegistryAuditEvent>()
            .Any(
                x =>
                    x.State ==
                        EntityState.Modified ||
                    x.State ==
                        EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Technology Registry audit history is immutable.");
        }

        foreach (
            var entry
            in ChangeTracker
                .Entries<TechnologyDefinitionVersion>()
                .Where(
                    x =>
                        x.State ==
                            EntityState.Modified ||
                        x.State ==
                            EntityState.Deleted))
        {
            var originalState =
                entry.Property(x => x.State)
                    .OriginalValue;

            if (string.Equals(
                    originalState,
                    "Published",
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Published Technology definition versions are immutable.");
            }
        }

        foreach (
            var entry
            in ChangeTracker
                .Entries<TechnologyServiceOffering>()
                .Where(
                    x =>
                        x.State ==
                            EntityState.Modified ||
                        x.State ==
                            EntityState.Deleted))
        {
            var published =
                ChangeTracker.Context
                    .Set<TechnologyDefinitionVersion>()
                    .Local
                    .FirstOrDefault(
                        x =>
                            x.Id ==
                                entry.Entity
                                    .TechnologyDefinitionVersionId);

            if (
                published is not null &&
                string.Equals(
                    published.State,
                    "Published",
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Published Technology service-offering metadata is immutable.");
            }
        }

        if (ChangeTracker
            .Entries<TechnologyMapping>()
            .Any(x => x.State == EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Technology mapping history cannot be destructively deleted.");
        }

        if (ChangeTracker
            .Entries<TechnologyConnectorCapability>()
            .Any(x => x.State == EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Technology connector capability history cannot be destructively deleted.");
        }

        if (ChangeTracker
            .Entries<AssessmentTechnology>()
            .Any(x => x.State == EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Assessment Technology scope history cannot be destructively deleted.");
        }
    }
}