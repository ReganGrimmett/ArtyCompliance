using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<OrganizationArtifactObjectiveMapping>
        OrganizationArtifactObjectiveMappings =>
            Set<OrganizationArtifactObjectiveMapping>();

    public DbSet<OrganizationArtifactConfiguration>
        OrganizationArtifactConfigurations =>
            Set<OrganizationArtifactConfiguration>();
}
