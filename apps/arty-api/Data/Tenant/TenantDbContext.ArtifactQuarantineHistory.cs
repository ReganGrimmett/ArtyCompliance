using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    private void EnforceArtifactQuarantineInvariants()
    {
        RejectStorageTransitionMutation();

        RejectTerminalMalwareScanMutation();

        RejectUnauditedStorageStateMutation();
    }

    private void RejectStorageTransitionMutation()
    {
        if (ChangeTracker
            .Entries<ArtifactStorageStateTransition>()
            .Any(
                x =>
                    x.State ==
                        EntityState.Modified ||
                    x.State ==
                        EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Artifact storage-state transition history is immutable.");
        }
    }

    private void RejectTerminalMalwareScanMutation()
    {
        if (ChangeTracker
            .Entries<ArtifactMalwareScan>()
            .Any(
                x => x.State ==
                    EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Artifact malware scan history cannot be deleted.");
        }

        foreach (
            var entry
            in ChangeTracker
                .Entries<ArtifactMalwareScan>()
                .Where(
                    x =>
                        x.State ==
                            EntityState.Modified))
        {
            var originalStatus =
                entry.Property(x => x.Status)
                    .OriginalValue;

            if (ArtifactMalwareScanStates
                .IsTerminal(originalStatus))
            {
                throw new InvalidOperationException(
                    "Terminal Artifact malware scan results are immutable.");
            }

            if (
                entry.Property(x => x.OrganizationId)
                    .IsModified ||
                entry.Property(x => x.AssessmentId)
                    .IsModified ||
                entry.Property(x => x.ArtifactId)
                    .IsModified ||
                entry.Property(x => x.ArtifactVersionId)
                    .IsModified ||
                entry.Property(x => x.AttemptNumber)
                    .IsModified)
            {
                throw new InvalidOperationException(
                    "Artifact malware scan identity is immutable.");
            }
        }
    }

    private void RejectUnauditedStorageStateMutation()
    {
        foreach (
            var entry
            in ChangeTracker
                .Entries<ArtifactVersion>()
                .Where(
                    x =>
                        x.State ==
                            EntityState.Modified &&
                        x.Property(y => y.StorageState)
                            .IsModified))
        {
            var fromState =
                entry.Property(x => x.StorageState)
                    .OriginalValue;

            var toState =
                entry.Entity.StorageState;

            var transitionExists =
                ChangeTracker
                    .Entries<ArtifactStorageStateTransition>()
                    .Any(
                        x =>
                            x.State ==
                                EntityState.Added &&
                            x.Entity.ArtifactVersionId ==
                                entry.Entity.Id &&
                            string.Equals(
                                x.Entity.FromState,
                                fromState,
                                StringComparison.Ordinal) &&
                            string.Equals(
                                x.Entity.ToState,
                                toState,
                                StringComparison.Ordinal));

            if (!transitionExists)
            {
                throw new InvalidOperationException(
                    "Artifact storage state cannot change without an immutable attributed transition.");
            }
        }
    }
}