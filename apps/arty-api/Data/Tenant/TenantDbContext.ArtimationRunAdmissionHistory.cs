using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<ArtimationRunAdmission> ArtimationRunAdmissions => Set<ArtimationRunAdmission>();
    private void EnforceArtimationRunAdmissionHistory()
    {
        if (ChangeTracker.Entries<ArtimationRunAdmission>().Any(value =>
            value.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Artimation run admission receipts are immutable.");
    }
}