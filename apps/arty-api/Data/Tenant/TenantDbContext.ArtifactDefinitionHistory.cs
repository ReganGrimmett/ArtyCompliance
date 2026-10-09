using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    private readonly HashSet<Guid>
        _authorizedArtifactDefinitionDraftDeletions =
            new();

    internal void AuthorizeArtifactDefinitionDraftDeletion(
        Guid artifactDefinitionId)
    {
        if (artifactDefinitionId == Guid.Empty)
        {
            throw new ArgumentException(
                "Artifact Definition identifier is required.",
                nameof(artifactDefinitionId));
        }

        _authorizedArtifactDefinitionDraftDeletions.Add(
            artifactDefinitionId);
    }
    private void EnforceArtifactDefinitionHistoryInvariants()
    {
        RejectArtifactDefinitionVersionMutation();
        RejectArtifactDefinitionMappingMutation();
        RejectArtifactDefinitionRelationshipMutation();
        RejectArtifactDefinitionDeletion();
        RejectPublishedArtifactDefinitionIdentityMutation();
        RejectRetiredArtifactDefinitionReactivation();
        RejectAssessmentRequirementRetargeting();
        RejectArtifactDefinitionAuditMutation();
        RejectArtifactRelationshipHistoryMutation();
        RejectArtifactLifecycleHistoryMutation();
        RejectArtifactUploadHistoryMutation();
        EnforceOrganizationArtifactRichTextAttachmentInvariants();
        EnforceGovernedRichTextCollaborationInvariants();
        EnforceAssessmentWorkflowInvariants();
        EnforceArtifactQuarantineInvariants();
        EnforceArtifactEvidencePackageHistory();
        EnforceTechnologyRegistryInvariants();

    }

    private void RejectArtifactDefinitionVersionMutation()
    {
        if (ChangeTracker
            .Entries<ArtifactDefinitionVersion>()
            .Any(
                x =>
                    x.State ==
                        EntityState.Modified ||
                    x.State ==
                        EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Published Artifact Definition versions are immutable.");
        }
    }

    private void RejectArtifactDefinitionMappingMutation()
    {
        if (ChangeTracker
            .Entries<ArtifactDefinitionFrameworkMapping>()
            .Any(
                x =>
                    x.State ==
                        EntityState.Modified ||
                    x.State ==
                        EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Published Artifact Definition framework mappings are immutable.");
        }
    }

    private void RejectArtifactDefinitionRelationshipMutation()
    {
        if (ChangeTracker
            .Entries<ArtifactDefinitionRelationship>()
            .Any(
                x =>
                    x.State ==
                        EntityState.Modified ||
                    x.State ==
                        EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Published Artifact Definition relationships are immutable.");
        }
    }
    private void RejectArtifactDefinitionDeletion()
    {
        foreach (
            var entry
            in ChangeTracker
                .Entries<ArtifactDefinition>()
                .Where(
                    x =>
                        x.State ==
                            EntityState.Deleted))
        {
            if (
                !_authorizedArtifactDefinitionDraftDeletions
                    .Remove(
                        entry.Entity.Id)
            )
            {
                throw new InvalidOperationException(
                    "Artifact Definitions cannot be deleted directly. Use the governed Artifact Definition deletion workflow.");
            }

            var originalStatus =
                entry.Property(x => x.Status)
                    .OriginalValue;

            var originalPublishedVersion =
                entry.Property(
                        x =>
                            x.CurrentPublishedVersionNumber)
                    .OriginalValue;

            if (
                !string.Equals(
                    originalStatus,
                    "Draft",
                    StringComparison.Ordinal) ||
                originalPublishedVersion.HasValue
            )
            {
                throw new InvalidOperationException(
                    "Only an explicitly authorized, never-published Draft Artifact Definition can be deleted.");
            }
        }
    }
private void RejectPublishedArtifactDefinitionIdentityMutation()
    {
        foreach (
            var entry
            in ChangeTracker
                .Entries<ArtifactDefinition>()
                .Where(
                    x =>
                        x.State ==
                            EntityState.Modified))
        {
            var publishedVersion =
                entry.Property(
                        x =>
                            x.CurrentPublishedVersionNumber)
                    .OriginalValue;

            if (!publishedVersion.HasValue)
            {
                continue;
            }

            if (entry.Property(x => x.Key)
                    .IsModified ||
                entry.Property(x => x.SourceType)
                    .IsModified ||
                entry.Property(
                        x => x.SourceOrganizationId)
                    .IsModified)
            {
                throw new InvalidOperationException(
                    "Published Artifact Definition identity and source cannot be changed.");
            }
        }
    }

    private void RejectRetiredArtifactDefinitionReactivation()
    {
        foreach (
            var entry
            in ChangeTracker
                .Entries<ArtifactDefinition>()
                .Where(
                    x =>
                        x.State ==
                            EntityState.Modified))
        {
            var originalStatus =
                entry.Property(x => x.Status)
                    .OriginalValue;

            if (
                string.Equals(
                    originalStatus,
                    "Retired",
                    StringComparison.Ordinal) &&
                !string.Equals(
                    entry.Entity.Status,
                    "Retired",
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Retired Artifact Definitions cannot be reactivated.");
            }
        }
    }

    private void RejectAssessmentRequirementRetargeting()
    {
        foreach (
            var entry
            in ChangeTracker
                .Entries<AssessmentArtifactRequirement>()
                .Where(
                    x =>
                        x.State ==
                            EntityState.Modified))
        {
            if (entry.Property(x => x.AssessmentId).IsModified ||
                entry.Property(x => x.ArtifactDefinitionId).IsModified)
            {
                throw new InvalidOperationException(
                    "Assessment Artifact Requirements cannot be moved to another Assessment or Artifact Definition.");
            }

            var versionChanged = entry.Property(x => x.ArtifactDefinitionVersionId).IsModified ||
                entry.Property(x => x.ArtimationDefinitionId).IsModified ||
                entry.Property(x => x.ArtimationVersionId).IsModified;
            if (versionChanged && !ChangeTracker.Entries<AssessmentRevision>().Any(revision =>
                    revision.State == EntityState.Added &&
                    revision.Entity.AssessmentId == entry.Entity.AssessmentId &&
                    string.Equals(revision.Entity.EventType, "ArtifactCollectionRequirementAdvanced", StringComparison.Ordinal)))
            {
                throw new InvalidOperationException(
                    "Assessment Artifact Requirement version changes require an audited collection-requirement revision.");
            }
        }
    }

    private void RejectArtifactDefinitionAuditMutation()
    {
        if (ChangeTracker
            .Entries<ArtifactDefinitionAuditEvent>()
            .Any(
                x =>
                    x.State ==
                        EntityState.Modified ||
                    x.State ==
                        EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Artifact Definition audit events are immutable.");
        }
    }
    private void RejectArtifactRelationshipHistoryMutation()
    {
        if (ChangeTracker
            .Entries<AssessmentArtifactRelationship>()
            .Any(
                x =>
                    x.State ==
                        EntityState.Modified ||
                    x.State ==
                        EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Assessment Artifact relationships are immutable provenance snapshots.");
        }

        if (ChangeTracker
            .Entries<ArtifactRelationshipReplacement>()
            .Any(
                x =>
                    x.State ==
                        EntityState.Modified ||
                    x.State ==
                        EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Artifact relationship replacement history is append only.");
        }
    }
    private void RejectArtifactLifecycleHistoryMutation()
    {
        if (ChangeTracker
            .Entries<ArtifactLifecycleEvent>()
            .Any(
                x =>
                    x.State ==
                        EntityState.Modified ||
                    x.State ==
                        EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Artifact lifecycle history is immutable.");
        }

        if (ChangeTracker
            .Entries<AssessmentArtifactVersionBinding>()
            .Any(
                x =>
                    x.State ==
                        EntityState.Modified ||
                    x.State ==
                        EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Assessment Artifact version bindings are immutable.");
        }

        if (ChangeTracker
            .Entries<ArtifactVersion>()
            .Any(
                x =>
                    x.State ==
                        EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Artifact versions cannot be deleted.");
        }

        foreach (
            var entry
            in ChangeTracker
                .Entries<ArtifactVersion>()
                .Where(
                    x =>
                        x.State ==
                            EntityState.Modified))
        {
            var finalizedAtUtc =
                entry.Property(
                        x => x.FinalizedAtUtc)
                    .OriginalValue;

            if (finalizedAtUtc.HasValue)
            {
                throw new InvalidOperationException(
                    "Finalized Artifact versions are immutable.");
            }

            if (
                entry.Property(x => x.ArtifactId)
                    .IsModified ||
                entry.Property(x => x.VersionNumber)
                    .IsModified ||
                entry.Property(x => x.StorageObjectKey)
                    .IsModified ||
                entry.Property(x => x.FileSizeBytes)
                    .IsModified ||
                entry.Property(x => x.Sha256Hash)
                    .IsModified)
            {
                throw new InvalidOperationException(
                    "Artifact version evidence identity is immutable after creation.");
            }
        }
    }
    private void RejectArtifactUploadHistoryMutation()
    {
        if (ChangeTracker
            .Entries<ArtifactUploadPart>()
            .Any(
                x =>
                    x.State ==
                        EntityState.Modified ||
                    x.State ==
                        EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Completed Artifact upload part receipts are immutable.");
        }

        if (ChangeTracker
            .Entries<ArtifactUploadSession>()
            .Any(
                x =>
                    x.State ==
                        EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Artifact upload sessions cannot be deleted.");
        }

        foreach (
            var entry
            in ChangeTracker
                .Entries<ArtifactUploadSession>()
                .Where(
                    x =>
                        x.State ==
                            EntityState.Modified))
        {
            var originalStatus =
                entry.Property(x => x.Status)
                    .OriginalValue;

            if (
                string.Equals(
                    originalStatus,
                    "Quarantined",
                    StringComparison.Ordinal) ||
                string.Equals(
                    originalStatus,
                    "Aborted",
                    StringComparison.Ordinal) ||
                string.Equals(
                    originalStatus,
                    "Expired",
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Terminal Artifact upload sessions are immutable.");
            }

            if (
                entry.Property(x => x.OrganizationId)
                    .IsModified ||
                entry.Property(x => x.AssessmentId)
                    .IsModified ||
                entry.Property(x => x.ArtifactId)
                    .IsModified ||
                entry.Property(x => x.StorageObjectKey)
                    .IsModified ||
                entry.Property(x => x.ExpectedBytes)
                    .IsModified ||
                entry.Property(x => x.ExpectedSha256)
                    .IsModified)
            {
                throw new InvalidOperationException(
                    "Artifact upload session identity and integrity fields are immutable.");
            }
        }
    }
    private void EnforceAssessmentWorkflowInvariants()
    {
        SynchronizeLegacyAssessmentFinalization();

        if (ChangeTracker
            .Entries<AssessmentWorkflowTransition>()
            .Any(
                x =>
                    x.State ==
                        EntityState.Modified ||
                    x.State ==
                        EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Assessment workflow transition history is immutable.");
        }

        foreach (
            var entry
            in ChangeTracker
                .Entries<Assessment>()
                .Where(
                    x =>
                        x.State ==
                            EntityState.Modified))
        {
            var workflowChanged =
                entry.Property(x => x.WorkflowState)
                    .IsModified ||
                entry.Property(x => x.WorkflowSequenceNumber)
                    .IsModified ||
                entry.Property(x => x.WorkflowStateChangedAtUtc)
                    .IsModified ||
                entry.Property(x => x.ArchivedFromWorkflowState)
                    .IsModified ||
                entry.Property(x => x.IsFinalized)
                    .IsModified ||
                entry.Property(x => x.FinalizedAtUtc)
                    .IsModified ||
                entry.Property(x => x.FinalizedByUserId)
                    .IsModified ||
                entry.Property(x => x.ReopenedAtUtc)
                    .IsModified ||
                entry.Property(x => x.ReopenedByUserId)
                    .IsModified;

            if (!workflowChanged)
            {
                continue;
            }

            var hasTransition =
                ChangeTracker
                    .Entries<AssessmentWorkflowTransition>()
                    .Any(
                        x =>
                            x.State ==
                                EntityState.Added &&
                            x.Entity.AssessmentId ==
                                entry.Entity.Id);

            if (!hasTransition)
            {
                throw new InvalidOperationException(
                    "Assessment workflow/finalization state cannot change without an attributed workflow transition.");
            }
        }
    }

    private void SynchronizeLegacyAssessmentFinalization()
    {
        foreach (
            var entry
            in ChangeTracker
                .Entries<Assessment>()
                .Where(
                    x =>
                        x.State ==
                            EntityState.Modified))
        {
            if (!entry.Property(x => x.IsFinalized)
                .IsModified)
            {
                continue;
            }

            if (entry.Property(x => x.WorkflowState)
                .IsModified)
            {
                continue;
            }

            var alreadyAdded =
                ChangeTracker
                    .Entries<AssessmentWorkflowTransition>()
                    .Any(
                        x =>
                            x.State ==
                                EntityState.Added &&
                            x.Entity.AssessmentId ==
                                entry.Entity.Id);

            if (alreadyAdded)
            {
                continue;
            }

            var revision =
                ChangeTracker
                    .Entries<AssessmentRevision>()
                    .Where(
                        x =>
                            x.State ==
                                EntityState.Added &&
                            x.Entity.AssessmentId ==
                                entry.Entity.Id)
                    .Select(x => x.Entity)
                    .OrderByDescending(
                        x => x.OccurredAtUtc)
                    .FirstOrDefault();

            if (revision is null)
            {
                throw new InvalidOperationException(
                    "Legacy assessment finalization/reopen requires an attributed AssessmentRevision before workflow synchronization.");
            }

            var fromState =
                entry.Property(x => x.WorkflowState)
                    .OriginalValue;

            var toState =
                entry.Entity.IsFinalized
                    ? "Approved"
                    : "InProgress";

            entry.Entity.WorkflowSequenceNumber =
                checked(
                    entry.Entity.WorkflowSequenceNumber +
                    1);

            entry.Entity.WorkflowState =
                toState;

            entry.Entity.WorkflowStateChangedAtUtc =
                revision.OccurredAtUtc;

            entry.Entity.ArchivedFromWorkflowState =
                null;

            ChangeTracker.Context
                .Set<AssessmentWorkflowTransition>()
                .Add(
                    new AssessmentWorkflowTransition
                    {
                        AssessmentId =
                            entry.Entity.Id,

                        SequenceNumber =
                            entry.Entity.WorkflowSequenceNumber,

                        FromState =
                            string.IsNullOrWhiteSpace(
                                fromState)
                                ? "InProgress"
                                : fromState,

                        ToState =
                            toState,

                        TransitionType =
                            entry.Entity.IsFinalized
                                ? "LegacyFinalize"
                                : "LegacyReopen",

                        Reason =
                            revision.Reason,

                        UserId =
                            revision.ChangedByUserId,

                        TargetOrganizationId =
                            revision.TargetOrganizationId,

                        ActorOrganizationId =
                            revision.ActorOrganizationId,

                        AccessPath =
                            revision.AccessPath,

                        Designation =
                            revision.Designation,

                        AccessGrantId =
                            revision.AccessGrantId,

                        OccurredAtUtc =
                            revision.OccurredAtUtc
                    });
        }
    }}
