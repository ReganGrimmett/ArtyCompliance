using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed partial class OrganizationArtifactTenantService
{
    public async Task<OrganizationArtifactLibraryItemResult>
        DuplicateAsync(
            DuplicateOrganizationArtifactCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(
            command);

        ValidateTargetOrganization(
            command.TargetOrganizationId);

        ValidateActor(
            command.Actor);

        if (
            command.ArtifactId ==
                Guid.Empty)
        {
            throw Validation(
                "artifact.duplicate.source_required",
                "Source Artifact identifier is required.");
        }

        if (
            command.ExpectedConcurrencyToken ==
                Guid.Empty)
        {
            throw Conflict(
                "artifact.duplicate.concurrency",
                "Artifact state changed since it was loaded. Reload before duplicating.");
        }

        if (
            command.OperationId ==
                Guid.Empty)
        {
            throw Validation(
                "artifact.duplicate.operation_required",
                "Duplicate operation identifier is required.");
        }

        var name =
            NormalizeRequired(
                command.Name,
                "artifact.duplicate.name_required",
                "A name is required for the duplicated Artifact.");

        if (name.Length > 250)
        {
            throw Validation(
                "artifact.duplicate.name_too_long",
                "Artifact name cannot exceed 250 characters.");
        }

        /*
         * Provenance for a duplicate is intentionally new.
         * The original source provenance is not copied as though
         * the new Artifact were the same collected evidence.
         */
        var duplicateProvenance =
            JsonSerializer.Serialize(
                new
                {
                    Source =
                        "ArtifactDuplicate",

                    SourceArtifactId =
                        command.ArtifactId
                });

        /*
         * Resolve idempotent retries before reading the source.
         * If the source was changed after the original request
         * completed, retrying the same operation still returns the
         * Artifact created by that operation.
         */
        var existing =
            await FindByOperationAsync(
                command.TargetOrganizationId,
                command.OperationId,
                cancellationToken);

        if (existing is not null)
        {
            EnsureDuplicateOperationMatches(
                existing,
                command.TargetOrganizationId,
                command.ArtifactId,
                name,
                duplicateProvenance);

            return await ProjectItemAsync(
                existing,
                cancellationToken);
        }

        /*
         * Archived Artifacts may be duplicated because their
         * reusable definition/configuration remains valid.
         * Tombstoned Artifacts must first be governance-restored.
         */
        var source =
            await _db.Artifacts
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    artifact =>
                        artifact.Id ==
                            command.ArtifactId &&
                        artifact.OwnerOrganizationId ==
                            command.TargetOrganizationId &&
                        artifact.OwnershipKind ==
                            OrganizationOwnershipKind &&
                        !artifact.IsDeleted,
                    cancellationToken)
            ??
            throw NotFound(
                "artifact.duplicate.source_not_found",
                "The source Artifact was not found in the target Organization.");

        if (
            source.ConcurrencyToken !=
                command.ExpectedConcurrencyToken)
        {
            throw Conflict(
                "artifact.duplicate.concurrency",
                "Artifact state changed since it was loaded. Reload before duplicating.");
        }

        var applicability =
            await LoadArtifactApplicabilityAsync(
                command.TargetOrganizationId,
                source.Id,
                cancellationToken);

        var applicabilityIntent =
            applicability
                .Select(
                    selection =>
                        new OrganizationArtifactApplicabilitySelectionInput(
                            selection.DefinitionId,
                            selection.Values
                                .Select(
                                    value =>
                                        value.ValueId)
                                .ToArray()))
                .ToArray();

        var normalizedApplicability =
            NormalizeApplicabilitySelectionInputs(
                applicabilityIntent);

        /*
         * Revalidate current applicability definitions/values.
         * A duplicate must not reactivate retired or invalid
         * applicability configuration.
         */
        var applicabilityPlan =
            await ValidateApplicabilitySelectionsAsync(
                command.TargetOrganizationId,
                normalizedApplicability,
                cancellationToken);

        var mappings =
            await LoadObjectiveMappingsAsync(
                command.TargetOrganizationId,
                source.Id,
                cancellationToken);

        var mappingIntent =
            mappings
                .Select(
                    mapping =>
                        new OrganizationArtifactObjectiveMappingInput(
                            mapping.FrameworkId,
                            mapping.FrameworkVersionId,
                            mapping.FrameworkNodeId,
                            mapping.LogicalNodeId,
                            mapping.MappingRationale))
                .ToArray();

        var normalizedMappings =
            NormalizeObjectiveMappingInputs(
                mappingIntent);

        /*
         * Re-resolve the exact Framework/Objective identities.
         * This preserves canonical mapping integrity and refreshes
         * the descriptive snapshots from authoritative Framework
         * content.
         */
        var mappingPlan =
            await ResolveObjectiveMappingsAsync(
                normalizedMappings,
                cancellationToken);

        var sourceConfiguration =
            await LoadCreationConfigurationAsync(
                command.TargetOrganizationId,
                source.Id,
                cancellationToken);

        var configurationInput =
            sourceConfiguration is null
                ? null
                : new OrganizationArtifactConfigurationInput(
                    sourceConfiguration
                        .ExpectedFileNamePattern,
                    sourceConfiguration
                        .ExpectedFileExtensions,
                    sourceConfiguration
                        .CollectionInstructions,
                    sourceConfiguration
                        .ReviewerGuidance);

        var configurationPlan =
            NormalizeCreationConfiguration(
                configurationInput);

        var now =
            DateTime.UtcNow;

        var duplicate =
            new Artifact
            {
                AssessmentId =
                    null,

                OwnerOrganizationId =
                    command.TargetOrganizationId,

                OwnershipKind =
                    OrganizationOwnershipKind,

                AccessClassification =
                    source.AccessClassification,

                ArtifactDefinitionId =
                    source.ArtifactDefinitionId,

                ArtifactDefinitionVersionId =
                    source.ArtifactDefinitionVersionId,

                ArtifactType =
                    source.ArtifactType,

                SourceType =
                    source.SourceType,

                CollectionMethod =
                    source.CollectionMethod,

                SourceSystem =
                    source.SourceSystem,

                /*
                 * A duplicate is a new canonical object and not a
                 * replica of the source authority instance.
                 */
                SourceDataInstanceId =
                    null,

                AuthorityEpoch =
                    1,

                ReplicationSequence =
                    null,

                OriginOperationId =
                    command.OperationId,

                /*
                 * User/configuration metadata may be reused.
                 * Evidence provenance is replaced above.
                 */
                MetadataJson =
                    source.MetadataJson,

                ProvenanceJson =
                    duplicateProvenance,

                CurrentVersionId =
                    null,

                CurrentFinalizedVersionId =
                    null,

                Name =
                    name,

                Description =
                    source.Description,

                /*
                 * Duplicate never inherits approval, archive,
                 * deletion, or evidence lifecycle state.
                 */
                Status =
                    "Pending",

                IsArchived =
                    false,

                IsDeleted =
                    false,

                DeletedAtUtc =
                    null,

                ArchivedFromStatus =
                    null,

                ArchiveReason =
                    null,

                RestoredAtUtc =
                    null,

                CreatedAtUtc =
                    now,

                UpdatedAtUtc =
                    null,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        _db.Artifacts.Add(
            duplicate);

        AddApplicabilitySelectionRows(
            duplicate.Id,
            command.TargetOrganizationId,
            applicabilityPlan,
            command.Actor,
            now);

        AddObjectiveMappingRows(
            duplicate.Id,
            command.TargetOrganizationId,
            mappingPlan,
            command.Actor,
            now);

        /*
         * This helper intentionally copies creation-owned fields
         * only. Automation bindings, schedule, and automation JSON
         * are initialized to their unbound defaults and remain a
         * Step 236J responsibility.
         */
        AddCreationConfigurationRow(
            duplicate.Id,
            command.TargetOrganizationId,
            configurationPlan,
            command.Actor,
            now);

        AddAudit(
            command.TargetOrganizationId,
            null,
            duplicate.Id,
            null,
            "artifact.organization.duplicated",
            command.Actor,
            new
            {
                SourceArtifactId =
                    source.Id,

                SourceArtifactName =
                    source.Name,

                SourceWasArchived =
                    source.IsArchived,

                NewArtifactName =
                    duplicate.Name,

                ObjectiveMappingCount =
                    mappingPlan.Count,

                ApplicabilitySelectionCount =
                    applicabilityPlan.Sum(
                        selection =>
                            selection.Values.Count),

                HasCreationConfiguration =
                    configurationPlan is not null,

                CopiedVersions =
                    false,

                CopiedAssessmentAssociations =
                    false,

                CopiedAutomationBindings =
                    false
            },
            now);

        try
        {
            await _db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            /*
             * The existing unique OriginOperationId boundary makes
             * concurrent retries deterministic. The winning row is
             * returned only when it represents this exact duplicate
             * source/name intent.
             */
            _db.ChangeTracker.Clear();

            var raced =
                await FindByOperationAsync(
                    command.TargetOrganizationId,
                    command.OperationId,
                    cancellationToken);

            if (raced is not null)
            {
                EnsureDuplicateOperationMatches(
                    raced,
                    command.TargetOrganizationId,
                    command.ArtifactId,
                    name,
                    duplicateProvenance);

                return await ProjectItemAsync(
                    raced,
                    cancellationToken);
            }

            throw Conflict(
                "artifact.duplicate.persistence_conflict",
                "Artifact duplication violated a persistence constraint.",
                exception);
        }

        return await ProjectItemAsync(
            duplicate,
            cancellationToken);
    }

    private static void
        EnsureDuplicateOperationMatches(
            Artifact existing,
            Guid targetOrganizationId,
            Guid sourceArtifactId,
            string requestedName,
            string expectedProvenance)
    {
        if (
            existing.OwnerOrganizationId !=
                targetOrganizationId ||
            !string.Equals(
                existing.OwnershipKind,
                OrganizationOwnershipKind,
                StringComparison.Ordinal) ||
            !string.Equals(
                existing.Name,
                requestedName,
                StringComparison.Ordinal) ||
            !string.Equals(
                existing.ProvenanceJson,
                expectedProvenance,
                StringComparison.Ordinal) ||
            existing.IsDeleted)
        {
            throw Conflict(
                "artifact.duplicate.operation_reused",
                "Duplicate operation identifier was already used for a different Artifact operation.");
        }

        /*
         * Keep the source identity explicitly referenced here so a
         * future provenance schema change cannot silently remove the
         * source binding from duplicate idempotency.
         */
        using var provenance =
            JsonDocument.Parse(
                existing.ProvenanceJson);

        if (
            !provenance.RootElement
                .TryGetProperty(
                    "SourceArtifactId",
                    out var sourceValue) ||
            !sourceValue.TryGetGuid(
                out var persistedSourceArtifactId) ||
            persistedSourceArtifactId !=
                sourceArtifactId)
        {
            throw Conflict(
                "artifact.duplicate.operation_reused",
                "Duplicate operation identifier was already used for a different source Artifact.");
        }
    }
}
