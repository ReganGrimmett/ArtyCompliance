using Arty.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data;

public partial class ArtyDbContext
{
    public DbSet<ArtimationRunnerWorkloadBinding> ArtimationRunnerWorkloadBindings => Set<ArtimationRunnerWorkloadBinding>();

    private void EnforceArtimationRunnerWorkloadHistory()
    {
        ChangeTracker.DetectChanges();
        foreach (var entry in ChangeTracker.Entries<ArtimationRunnerWorkloadBinding>())
        {
            if (entry.State == EntityState.Deleted)
                throw new InvalidOperationException("Runner workload enrollment history cannot be deleted.");
            if (entry.State == EntityState.Added && (entry.Entity.RunnerRegistrationId == Guid.Empty ||
                entry.Entity.TenantId == Guid.Empty || entry.Entity.ServicePrincipalObjectId == Guid.Empty ||
                entry.Entity.ApplicationId == Guid.Empty || string.IsNullOrWhiteSpace(entry.Entity.AuthorityProfileKey) ||
                string.IsNullOrWhiteSpace(entry.Entity.Issuer) || entry.Entity.OrganizationIdentityProviderId == Guid.Empty))
                throw new InvalidOperationException("Runner workload enrollment identity is required.");
            if (entry.State != EntityState.Modified) continue;
            if (entry.Properties.Any(property => property.IsModified && property.Metadata.Name is not
                    (nameof(ArtimationRunnerWorkloadBinding.IsEnabled) or nameof(ArtimationRunnerWorkloadBinding.DisabledAtUtc) or
                    nameof(ArtimationRunnerWorkloadBinding.ConcurrencyToken))))
                throw new InvalidOperationException("Runner workload enrollment identity is immutable.");
            if (!(bool)entry.Property(nameof(ArtimationRunnerWorkloadBinding.IsEnabled)).OriginalValue! ||
                entry.Entity.IsEnabled || !entry.Entity.DisabledAtUtc.HasValue)
                throw new InvalidOperationException("A disabled runner workload enrollment cannot be repurposed or reactivated.");
        }
    }
}