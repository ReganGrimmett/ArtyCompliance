using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    private void
        EnforceArtimationOrchestrationHistoryInvariants()
    {
        RejectArtimationJobDeletion();
        RejectArtimationJobIdentityMutation();
        RejectTerminalArtimationJobReactivation();
        RejectArtimationAttemptDeletion();
        RejectArtimationAttemptIdentityMutation();
        RejectArtimationTransitionMutation();
    }

    private void RejectArtimationJobDeletion()
    {
        if (
            ChangeTracker
                .Entries<ArtimationJob>()
                .Any(
                    entry =>
                        entry.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Artimation jobs cannot be deleted.");
        }
    }

    private void RejectArtimationJobIdentityMutation()
    {
        foreach (
            var entry
            in ChangeTracker
                .Entries<ArtimationJob>()
                .Where(
                    value =>
                        value.State ==
                            EntityState.Modified))
        {
            if (
                entry.Property(
                        value =>
                            value.ExecutionBindingId)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.ExecutionId)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.CorrelationId)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.TargetOrganizationId)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.AssessmentId)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.IdempotencyKey)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.BindingFingerprint)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.RunnerType)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.CloudEnvironment)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.MaxAttempts)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.RetryBaseDelaySeconds)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.TimeoutSeconds)
                    .IsModified)
            {
                throw new InvalidOperationException(
                    "Artimation job identity and execution policy are immutable after queueing.");
            }
        }
    }

    private void
        RejectTerminalArtimationJobReactivation()
    {
        foreach (
            var entry
            in ChangeTracker
                .Entries<ArtimationJob>()
                .Where(
                    value =>
                        value.State ==
                            EntityState.Modified))
        {
            var original =
                entry.Property(
                        value => value.State)
                    .OriginalValue;

            if (
                ArtimationJobStates.IsTerminal(
                    original) &&
                !string.Equals(
                    original,
                    entry.Entity.State,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Terminal Artimation jobs cannot be reactivated or rewritten.");
            }
        }
    }

    private void RejectArtimationAttemptDeletion()
    {
        if (
            ChangeTracker
                .Entries<ArtimationJobAttempt>()
                .Any(
                    entry =>
                        entry.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Artimation job attempts cannot be deleted.");
        }
    }

    private void RejectArtimationAttemptIdentityMutation()
    {
        foreach (
            var entry
            in ChangeTracker
                .Entries<ArtimationJobAttempt>()
                .Where(
                    value =>
                        value.State ==
                            EntityState.Modified))
        {
            if (
                entry.Property(value => value.JobId)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.AttemptNumber)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.RunnerInstanceId)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.RunnerApplicationVersion)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.RunnerBuildSha256)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.LeaseToken)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.LeaseAcquiredAtUtc)
                    .IsModified)
            {
                throw new InvalidOperationException(
                    "Artimation attempt identity, runner provenance, and initial lease identity are immutable.");
            }
        }
    }

    private void RejectArtimationTransitionMutation()
    {
        if (
            ChangeTracker
                .Entries<ArtimationJobTransition>()
                .Any(
                    entry =>
                        entry.State ==
                            EntityState.Modified ||
                        entry.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Artimation job transition history is append only.");
        }
    }
}