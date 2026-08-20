using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<ArtimationEvidenceMaterialization>
        ArtimationEvidenceMaterializations =>
            Set<ArtimationEvidenceMaterialization>();

    public DbSet<ArtimationEvidenceOutput>
        ArtimationEvidenceOutputs =>
            Set<ArtimationEvidenceOutput>();

    public DbSet<ArtimationEvidenceMappingSnapshot>
        ArtimationEvidenceMappingSnapshots =>
            Set<ArtimationEvidenceMappingSnapshot>();
}