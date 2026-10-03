using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<ArtimationScriptDefinition>
        ArtimationScriptDefinitions =>
            Set<ArtimationScriptDefinition>();

    public DbSet<ArtimationScriptVersion>
        ArtimationScriptVersions =>
            Set<ArtimationScriptVersion>();

    public DbSet<ArtimationScriptValidationSnapshot>
        ArtimationScriptValidationSnapshots =>
            Set<ArtimationScriptValidationSnapshot>();

    public DbSet<ArtimationScriptTestSnapshot>
        ArtimationScriptTestSnapshots =>
            Set<ArtimationScriptTestSnapshot>();
}