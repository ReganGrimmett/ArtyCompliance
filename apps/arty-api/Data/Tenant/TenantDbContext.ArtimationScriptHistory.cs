using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    private void
        EnforceArtimationScriptHistoryInvariants()
    {
        if (
            ChangeTracker
                .Entries<ArtimationScriptDefinition>()
                .Any(
                    entry =>
                        entry.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Artimation Script definitions are retired, never deleted.");
        }

        RejectArtimationScriptImmutableMutation<
            ArtimationScriptVersion>(
                "Published Artimation Script versions are immutable.");

        RejectArtimationScriptImmutableMutation<
            ArtimationScriptValidationSnapshot>(
                "Artimation Script validation snapshots are immutable.");

        RejectArtimationScriptImmutableMutation<
            ArtimationScriptTestSnapshot>(
                "Artimation Script test snapshots are immutable.");
    }

    private void
        RejectArtimationScriptImmutableMutation<TEntity>(
            string message)
        where TEntity : class
    {
        if (
            ChangeTracker
                .Entries<TEntity>()
                .Any(
                    entry =>
                        entry.State ==
                            EntityState.Modified ||
                        entry.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                message);
        }
    }
}