using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    private void EnforceArtimationHistoryInvariants()
    {
        if (ChangeTracker.Entries<ArtifactArtimationOrigin>().Any(entry =>
            entry.State is EntityState.Modified or EntityState.Deleted ||
            (entry.State == EntityState.Added && (entry.Entity.ArtifactDefinitionId == Guid.Empty ||
             entry.Entity.ArtifactId == Guid.Empty || entry.Entity.TargetOrganizationId == Guid.Empty ||
             entry.Entity.CreatedByUserId == Guid.Empty || entry.Entity.ActorOrganizationId != entry.Entity.TargetOrganizationId))))
            throw new InvalidOperationException("Artifact Artimation origins are immutable nonempty authorization records.");
        EnforceArtimationOrchestrationHistoryInvariants();
        EnforceArtimationRunAdmissionHistory();
        EnforceArtimationRunBatchIntentHistory();
        EnforceArtimationRunScheduleHistory();
        EnforceArtimationScheduleWorkerHistory();
        EnforceArtimationRunScheduleOccurrenceHistory();
        EnforceArtimationRecordingHistoryInvariants();
        EnforceArtimationRecipeTestHistory();
        EnforceArtimationReferenceImageHistory();
        EnforceArtimationEvidenceHistoryInvariants();
        EnforceArtimationInvocationOutputHistory();
        EnforceArtifactStorageAdmissionHistory();
        RejectArtimationVersionMutation();
        RejectArtimationConnectionVersionMutation();
        RejectArtimationExecutionBindingMutation();
        RejectArtimationAuditMutation();
        RejectArtimationDefinitionDeletion();
        RejectPublishedArtimationIdentityMutation();
        RejectRetiredArtimationReactivation();
        RejectArtimationConnectionDeletion();
        RejectPublishedConnectionIdentityMutation();
        RejectRetiredConnectionReactivation();
    }

    private void RejectArtimationVersionMutation()
    {
        if (
            ChangeTracker
                .Entries<ArtimationVersion>()
                .Any(
                    entry =>
                        entry.State ==
                            EntityState.Modified ||
                        entry.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Published Artimation recipe versions are immutable.");
        }
    }

    private void RejectArtimationConnectionVersionMutation()
    {
        if (
            ChangeTracker
                .Entries<ArtimationConnectionVersion>()
                .Any(
                    entry =>
                        entry.State ==
                            EntityState.Modified ||
                        entry.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Published Artimation connection versions are immutable.");
        }
    }

    private void RejectArtimationExecutionBindingMutation()
    {
        if (
            ChangeTracker
                .Entries<ArtimationExecutionBinding>()
                .Any(
                    entry =>
                        entry.State ==
                            EntityState.Modified ||
                        entry.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Artimation execution bindings are immutable authorization records.");
        }
    }

    private void RejectArtimationAuditMutation()
    {
        if (
            ChangeTracker
                .Entries<ArtimationAuditEvent>()
                .Any(
                    entry =>
                        entry.State ==
                            EntityState.Modified ||
                        entry.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Artimation audit history is append only.");
        }
    }

    private void RejectArtimationDefinitionDeletion()
    {
        if (
            ChangeTracker
                .Entries<ArtimationDefinition>()
                .Any(
                    entry =>
                        entry.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Artimation Definitions cannot be deleted. Retire the definition instead.");
        }
    }

    private void RejectPublishedArtimationIdentityMutation()
    {
        foreach (
            var entry
            in ChangeTracker
                .Entries<ArtimationDefinition>()
                .Where(
                    entry =>
                        entry.State ==
                            EntityState.Modified))
        {
            if (
                !entry.Property(
                        value =>
                            value.CurrentPublishedVersionNumber)
                    .OriginalValue
                    .HasValue)
            {
                continue;
            }

            if (
                entry.Property(value => value.Key)
                    .IsModified ||
                entry.Property(value => value.SourceType)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.OwnerOrganizationId)
                    .IsModified)
            {
                throw new InvalidOperationException(
                    "Published Artimation Definition identity and ownership cannot be changed.");
            }
        }
    }

    private void RejectRetiredArtimationReactivation()
    {
        foreach (
            var entry
            in ChangeTracker
                .Entries<ArtimationDefinition>()
                .Where(
                    entry =>
                        entry.State ==
                            EntityState.Modified))
        {
            if (
                string.Equals(
                    entry.Property(value => value.Status)
                        .OriginalValue,
                    "Retired",
                    StringComparison.Ordinal) &&
                !string.Equals(
                    entry.Entity.Status,
                    "Retired",
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Retired Artimation Definitions cannot be reactivated.");
            }
        }
    }

    private void RejectArtimationConnectionDeletion()
    {
        if (
            ChangeTracker
                .Entries<ArtimationConnection>()
                .Any(
                    entry =>
                        entry.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Artimation Connections cannot be deleted. Retire the connection instead.");
        }
    }

    private void RejectPublishedConnectionIdentityMutation()
    {
        foreach (
            var entry
            in ChangeTracker
                .Entries<ArtimationConnection>()
                .Where(
                    entry =>
                        entry.State ==
                            EntityState.Modified))
        {
            if (
                !entry.Property(
                        value =>
                            value.CurrentPublishedVersionNumber)
                    .OriginalValue
                    .HasValue)
            {
                continue;
            }

            if (
                entry.Property(value => value.Key)
                    .IsModified ||
                entry.Property(value => value.ServiceType)
                    .IsModified ||
                entry.Property(
                        value =>
                            value.TargetOrganizationId)
                    .IsModified)
            {
                throw new InvalidOperationException(
                    "Published Artimation Connection identity, service, and target cannot be changed.");
            }
        }
    }

    private void RejectRetiredConnectionReactivation()
    {
        foreach (
            var entry
            in ChangeTracker
                .Entries<ArtimationConnection>()
                .Where(
                    entry =>
                        entry.State ==
                            EntityState.Modified))
        {
            if (
                string.Equals(
                    entry.Property(value => value.Status)
                        .OriginalValue,
                    "Retired",
                    StringComparison.Ordinal) &&
                !string.Equals(
                    entry.Entity.Status,
                    "Retired",
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Retired Artimation Connections cannot be reactivated.");
            }
        }
    }
}