using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Dashboard;

public sealed class DashboardQueries
{
    public IQueryable<Entities.Assessment> Assessments(
        TenantDbContext db)
    {
        return db.Assessments
            .AsNoTracking();
    }

    public IQueryable<Entities.Artifact> Artifacts(
        TenantDbContext db)
    {
        return db.Artifacts
            .AsNoTracking();
    }
}
