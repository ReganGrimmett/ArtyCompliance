using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<ArtimationDefinition>
        ArtimationDefinitions =>
            Set<ArtimationDefinition>();

    public DbSet<ArtimationVersion>
        ArtimationVersions =>
            Set<ArtimationVersion>();

    public DbSet<ArtimationConnection>
        ArtimationConnections =>
            Set<ArtimationConnection>();

    public DbSet<ArtimationConnectionVersion>
        ArtimationConnectionVersions =>
            Set<ArtimationConnectionVersion>();

    public DbSet<ArtimationExecutionBinding>
        ArtimationExecutionBindings =>
            Set<ArtimationExecutionBinding>();

    public DbSet<ArtimationAuditEvent>
        ArtimationAuditEvents =>
            Set<ArtimationAuditEvent>();
}