// Step 237H: Organization Artifact operational summary, review, and version authority.

using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed partial class OrganizationArtifactTenantService
{
    public async Task<
        OrganizationArtifactLibrarySummaryResult>
        GetLibrarySummaryAsync(
            Guid targetOrganizationId,
            CancellationToken cancellationToken = default)
    {
        ValidateTargetOrganization(
            targetOrganizationId);

        var organizationArtifacts =
            _db.Artifacts
                .AsNoTracking()
                .Where(
                    artifact =>
                        artifact.OwnerOrganizationId ==
                            targetOrganizationId &&
                        artifact.OwnershipKind ==
                            OrganizationOwnershipKind &&
                        !artifact.IsDeleted);

        var totalArtifacts =
            await organizationArtifacts
                .CountAsync(
                    cancellationToken);

        var activeArtifacts =
            await organizationArtifacts
                .CountAsync(
                    artifact =>
                        !artifact.IsArchived,
                    cancellationToken);

        var draftArtifacts =
            await organizationArtifacts
                .CountAsync(
                    artifact =>
                        !artifact.IsArchived &&
                        artifact.PublicationState ==
                            OrganizationArtifactPublicationStates
                                .Draft,
                    cancellationToken);

        var changesRequested =
            await organizationArtifacts
                .CountAsync(
                    artifact =>
                        !artifact.IsArchived &&
                        artifact.PublicationState ==
                            OrganizationArtifactPublicationStates
                                .ChangesRequested,
                    cancellationToken);

        return new(
            totalArtifacts,
            activeArtifacts,
            draftArtifacts,
            changesRequested);
    }

    public async Task<
        OrganizationArtifactLifecycleMutationResult>
        TransitionLifecycleAsync(
            TransitionOrganizationArtifactLifecycleCommand
                command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateTargetOrganization(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        var artifact =
            await LoadOrganizationArtifactForMutationAsync(
                command.TargetOrganizationId,
                command.ArtifactId,
                includeArchived:
                    false,
                includeDeleted:
                    false,
                cancellationToken);

        EnsureOrganizationArtifactConcurrency(
            artifact,
            command.ExpectedConcurrencyToken);

        var targetState =
            NormalizeRequired(
                command.TargetState,
                "artifact.library.lifecycle_state_required",
                "Artifact lifecycle target state is required.");

        if (
            !ArtifactLifecycleStates.All.Contains(
                targetState))
        {
            throw Validation(
                "artifact.library.lifecycle_state_invalid",
                "Artifact lifecycle target state is invalid.");
        }

        if (
            string.Equals(
                targetState,
                ArtifactLifecycleStates.Archived,
                StringComparison.Ordinal) ||
            string.Equals(
                targetState,
                ArtifactLifecycleStates.Finalized,
                StringComparison.Ordinal))
        {
            throw Validation(
                "artifact.library.lifecycle_special_transition_required",
                "Archive and finalization require their dedicated governed operations.");
        }

        if (
            string.Equals(
                artifact.Status,
                targetState,
                StringComparison.Ordinal))
        {
            return LifecycleResult(
                artifact);
        }

        if (
            !ArtifactLifecycleStateMachine.CanTransition(
                artifact.Status,
                targetState))
        {
            throw Validation(
                "artifact.library.lifecycle_transition_invalid",
                $"Artifact cannot transition from '{artifact.Status}' to '{targetState}'.");
        }

        var reason =
            Normalize(
                command.Reason);

        var reasonRequired =
            string.Equals(
                targetState,
                ArtifactLifecycleStates
                    .ChangesRequested,
                StringComparison.Ordinal) ||
            string.Equals(
                targetState,
                ArtifactLifecycleStates.Rejected,
                StringComparison.Ordinal);

        if (
            reasonRequired &&
            reason is null)
        {
            throw Validation(
                "artifact.library.lifecycle_reason_required",
                $"A reason is required when transitioning an Artifact to '{targetState}'.");
        }

        ValidateLength(
            reason,
            2000,
            "Artifact lifecycle reason");

        var previousState =
            artifact.Status;

        artifact.Status =
            targetState;

        var now =
            DateTime.UtcNow;

        TouchOrganizationArtifact(
            artifact,
            now);

        AddOrganizationLifecycleEvent(
            artifact,
            "artifact.organization.state_changed",
            previousState,
            targetState,
            reason,
            command.Actor,
            new
            {
                PreviousState =
                    previousState,

                TargetState =
                    targetState
            },
            now);

        AddAudit(
            command.TargetOrganizationId,
            null,
            artifact.Id,
            artifact.CurrentVersionId,
            "artifact.organization.state_changed",
            command.Actor,
            new
            {
                PreviousState =
                    previousState,

                TargetState =
                    targetState,

                Reason =
                    reason
            },
            now);

        await SaveOrganizationArtifactMutationAsync(
            cancellationToken);

        return LifecycleResult(
            artifact);
    }

    public async Task<
        IReadOnlyList<
            OrganizationArtifactVersionHistoryItemResult>>
        ListVersionsAsync(
            Guid targetOrganizationId,
            Guid artifactId,
            CancellationToken cancellationToken = default)
    {
        ValidateTargetOrganization(
            targetOrganizationId);

        if (artifactId == Guid.Empty)
        {
            throw Validation(
                "artifact.library.artifact_required",
                "Artifact identifier is required.");
        }

        var artifactExists =
            await _db.Artifacts
                .AsNoTracking()
                .AnyAsync(
                    artifact =>
                        artifact.Id ==
                            artifactId &&
                        artifact.OwnerOrganizationId ==
                            targetOrganizationId &&
                        artifact.OwnershipKind ==
                            OrganizationOwnershipKind &&
                        !artifact.IsDeleted,
                    cancellationToken);

        if (!artifactExists)
        {
            throw NotFound(
                "artifact.library.artifact_not_found",
                "Artifact was not found in the target Organization Artifact Library.");
        }

        return await _db.ArtifactVersions
            .AsNoTracking()
            .Where(
                version =>
                    version.ArtifactId ==
                        artifactId)
            .OrderByDescending(
                version =>
                    version.VersionNumber)
            .ThenByDescending(
                version =>
                    version.CreatedAtUtc)
            .Select(
                version =>
                    new OrganizationArtifactVersionHistoryItemResult(
                        version.Id,
                        version.ArtifactId,
                        version.VersionNumber,
                        version.LifecycleState,
                        version.StorageState,
                        version.FileName,
                        version.ContentType,
                        version.FileSizeBytes,
                        version.Sha256Hash,
                        version.Notes,
                        version.CreatedBy,
                        version.CreatedAtUtc,
                        version.FinalizedAtUtc,
                        version.FinalizedByUserId,
                        version.ReplacesVersionId,
                        version.ReplacementReason))
            .ToArrayAsync(
                cancellationToken);
    }
}
