using Arty.Api.Data.Tenant.Assurance;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<AssessmentAssuranceReview>
        AssessmentAssuranceReviews =>
            Set<AssessmentAssuranceReview>();

    public DbSet<AssessmentAssuranceObservation>
        AssessmentAssuranceObservations =>
            Set<AssessmentAssuranceObservation>();

    public DbSet<AssessmentAssuranceComment>
        AssessmentAssuranceComments =>
            Set<AssessmentAssuranceComment>();

    public DbSet<AssessmentAssuranceHistory>
        AssessmentAssuranceHistory =>
            Set<AssessmentAssuranceHistory>();
}