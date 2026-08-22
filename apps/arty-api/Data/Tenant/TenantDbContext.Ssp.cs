using Arty.Api.Data.Tenant.Ssp;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<AssessmentSystemSecurityPlan>
        AssessmentSystemSecurityPlans =>
            Set<AssessmentSystemSecurityPlan>();
}