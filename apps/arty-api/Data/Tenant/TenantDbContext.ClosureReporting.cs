using Arty.Api.Data.Tenant.Closure;
using Arty.Api.Data.Tenant.Reporting;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<AssessmentClosureSnapshot>
        AssessmentClosureSnapshots =>
        Set<AssessmentClosureSnapshot>();

    public DbSet<AssessmentPortfolioReadModel>
        AssessmentPortfolioReadModels =>
        Set<AssessmentPortfolioReadModel>();

    public DbSet<EvidenceHealthReadModel>
        EvidenceHealthReadModels =>
        Set<EvidenceHealthReadModel>();
}
