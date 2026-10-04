using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    private void RejectInvalidArtimationAttemptClaimRequestPin()
    {
        foreach (var entry in ChangeTracker.Entries<ArtimationJobAttempt>()
            .Where(value => value.State is EntityState.Added or EntityState.Modified))
        {
            var attempt = entry.Entity;
            if (attempt.WorkloadClaimRequestId is null && attempt.WorkloadClaimRequestFingerprint is null) continue;
            if (attempt.WorkloadClaimRequestId is null || attempt.WorkloadClaimRequestId == Guid.Empty ||
                attempt.WorkloadClaimRequestFingerprint is not { Length: 64 } fingerprint ||
                fingerprint.Any(value => value is not (>= '0' and <= '9') and not (>= 'a' and <= 'f')) ||
                attempt.WorkloadBindingId is null || attempt.WorkloadIdentityFingerprint is null)
                throw new InvalidOperationException("Artimation claim request provenance must be complete and belong to the original workload pin.");
        }
    }
}