using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed partial class OrganizationArtifactTenantService
{
    public async Task<
        OrganizationArtifactObjectiveMappingMutationResult>
        AddObjectiveMappingsAsync(
            AddOrganizationArtifactObjectiveMappingsCommand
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
            await LoadArtifactForObjectiveMappingMutationAsync(
                command.TargetOrganizationId,
                command.ArtifactId,
                command.ExpectedConcurrencyToken,
                cancellationToken);

        var normalized =
            NormalizeObjectiveMappingInputs(
                command.Mappings);

        if (normalized.Count == 0)
        {
            throw Validation(
                "artifact.objective_mapping.mapping_required",
                "Select at least one Objective mapping.");
        }

        var existingRows =
            await _db
                .OrganizationArtifactObjectiveMappings
                .AsNoTracking()
                .Where(
                    mapping =>
                        mapping.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        mapping.ArtifactId ==
                            artifact.Id)
                .ToArrayAsync(
                    cancellationToken);

        if (
            existingRows.Length +
                normalized.Count >
            MaximumObjectiveMappingsPerArtifact
        )
        {
            throw Validation(
                "artifact.objective_mapping.mapping_limit",
                $"An Artifact cannot contain more than {MaximumObjectiveMappingsPerArtifact} Objective mappings.");
        }

        Guid? boundaryFrameworkId =
            null;

        Guid? boundaryFrameworkVersionId =
            null;

        if (existingRows.Length > 0)
        {
            boundaryFrameworkId =
                existingRows[0]
                    .FrameworkId;

            boundaryFrameworkVersionId =
                existingRows[0]
                    .FrameworkVersionId;
        }

        if (existingRows.Length == 0)
        {
            var effective =
                await ProjectItemAsync(
                    artifact,
                    cancellationToken);

            boundaryFrameworkId =
                effective.FrameworkId;

            boundaryFrameworkVersionId =
                effective.FrameworkVersionId;
        }

        if (
            boundaryFrameworkId.HasValue &&
            boundaryFrameworkVersionId.HasValue &&
            normalized.Any(
                mapping =>
                    mapping.FrameworkId !=
                        boundaryFrameworkId.Value ||
                    mapping.FrameworkVersionId !=
                        boundaryFrameworkVersionId.Value)
        )
        {
            throw Conflict(
                "artifact.objective_mapping.framework_boundary",
                "New Objective mappings must use the Artifact's existing Framework and exact Framework Version.");
        }

        var existingIdentities =
            existingRows
                .Select(
                    mapping =>
                        (
                            mapping.FrameworkVersionId,
                            mapping.LogicalNodeId
                        ))
                .ToHashSet();

        if (
            normalized.Any(
                mapping =>
                    existingIdentities.Contains(
                        (
                            mapping.FrameworkVersionId,
                            mapping.LogicalNodeId
                        )))
        )
        {
            throw Conflict(
                "artifact.objective_mapping.duplicate",
                "The Artifact already contains one or more selected Objective mappings.");
        }

        var resolved =
            await ResolveObjectiveMappingsAsync(
                normalized,
                cancellationToken);

        var now =
            DateTime.UtcNow;

        AddObjectiveMappingRows(
            artifact.Id,
            command.TargetOrganizationId,
            resolved,
            command.Actor,
            now);

        TouchArtifactForObjectiveMappingMutation(
            artifact,
            now);

        AddAudit(
            command.TargetOrganizationId,
            null,
            artifact.Id,
            artifact.CurrentVersionId,
            "artifact.objective_mapping.added",
            command.Actor,
            new
            {
                FrameworkId =
                    resolved[0]
                        .Requested
                        .FrameworkId,

                FrameworkVersionId =
                    resolved[0]
                        .Requested
                        .FrameworkVersionId,

                Added =
                    resolved.Select(
                        mapping =>
                            new
                            {
                                FrameworkNodeId =
                                    mapping.Node.Id,

                                LogicalNodeId =
                                    mapping.Node
                                        .LogicalNodeId,

                                ObjectiveCode =
                                    mapping.Node.Code,

                                ObjectiveTitle =
                                    mapping.Node.Title,

                                mapping.ControlCode,

                                mapping.ControlTitle,

                                mapping.DomainTitle,

                                mapping.Requested
                                    .MappingRationale
                            })
                        .ToArray()
            },
            now);

        await SaveObjectiveMappingMutationAsync(
            cancellationToken);

        return await BuildObjectiveMappingMutationResultAsync(
            artifact,
            cancellationToken);
    }

    public async Task<
        OrganizationArtifactObjectiveMappingMutationResult>
        UpdateObjectiveMappingRationaleAsync(
            UpdateOrganizationArtifactObjectiveMappingRationaleCommand
                command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateTargetOrganization(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        ValidateMappingId(
            command.MappingId);

        var artifact =
            await LoadArtifactForObjectiveMappingMutationAsync(
                command.TargetOrganizationId,
                command.ArtifactId,
                command.ExpectedConcurrencyToken,
                cancellationToken);

        var mapping =
            await _db
                .OrganizationArtifactObjectiveMappings
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            command.MappingId &&
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.ArtifactId ==
                            artifact.Id,
                    cancellationToken)
            ??
            throw NotFound(
                "artifact.objective_mapping.mapping_not_found",
                "Objective mapping was not found for this Artifact.");

        var rationale =
            Normalize(
                command.MappingRationale);

        ValidateLength(
            rationale,
            4000,
            "Artifact Objective mapping rationale");

        if (
            string.Equals(
                mapping.MappingRationale,
                rationale,
                StringComparison.Ordinal)
        )
        {
            return await BuildObjectiveMappingMutationResultAsync(
                artifact,
                cancellationToken);
        }

        var previousRationale =
            mapping.MappingRationale;

        var now =
            DateTime.UtcNow;

        mapping.MappingRationale =
            rationale;

        mapping.UpdatedAtUtc =
            now;

        TouchArtifactForObjectiveMappingMutation(
            artifact,
            now);

        AddAudit(
            command.TargetOrganizationId,
            null,
            artifact.Id,
            artifact.CurrentVersionId,
            "artifact.objective_mapping.rationale_updated",
            command.Actor,
            new
            {
                MappingId =
                    mapping.Id,

                mapping.FrameworkId,

                mapping.FrameworkVersionId,

                mapping.FrameworkNodeId,

                mapping.LogicalNodeId,

                ObjectiveCode =
                    mapping.ObjectiveCodeSnapshot,

                ObjectiveTitle =
                    mapping.ObjectiveTitleSnapshot,

                PreviousRationale =
                    previousRationale,

                CurrentRationale =
                    rationale
            },
            now);

        await SaveObjectiveMappingMutationAsync(
            cancellationToken);

        return await BuildObjectiveMappingMutationResultAsync(
            artifact,
            cancellationToken);
    }

    public async Task<
        OrganizationArtifactObjectiveMappingMutationResult>
        RemoveObjectiveMappingAsync(
            RemoveOrganizationArtifactObjectiveMappingCommand
                command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateTargetOrganization(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        ValidateMappingId(
            command.MappingId);

        var artifact =
            await LoadArtifactForObjectiveMappingMutationAsync(
                command.TargetOrganizationId,
                command.ArtifactId,
                command.ExpectedConcurrencyToken,
                cancellationToken);

        var mapping =
            await _db
                .OrganizationArtifactObjectiveMappings
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            command.MappingId &&
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.ArtifactId ==
                            artifact.Id,
                    cancellationToken)
            ??
            throw NotFound(
                "artifact.objective_mapping.mapping_not_found",
                "Objective mapping was not found for this Artifact.");

        var removedSnapshot =
            new
            {
                MappingId =
                    mapping.Id,

                mapping.FrameworkId,

                mapping.FrameworkVersionId,

                mapping.FrameworkNodeId,

                mapping.LogicalNodeId,

                ObjectiveCode =
                    mapping.ObjectiveCodeSnapshot,

                ObjectiveTitle =
                    mapping.ObjectiveTitleSnapshot,

                ControlCode =
                    mapping.ControlCodeSnapshot,

                ControlTitle =
                    mapping.ControlTitleSnapshot,

                DomainTitle =
                    mapping.DomainTitleSnapshot,

                mapping.MappingRationale,

                mapping.CreatedAtUtc,

                mapping.UpdatedAtUtc
            };

        _db.OrganizationArtifactObjectiveMappings
            .Remove(
                mapping);

        var now =
            DateTime.UtcNow;

        TouchArtifactForObjectiveMappingMutation(
            artifact,
            now);

        AddAudit(
            command.TargetOrganizationId,
            null,
            artifact.Id,
            artifact.CurrentVersionId,
            "artifact.objective_mapping.removed",
            command.Actor,
            removedSnapshot,
            now);

        await SaveObjectiveMappingMutationAsync(
            cancellationToken);

        return await BuildObjectiveMappingMutationResultAsync(
            artifact,
            cancellationToken);
    }

    private async Task<Artifact>
        LoadArtifactForObjectiveMappingMutationAsync(
            Guid targetOrganizationId,
            Guid artifactId,
            Guid expectedConcurrencyToken,
            CancellationToken cancellationToken)
    {
        if (artifactId == Guid.Empty)
        {
            throw Validation(
                "artifact.objective_mapping.artifact_required",
                "Artifact identifier is required.");
        }

        var artifact =
            await _db.Artifacts
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            artifactId &&
                        value.OwnerOrganizationId ==
                            targetOrganizationId &&
                        value.OwnershipKind ==
                            OrganizationOwnershipKind &&
                        !value.IsDeleted &&
                        !value.IsArchived,
                    cancellationToken)
            ??
            throw NotFound(
                "artifact.objective_mapping.artifact_not_found",
                "Artifact was not found as an active Organization Artifact in the target Organization.");

        if (
            expectedConcurrencyToken ==
                Guid.Empty ||
            artifact.ConcurrencyToken !=
                expectedConcurrencyToken
        )
        {
            throw Conflict(
                "artifact.objective_mapping.concurrency",
                "Artifact mappings changed since they were loaded. Reload before retrying.");
        }

        EnsureOrganizationArtifactPublicationMutable(
            artifact);

        return artifact;
    }

    private static void ValidateMappingId(
        Guid mappingId)
    {
        if (mappingId == Guid.Empty)
        {
            throw Validation(
                "artifact.objective_mapping.mapping_id_required",
                "Objective mapping identifier is required.");
        }
    }

    private static void
        TouchArtifactForObjectiveMappingMutation(
            Artifact artifact,
            DateTime now)
    {
        MarkOrganizationArtifactPublicationDraft(
            artifact);

        artifact.UpdatedAtUtc =
            now;

        artifact.ConcurrencyToken =
            Guid.NewGuid();
    }

    private async Task<
        OrganizationArtifactObjectiveMappingMutationResult>
        BuildObjectiveMappingMutationResultAsync(
            Artifact artifact,
            CancellationToken cancellationToken)
    {
        var mappings =
            await LoadObjectiveMappingsAsync(
                artifact.OwnerOrganizationId!.Value,
                artifact.Id,
                cancellationToken);

        return new(
            artifact.Id,
            artifact.ConcurrencyToken,
            mappings.Count,
            mappings);
    }

    private async Task SaveObjectiveMappingMutationAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (
            DbUpdateConcurrencyException exception)
        {
            throw Conflict(
                "artifact.objective_mapping.persistence_concurrency",
                "Artifact mapping state changed concurrently.",
                exception);
        }
        catch (
            DbUpdateException exception)
        {
            throw Conflict(
                "artifact.objective_mapping.persistence_conflict",
                "Artifact mapping changes violated a persistence constraint.",
                exception);
        }
    }
}
