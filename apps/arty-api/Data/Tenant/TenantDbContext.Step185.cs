using Microsoft.EntityFrameworkCore;
using Arty.Api.Data.Tenant.Deployment;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<TenantDeploymentRequest> TenantDeploymentRequests { get; set; } = null!;

    public DbSet<TenantDeploymentHistory> TenantDeploymentHistory { get; set; } = null!;
}