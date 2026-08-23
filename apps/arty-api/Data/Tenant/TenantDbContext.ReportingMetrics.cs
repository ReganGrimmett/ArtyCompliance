using Microsoft.EntityFrameworkCore;
using Arty.Api.Data.Tenant.Reporting;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<ProviderMetricsReadModel>
        ProviderMetricsReadModels =>
            Set<ProviderMetricsReadModel>();

    public DbSet<OrganizationMetricsReadModel>
        OrganizationMetricsReadModels =>
            Set<OrganizationMetricsReadModel>();
}

