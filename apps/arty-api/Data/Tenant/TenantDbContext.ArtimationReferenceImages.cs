using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<ArtimationReferenceImageAsset> ArtimationReferenceImages => Set<ArtimationReferenceImageAsset>();
    public DbSet<ArtimationRecipeReferenceImageBinding> ArtimationRecipeReferenceImageBindings => Set<ArtimationRecipeReferenceImageBinding>();
    private void EnforceArtimationReferenceImageHistory()
    {
        if (ChangeTracker.Entries<ArtimationRecipeReferenceImageBinding>().Any(value =>
            value.State is EntityState.Modified or EntityState.Deleted)) throw ImageHistoryInvalid();
        foreach (var entry in ChangeTracker.Entries<ArtimationReferenceImageAsset>())
        {
            if (entry.State == EntityState.Deleted) throw ImageHistoryInvalid();
            if (entry.State != EntityState.Modified) continue;
            var previous = (ArtimationReferenceImageAsset)entry.OriginalValues.ToObject();
            var current = entry.Entity;
            var mutable = new HashSet<string>
            {
                nameof(current.ProviderSessionId), nameof(current.ProviderETag), nameof(current.ObjectVersion),
                nameof(current.State), nameof(current.ConcurrencyToken), nameof(current.CompletedAtUtc)
            };
            if (entry.Properties.Any(value => value.IsModified && !mutable.Contains(value.Metadata.Name)) ||
                previous.State is "Ready" or "Aborted" || current.ConcurrencyToken == previous.ConcurrencyToken ||
                previous.ProviderSessionId is not null && previous.ProviderSessionId != current.ProviderSessionId ||
                previous.ProviderETag is not null && previous.ProviderETag != current.ProviderETag ||
                previous.ObjectVersion is not null && previous.ObjectVersion != current.ObjectVersion)
                throw ImageHistoryInvalid();
            var valid = previous.State switch
            {
                "Created" => current.State is "Uploading" or "Aborted",
                "Uploading" => current.State is "Completing" or "Aborted",
                "Completing" => current.State is "Ready" or "Aborted",
                _ => false
            };
            if (!valid || (current.State == "Ready") != current.CompletedAtUtc.HasValue) throw ImageHistoryInvalid();
        }
    }
    private static InvalidOperationException ImageHistoryInvalid() =>
        new("Reference-image ownership, content, storage and terminal history are immutable.");
}