using Arty.Api.Data.Tenant.Workspace;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public static class WorkspaceModelConfiguration
{
    public static void Configure(
        this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AssessmentWorkspaceReadModel>(
            entity =>
            {
                entity.HasKey(
                    x => x.AssessmentId);
            });
    }
}
