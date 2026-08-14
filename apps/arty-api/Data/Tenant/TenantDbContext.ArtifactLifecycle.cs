using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<ArtifactLifecycleEvent>
        ArtifactLifecycleEvents =>
            Set<ArtifactLifecycleEvent>();

    public DbSet<AssessmentArtifactVersionBinding>
        AssessmentArtifactVersionBindings =>
            Set<AssessmentArtifactVersionBinding>();
}