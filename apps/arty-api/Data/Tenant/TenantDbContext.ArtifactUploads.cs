using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<ArtifactUploadSession>
        ArtifactUploadSessions =>
            Set<ArtifactUploadSession>();

    public DbSet<ArtifactUploadPart>
        ArtifactUploadParts =>
            Set<ArtifactUploadPart>();
}