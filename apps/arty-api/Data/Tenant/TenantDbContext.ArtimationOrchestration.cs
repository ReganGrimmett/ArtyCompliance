using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    public DbSet<ArtimationJob>
        ArtimationJobs =>
            Set<ArtimationJob>();

    public DbSet<ArtimationJobNodeState>
        ArtimationJobNodeStates =>
            Set<ArtimationJobNodeState>();

    public DbSet<ArtimationJobAttempt>
        ArtimationJobAttempts =>
            Set<ArtimationJobAttempt>();

    public DbSet<ArtimationJobTransition>
        ArtimationJobTransitions =>
            Set<ArtimationJobTransition>();
}