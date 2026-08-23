using Arty.Api.Data.Tenant.Workspace;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<AssessmentWorkspaceReadModel>
        AssessmentWorkspaceReadModels =>
        Set<AssessmentWorkspaceReadModel>();
}
