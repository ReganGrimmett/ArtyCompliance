using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    // STEP241D5EC_REVIEW_HISTORY
    public DbSet<ArtimationHumanReviewRequest> ArtimationHumanReviewRequests =>
        Set<ArtimationHumanReviewRequest>();
    public DbSet<ArtimationHumanReviewDecision> ArtimationHumanReviewDecisions =>
        Set<ArtimationHumanReviewDecision>();

    private void EnforceArtimationHumanReviewHistoryInvariants()
    {
        foreach (var entry in ChangeTracker.Entries<ArtimationHumanReviewRequest>())
        {
            if (entry.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("Human-review requests are append-only immutable history.");
            if (entry.State == EntityState.Added)
                ArtimationHumanReviewRecords.Validate(entry.Entity);
        }
        foreach (var entry in ChangeTracker.Entries<ArtimationHumanReviewDecision>())
        {
            if (entry.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("Human-review decisions are append-only immutable history.");
            if (entry.State == EntityState.Added)
                ArtimationHumanReviewRecords.Validate(entry.Entity);
        }
    }
}
