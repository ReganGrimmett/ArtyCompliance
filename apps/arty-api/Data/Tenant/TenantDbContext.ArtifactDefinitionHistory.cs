using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    private void EnforceArtifactDefinitionHistoryInvariants()
    {
        RejectArtifactDefinitionVersionMutation();
        RejectArtifactDefinitionMappingMutation();
        RejectArtifactDefinitionRelationshipMutation();
        RejectArtifactDefinitionDeletion();
        RejectPublishedArtifactDefinitionIdentityMutation();
        RejectRetiredArtifactDefinitionReactivation();
        RejectAssessmentRequirementRetargeting();        RejectArtifactDefinitionAuditMutation();
        RejectArtifactRelationshipHistoryMutation();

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
        if (ChangeTracker
            .Entries<ArtifactDefinition>()
            .Any(
                x =>
                    x.State ==
                    EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Artifact Definitions cannot be deleted. Retire the definition instead.");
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
            if (entry.Property(x => x.AssessmentId)
                    .IsModified ||
                entry.Property(
                        x => x.ArtifactDefinitionId)
                    .IsModified ||
                entry.Property(
                        x => x.ArtifactDefinitionVersionId)
                    .IsModified)
            {
                throw new InvalidOperationException(
                    "Assessment Artifact Requirements cannot be moved to another assessment or definition version.");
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
    }}