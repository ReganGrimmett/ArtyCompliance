using Arty.Api.Data.Authority;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data;

public partial class ArtyDbContext
{
    public DbSet<OrganizationDataInstance>
        OrganizationDataInstances =>
            Set<OrganizationDataInstance>();

    public DbSet<OrganizationAuthorityState>
        OrganizationAuthorityStates =>
            Set<OrganizationAuthorityState>();

    public DbSet<OrganizationAuthorityTransition>
        OrganizationAuthorityTransitions =>
            Set<OrganizationAuthorityTransition>();

    public DbSet<OrganizationAuthorityTransitionEvent>
        OrganizationAuthorityTransitionEvents =>
            Set<OrganizationAuthorityTransitionEvent>();

    public DbSet<OrganizationReplicaCheckpoint>
        OrganizationReplicaCheckpoints =>
            Set<OrganizationReplicaCheckpoint>();

    public override int SaveChanges(
        bool acceptAllChangesOnSuccess)
    {
        EnforceStep181ImmutableHistory();

        return base.SaveChanges(
            acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        EnforceStep181ImmutableHistory();

        return base.SaveChangesAsync(
            acceptAllChangesOnSuccess,
            cancellationToken);
    }

    private void EnforceStep181ImmutableHistory()
    {
        EnforceStep182ImmutableHistory();
        EnforceArtimationRunnerWorkloadHistory();
        EnforceArtimationRunBatchHistory();

        if (
            ChangeTracker
                .Entries<
                    OrganizationAuthorityTransitionEvent>()
                .Any(
                    entry =>
                        entry.State ==
                            EntityState.Modified ||
                        entry.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Authority transition event history is immutable.");
        }

        if (
            ChangeTracker
                .Entries<
                    OrganizationReplicaCheckpoint>()
                .Any(
                    entry =>
                        entry.State ==
                            EntityState.Modified ||
                        entry.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Replica checkpoint history is immutable.");
        }
    }
}