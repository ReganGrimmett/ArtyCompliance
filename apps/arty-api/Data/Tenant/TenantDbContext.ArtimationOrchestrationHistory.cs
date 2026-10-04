using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    private void
        EnforceArtimationOrchestrationHistoryInvariants()
    {
        EnforceArtimationHumanReviewHistoryInvariants();
        EnforceArtimationInvocationHistoryInvariants();
        RejectArtimationJobDeletion();
        RejectArtimationJobIdentityMutation();
        RejectArtimationJobPlanMutation();
        RejectArtimationNodeStateDeletion();
        RejectArtimationNodeStateIdentityMutation();
        RejectTerminalArtimationJobReactivation();
        RejectArtimationAttemptDeletion();
        RejectArtimationAttemptIdentityMutation();
        RejectInvalidArtimationAttemptWorkloadPin();
        RejectInvalidArtimationAttemptClaimRequestPin();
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
                entry.Property(value => value.WorkloadBindingId).IsModified ||
                entry.Property(value => value.WorkloadIdentityFingerprint).IsModified ||
                entry.Property(value => value.WorkloadClaimRequestId).IsModified ||
                entry.Property(value => value.WorkloadClaimRequestFingerprint).IsModified ||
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

    private void RejectInvalidArtimationAttemptWorkloadPin()
    {
        foreach (var entry in ChangeTracker.Entries<ArtimationJobAttempt>()
            .Where(value => value.State is EntityState.Added or EntityState.Modified))
        {
            var attempt = entry.Entity;
            if (attempt.WorkloadBindingId is null && attempt.WorkloadIdentityFingerprint is null) continue;
            if (attempt.WorkloadBindingId is null || attempt.WorkloadBindingId == Guid.Empty ||
                attempt.WorkloadIdentityFingerprint is not { Length: 64 } fingerprint ||
                fingerprint.Any(value => value is not (>= '0' and <= '9') and not (>= 'a' and <= 'f')))
                throw new InvalidOperationException("Artimation attempt workload provenance must be a complete immutable pin.");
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

    private void RejectArtimationJobPlanMutation()
    {
        foreach (
            var entry in
            ChangeTracker
                .Entries<ArtimationJob>()
                .Where(
                    value =>
                        value.State ==
                            EntityState.Modified))
        {
            if (
                entry.Property(
                        value =>
                            value.ExecutablePlanSchemaVersion)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.ExecutablePlanJson)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.ExecutablePlanFingerprint)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.WorkflowCompatibilityMode)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.SchedulingContractVersion)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.SchedulingLimitsJson)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.InitialVariablesJson)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.ExecutionContractFingerprint)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.RuntimeContextFingerprint)
                    .IsModified)
            {
                throw new InvalidOperationException(
                    "Artimation job executable plan and scheduling runtime context are immutable.");
            }
        }
    }

    private void RejectArtimationNodeStateDeletion()
    {
        if (
            ChangeTracker
                .Entries<ArtimationJobNodeState>()
                .Any(
                    value =>
                        value.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Artimation workflow node state cannot be deleted.");
        }
    }

    private void RejectArtimationNodeStateIdentityMutation()
    {
        foreach (
            var entry in
            ChangeTracker
                .Entries<ArtimationJobNodeState>()
                .Where(
                    value =>
                        value.State ==
                            EntityState.Modified))
        {
            if (
                entry.Property(
                        value =>
                            value.JobId)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.NodeId)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.NodeType)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.CreatedAtUtc)
                    .IsModified)
            {
                throw new InvalidOperationException(
                    "Artimation workflow node identity is immutable.");
            }
        }
    }}
