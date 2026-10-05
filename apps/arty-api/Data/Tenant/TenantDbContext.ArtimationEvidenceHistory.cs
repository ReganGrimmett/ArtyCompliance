using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Evidence;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant;

public partial class TenantDbContext
{
    private void EnforceArtimationEvidenceHistoryInvariants()
    {
        RejectArtimationEvidenceDeletion();
        RejectArtimationEvidenceIdentityMutation();
        RejectCompletedArtimationEvidenceOutputMutation();
        RejectArtimationEvidenceMappingMutation();
    }

    private void RejectArtimationEvidenceDeletion()
    {
        if (
            ChangeTracker
                .Entries<
                    ArtimationEvidenceMaterialization>()
                .Any(
                    x =>
                        x.State ==
                        EntityState.Deleted) ||
            ChangeTracker
                .Entries<ArtimationEvidenceOutput>()
                .Any(
                    x =>
                        x.State ==
                        EntityState.Deleted) ||
            ChangeTracker
                .Entries<
                    ArtimationEvidenceMappingSnapshot>()
                .Any(
                    x =>
                        x.State ==
                        EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Artimation evidence provenance is append-only and cannot be deleted.");
        }
    }

    private void RejectArtimationEvidenceIdentityMutation()
    {
        foreach (
            var entry
            in ChangeTracker
                .Entries<
                    ArtimationEvidenceMaterialization>()
                .Where(
                    x =>
                        x.State ==
                        EntityState.Modified))
        {
            var originalState =
                entry.Property(x => x.State)
                    .OriginalValue;

            if (
                string.Equals(
                    originalState,
                    ArtimationEvidenceMaterializationStates.Quarantined,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Completed Artimation evidence materializations are immutable.");
            }

            if (
                entry.Property(x => x.JobId)
                    .IsModified ||
                entry.Property(x => x.AttemptId)
                    .IsModified ||
                entry.Property(x => x.ExecutionBindingId)
                    .IsModified ||
                entry.Property(x => x.ExecutionId)
                    .IsModified ||
                entry.Property(x => x.CorrelationId)
                    .IsModified ||
                entry.Property(x => x.RequestedByUserId)
                    .IsModified ||
                entry.Property(x => x.ActorOrganizationId)
                    .IsModified ||
                entry.Property(x => x.TargetOrganizationId)
                    .IsModified ||
                entry.Property(x => x.AccessPath)
                    .IsModified ||
                entry.Property(x => x.Designation)
                    .IsModified ||
                entry.Property(x => x.AccessGrantId)
                    .IsModified ||
                entry.Property(x => x.OriginArtifactId)
                    .IsModified ||
                entry.Property(x => x.AssessmentId)
                    .IsModified ||
                entry.Property(
                        x =>
                            x.AssessmentArtifactRequirementId)
                    .IsModified ||
                entry.Property(
                        x => x.ArtifactDefinitionId)
                    .IsModified ||
                entry.Property(
                        x =>
                            x.ArtifactDefinitionVersionId)
                    .IsModified ||
                entry.Property(
                        x => x.ArtifactMappingFingerprint)
                    .IsModified ||
                entry.Property(
                        x => x.ArtimationDefinitionId)
                    .IsModified ||
                entry.Property(
                        x => x.ArtimationVersionId)
                    .IsModified ||
                entry.Property(x => x.RecipeFingerprint)
                    .IsModified ||
                entry.Property(x => x.ConnectionId)
                    .IsModified ||
                entry.Property(x => x.ConnectionVersionId)
                    .IsModified ||
                entry.Property(
                        x => x.ConnectionFingerprint)
                    .IsModified ||
                entry.Property(x => x.RunnerInstanceId)
                    .IsModified ||
                entry.Property(
                        x => x.RunnerApplicationVersion)
                    .IsModified ||
                entry.Property(x => x.RunnerBuildSha256)
                    .IsModified ||
                entry.Property(
                        x => x.CollectionVersionNumber)
                    .IsModified ||
                entry.Property(
                        x =>
                            x.OutputManifestFingerprint)
                    .IsModified ||
                entry.Property(x => x.OutputCount)
                    .IsModified)
            {
                throw new InvalidOperationException(
                    "Artimation evidence materialization identity and provenance are immutable.");
            }
        }
    }

    private void RejectCompletedArtimationEvidenceOutputMutation()
    {
        foreach (
            var entry
            in ChangeTracker
                .Entries<ArtimationEvidenceOutput>()
                .Where(
                    x =>
                        x.State ==
                        EntityState.Modified))
        {
            var originalArtifactVersionId =
                entry.Property(
                        x => x.ArtifactVersionId)
                    .OriginalValue;

            if (originalArtifactVersionId.HasValue)
            {
                throw new InvalidOperationException(
                    "Materialized Artimation evidence outputs are immutable.");
            }

            if (
                entry.Property(x => x.MaterializationId)
                    .IsModified ||
                entry.Property(x => x.OutputKey)
                    .IsModified ||
                entry.Property(x => x.Kind)
                    .IsModified ||
                entry.Property(x => x.IsPrimary)
                    .IsModified ||
                entry.Property(x => x.ArtifactId)
                    .IsModified ||
                entry.Property(x => x.FileName)
                    .IsModified ||
                entry.Property(x => x.ContentType)
                    .IsModified ||
                entry.Property(x => x.ExpectedBytes)
                    .IsModified ||
                entry.Property(x => x.ExpectedSha256)
                    .IsModified ||
                entry.Property(x => x.ObservedAtUtc)
                    .IsModified ||
                entry.Property(x => x.SourceMetadataJson)
                    .IsModified)
            {
                throw new InvalidOperationException(
                    "Artimation evidence output identity and integrity metadata are immutable.");
            }
        }
    }

    private void RejectArtimationEvidenceMappingMutation()
    {
        if (
            ChangeTracker
                .Entries<
                    ArtimationEvidenceMappingSnapshot>()
                .Any(
                    x =>
                        x.State ==
                            EntityState.Modified ||
                        x.State ==
                            EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Artimation evidence mapping snapshots are immutable.");
        }
    }
}