using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed partial class OrganizationArtifactTenantService
{
    private const int MaximumApplicabilityDefinitionsPerArtifact =
        25;

    private const int MaximumApplicabilityValuesPerArtifact =
        100;

    private const int MaximumApplicabilityFilterTokens =
        100;

    private sealed record NormalizedApplicabilitySelection(
        Guid DefinitionId,
        IReadOnlyList<Guid> ValueIds);

    private sealed record ResolvedApplicabilityValue(
        ArtifactApplicabilityValue Value);

    private sealed record ResolvedApplicabilitySelection(
        ArtifactApplicabilityDefinition Definition,
        IReadOnlyList<ResolvedApplicabilityValue> Values);

    public async Task<
        OrganizationArtifactApplicabilityMutationResult>
        ReplaceApplicabilityAsync(
            ReplaceOrganizationArtifactApplicabilityCommand
                command,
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
                "artifact.applicability.artifact_required",
                "Artifact identifier is required.");
        }

        var artifact =
            await _db.Artifacts
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            command.ArtifactId &&
                        value.OwnerOrganizationId ==
                            command.TargetOrganizationId &&
                        value.OwnershipKind ==
                            OrganizationOwnershipKind &&
                        !value.IsDeleted &&
                        !value.IsArchived,
                    cancellationToken)
            ??
            throw NotFound(
                "artifact.applicability.artifact_not_found",
                "Artifact was not found in the target Organization Artifact Library.");

        if (
            command.ExpectedConcurrencyToken ==
                Guid.Empty ||
            artifact.ConcurrencyToken !=
                command.ExpectedConcurrencyToken)
        {
            throw Conflict(
                "artifact.applicability.concurrency",
                "Artifact applicability changed since it was loaded. Reload before retrying.");
        }

        var normalized =
            NormalizeApplicabilitySelectionInputs(
                command.Selections);

        var currentRows =
            await _db
                .OrganizationArtifactApplicabilitySelections
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.ArtifactId ==
                            artifact.Id)
                .ToListAsync(
                    cancellationToken);

        if (
            ApplicabilityPairSetEquals(
                currentRows,
                normalized))
        {
            return new(
                artifact.Id,
                artifact.ConcurrencyToken,
                ProjectApplicabilityRows(
                    currentRows));
        }

        /*
         * A semantically identical retry above is safe while the
         * published revision is under review. Any actual change below
         * is prohibited until that exact revision is dispositioned.
         */
        EnsureOrganizationArtifactPublicationMutable(
            artifact);

        var resolved =
            await ValidateApplicabilitySelectionsAsync(
                command.TargetOrganizationId,
                normalized,
                cancellationToken);

        var before =
            ProjectApplicabilityRows(
                currentRows);

        _db.OrganizationArtifactApplicabilitySelections
            .RemoveRange(
                currentRows);

        var now =
            DateTime.UtcNow;

        AddApplicabilitySelectionRows(
            artifact.Id,
            command.TargetOrganizationId,
            resolved,
            command.Actor,
            now);

        MarkOrganizationArtifactPublicationDraft(
            artifact);

        artifact.UpdatedAtUtc =
            now;

        artifact.ConcurrencyToken =
            Guid.NewGuid();

        AddAudit(
            command.TargetOrganizationId,
            null,
            artifact.Id,
            artifact.CurrentVersionId,
            "artifact.applicability.replaced",
            command.Actor,
            new
            {
                Before =
                    before.Select(
                        selection =>
                            new
                            {
                                selection.DefinitionId,
                                selection.StableKey,
                                Values =
                                    selection.Values.Select(
                                        value =>
                                            new
                                            {
                                                value.ValueId,
                                                value.StableKey
                                            })
                            }),

                After =
                    ToApplicabilityAuditDetails(
                        resolved)
            },
            now);

        await SaveAsync(
            cancellationToken);

        return new(
            artifact.Id,
            artifact.ConcurrencyToken,
            await LoadArtifactApplicabilityAsync(
                command.TargetOrganizationId,
                artifact.Id,
                cancellationToken));
    }

    private IQueryable<Artifact>
        ApplyApplicabilityFilters(
            IQueryable<Artifact> artifactQuery,
            Guid targetOrganizationId,
            IReadOnlyList<string>? filters)
    {
        var parsed =
            ParseApplicabilityFilters(
                filters);

        foreach (var filter in parsed)
        {
            var definitionKey =
                filter.Key;

            var valueKeys =
                filter.Value;

            artifactQuery =
                artifactQuery.Where(
                    artifact =>
                        _db
                            .OrganizationArtifactApplicabilitySelections
                            .Any(
                                selection =>
                                    selection.TargetOrganizationId ==
                                        targetOrganizationId &&
                                    selection.ArtifactId ==
                                        artifact.Id &&
                                    selection
                                        .DefinitionStableKeySnapshot ==
                                        definitionKey &&
                                    valueKeys.Contains(
                                        selection
                                            .ValueStableKeySnapshot)));
        }

        return artifactQuery;
    }

    private static IReadOnlyDictionary<
        string,
        string[]>
        ParseApplicabilityFilters(
            IReadOnlyList<string>? filters)
    {
        if (
            filters is null ||
            filters.Count == 0)
        {
            return new Dictionary<
                string,
                string[]>(
                StringComparer.Ordinal);
        }

        if (
            filters.Count >
            MaximumApplicabilityFilterTokens)
        {
            throw Validation(
                "artifact.library.applicability_filter_limit",
                $"Artifact applicability filtering cannot exceed {MaximumApplicabilityFilterTokens} selections.");
        }

        var grouped =
            new Dictionary<
                string,
                HashSet<string>>(
                StringComparer.Ordinal);

        foreach (var raw in filters)
        {
            var token =
                raw?.Trim() ??
                string.Empty;

            if (
                token.Length == 0 ||
                token.Length > 300)
            {
                throw Validation(
                    "artifact.library.applicability_filter_invalid",
                    "Artifact applicability filters must use definition-key:value-key tokens.");
            }

            var separatorIndex =
                token.IndexOf(
                    ':');

            if (
                separatorIndex <= 0 ||
                separatorIndex ==
                    token.Length - 1 ||
                token.IndexOf(
                    ':',
                    separatorIndex + 1) >=
                    0)
            {
                throw Validation(
                    "artifact.library.applicability_filter_invalid",
                    "Artifact applicability filters must use definition-key:value-key tokens.");
            }

            var definitionKey =
                token[..separatorIndex]
                    .Trim()
                    .ToLowerInvariant();

            var valueKey =
                token[(separatorIndex + 1)..]
                    .Trim()
                    .ToLowerInvariant();

            if (
                !IsStableKeyToken(
                    definitionKey) ||
                !IsStableKeyToken(
                    valueKey))
            {
                throw Validation(
                    "artifact.library.applicability_filter_invalid",
                    "Artifact applicability filters contain an invalid stable key.");
            }

            if (
                !grouped.TryGetValue(
                    definitionKey,
                    out var values))
            {
                values =
                    new HashSet<string>(
                        StringComparer.Ordinal);

                grouped[
                    definitionKey] =
                    values;
            }

            values.Add(
                valueKey);
        }

        return grouped.ToDictionary(
            value =>
                value.Key,
            value =>
                value.Value
                    .OrderBy(
                        item => item,
                        StringComparer.Ordinal)
                    .ToArray(),
            StringComparer.Ordinal);
    }

    private static bool IsStableKeyToken(
        string value)
    {
        if (
            value.Length == 0 ||
            value.Length > 128)
        {
            return false;
        }

        var previousSeparator =
            false;

        foreach (var character in value)
        {
            var alphanumeric =
                character is >= 'a' and <= 'z' ||
                character is >= '0' and <= '9';

            if (alphanumeric)
            {
                previousSeparator =
                    false;

                continue;
            }

            if (
                character != '-' ||
                previousSeparator)
            {
                return false;
            }

            previousSeparator =
                true;
        }

        return
            value[0] != '-' &&
            value[^1] != '-';
    }

    private static IReadOnlyList<
        NormalizedApplicabilitySelection>
        NormalizeApplicabilitySelectionInputs(
            IReadOnlyList<
                OrganizationArtifactApplicabilitySelectionInput>?
                selections)
    {
        if (
            selections is null ||
            selections.Count == 0)
        {
            return Array.Empty<
                NormalizedApplicabilitySelection>();
        }

        if (
            selections.Count >
            MaximumApplicabilityDefinitionsPerArtifact)
        {
            throw Validation(
                "artifact.applicability.definition_limit",
                $"An Artifact cannot contain more than {MaximumApplicabilityDefinitionsPerArtifact} applicability fields.");
        }

        var seenDefinitions =
            new HashSet<Guid>();

        var totalValues =
            0;

        var normalized =
            new List<
                NormalizedApplicabilitySelection>(
                selections.Count);

        foreach (var selection in selections)
        {
            if (
                selection.DefinitionId ==
                    Guid.Empty ||
                !seenDefinitions.Add(
                    selection.DefinitionId))
            {
                throw Validation(
                    "artifact.applicability.definition_invalid",
                    "Artifact applicability definitions must contain unique, non-empty identifiers.");
            }

            var requestedValues =
                selection.ValueIds ??
                Array.Empty<Guid>();

            if (
                requestedValues.Count ==
                0)
            {
                throw Validation(
                    "artifact.applicability.value_required",
                    "Each selected applicability field requires at least one value.");
            }

            if (
                requestedValues.Any(
                    value =>
                        value == Guid.Empty))
            {
                throw Validation(
                    "artifact.applicability.value_invalid",
                    "Applicability value identifiers cannot be empty.");
            }

            var valueIds =
                requestedValues
                    .Distinct()
                    .OrderBy(
                        value => value)
                    .ToArray();

            if (
                valueIds.Length !=
                requestedValues.Count)
            {
                throw Validation(
                    "artifact.applicability.value_duplicate",
                    "Applicability selections cannot contain duplicate values.");
            }

            totalValues +=
                valueIds.Length;

            if (
                totalValues >
                MaximumApplicabilityValuesPerArtifact)
            {
                throw Validation(
                    "artifact.applicability.value_limit",
                    $"An Artifact cannot contain more than {MaximumApplicabilityValuesPerArtifact} applicability values.");
            }

            normalized.Add(
                new(
                    selection.DefinitionId,
                    valueIds));
        }

        return normalized;
    }

    private async Task<
        IReadOnlyList<
            ResolvedApplicabilitySelection>>
        ValidateApplicabilitySelectionsAsync(
            Guid targetOrganizationId,
            IReadOnlyList<
                NormalizedApplicabilitySelection>
                selections,
            CancellationToken cancellationToken)
    {
        if (selections.Count == 0)
        {
            return Array.Empty<
                ResolvedApplicabilitySelection>();
        }

        var definitionIds =
            selections
                .Select(
                    value =>
                        value.DefinitionId)
                .ToArray();

        var definitions =
            await _db
                .ArtifactApplicabilityDefinitions
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        definitionIds.Contains(
                            value.Id) &&
                        value.IsActive &&
                        !value.IsArchived)
                .ToListAsync(
                    cancellationToken);

        if (
            definitions.Count !=
            definitionIds.Length)
        {
            throw Validation(
                "artifact.applicability.definition_unavailable",
                "One or more applicability definitions are missing, inactive, archived, or outside the target Organization.");
        }

        var requestedValueIds =
            selections
                .SelectMany(
                    value =>
                        value.ValueIds)
                .Distinct()
                .ToArray();

        var values =
            await _db
                .ArtifactApplicabilityValues
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        requestedValueIds.Contains(
                            value.Id) &&
                        value.IsActive &&
                        !value.IsArchived)
                .ToListAsync(
                    cancellationToken);

        if (
            values.Count !=
            requestedValueIds.Length)
        {
            throw Validation(
                "artifact.applicability.value_unavailable",
                "One or more applicability values are missing, inactive, archived, or outside the target Organization.");
        }

        var resolved =
            new List<
                ResolvedApplicabilitySelection>(
                selections.Count);

        foreach (var requested in selections)
        {
            var definition =
                definitions.Single(
                    value =>
                        value.Id ==
                        requested.DefinitionId);

            var definitionValues =
                values
                    .Where(
                        value =>
                            requested.ValueIds.Contains(
                                value.Id))
                    .ToArray();

            if (
                definitionValues.Any(
                    value =>
                        value
                            .ArtifactApplicabilityDefinitionId !=
                        definition.Id))
            {
                throw Validation(
                    "artifact.applicability.value_definition_mismatch",
                    "An applicability value does not belong to its selected definition.");
            }

            if (
                string.Equals(
                    definition.SelectionMode,
                    ArtifactApplicabilitySelectionModes.Single,
                    StringComparison.Ordinal) &&
                definitionValues.Length != 1)
            {
                throw Validation(
                    "artifact.applicability.single_selection_required",
                    $"Applicability field '{definition.Name}' permits exactly one selected value.");
            }

            resolved.Add(
                new(
                    definition,
                    definitionValues
                        .OrderBy(
                            value =>
                                value.DisplayOrder)
                        .ThenBy(
                            value =>
                                value.Name)
                        .ThenBy(
                            value =>
                                value.StableKey)
                        .Select(
                            value =>
                                new ResolvedApplicabilityValue(
                                    value))
                        .ToArray()));
        }

        return resolved
            .OrderBy(
                value =>
                    value.Definition.DisplayOrder)
            .ThenBy(
                value =>
                    value.Definition.Name)
            .ThenBy(
                value =>
                    value.Definition.StableKey)
            .ToArray();
    }

    private void AddApplicabilitySelectionRows(
        Guid artifactId,
        Guid targetOrganizationId,
        IReadOnlyList<
            ResolvedApplicabilitySelection>
            selections,
        DefinitionActorContext actor,
        DateTime addedAtUtc)
    {
        foreach (var selection in selections)
        {
            foreach (var selectedValue in selection.Values)
            {
                _db.OrganizationArtifactApplicabilitySelections
                    .Add(
                        new OrganizationArtifactApplicabilitySelection
                        {
                            TargetOrganizationId =
                                targetOrganizationId,

                            ArtifactId =
                                artifactId,

                            ArtifactApplicabilityDefinitionId =
                                selection.Definition.Id,

                            ArtifactApplicabilityValueId =
                                selectedValue.Value.Id,

                            DefinitionStableKeySnapshot =
                                selection.Definition.StableKey,

                            DefinitionNameSnapshot =
                                selection.Definition.Name,

                            SelectionModeSnapshot =
                                selection.Definition.SelectionMode,

                            ValueStableKeySnapshot =
                                selectedValue.Value.StableKey,

                            ValueNameSnapshot =
                                selectedValue.Value.Name,

                            AddedByUserId =
                                actor.UserId!.Value,

                            ActorOrganizationId =
                                actor.ActorOrganizationId,

                            AccessPath =
                                actor.AccessPath!,

                            Designation =
                                actor.Designation,

                            AccessGrantId =
                                actor.AccessGrantId,

                            AddedAtUtc =
                                addedAtUtc
                        });
            }
        }
    }

    private async Task<
        IReadOnlyList<
            OrganizationArtifactApplicabilitySelectionResult>>
        LoadArtifactApplicabilityAsync(
            Guid targetOrganizationId,
            Guid artifactId,
            CancellationToken cancellationToken)
    {
        var rows =
            await _db
                .OrganizationArtifactApplicabilitySelections
                .AsNoTracking()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ArtifactId ==
                            artifactId)
                .OrderBy(
                    value =>
                        value.DefinitionNameSnapshot)
                .ThenBy(
                    value =>
                        value.DefinitionStableKeySnapshot)
                .ThenBy(
                    value =>
                        value.ValueNameSnapshot)
                .ThenBy(
                    value =>
                        value.ValueStableKeySnapshot)
                .ThenBy(
                    value =>
                        value.Id)
                .ToListAsync(
                    cancellationToken);

        return ProjectApplicabilityRows(
            rows);
    }

    private static IReadOnlyList<
        OrganizationArtifactApplicabilitySelectionResult>
        ProjectApplicabilityRows(
            IReadOnlyCollection<
                OrganizationArtifactApplicabilitySelection>
                rows)
    {
        return rows
            .GroupBy(
                value =>
                    new
                    {
                        value.ArtifactApplicabilityDefinitionId,
                        value.DefinitionStableKeySnapshot,
                        value.DefinitionNameSnapshot,
                        value.SelectionModeSnapshot
                    })
            .OrderBy(
                group =>
                    group.Key.DefinitionNameSnapshot)
            .ThenBy(
                group =>
                    group.Key.DefinitionStableKeySnapshot)
            .Select(
                group =>
                    new OrganizationArtifactApplicabilitySelectionResult(
                        group.Key
                            .ArtifactApplicabilityDefinitionId,
                        group.Key
                            .DefinitionStableKeySnapshot,
                        group.Key
                            .DefinitionNameSnapshot,
                        group.Key
                            .SelectionModeSnapshot,
                        group
                            .OrderBy(
                                value =>
                                    value.ValueNameSnapshot)
                            .ThenBy(
                                value =>
                                    value.ValueStableKeySnapshot)
                            .Select(
                                value =>
                                    new OrganizationArtifactApplicabilityValueSelectionResult(
                                        value.ArtifactApplicabilityValueId,
                                        value.ValueStableKeySnapshot,
                                        value.ValueNameSnapshot))
                            .ToArray()))
            .ToArray();
    }

    private async Task EnsureApplicabilityIntentMatchesAsync(
        Guid artifactId,
        IReadOnlyList<
            NormalizedApplicabilitySelection>
            requested,
        CancellationToken cancellationToken)
    {
        var current =
            await _db
                .OrganizationArtifactApplicabilitySelections
                .AsNoTracking()
                .Where(
                    value =>
                        value.ArtifactId ==
                            artifactId)
                .Select(
                    value =>
                        new
                        {
                            DefinitionId =
                                value
                                    .ArtifactApplicabilityDefinitionId,

                            ValueId =
                                value
                                    .ArtifactApplicabilityValueId
                        })
                .ToListAsync(
                    cancellationToken);

        var currentPairs =
            current
                .Select(
                    value =>
                        (
                            value.DefinitionId,
                            value.ValueId
                        ))
                .ToHashSet();

        var requestedPairs =
            requested
                .SelectMany(
                    selection =>
                        selection.ValueIds.Select(
                            valueId =>
                                (
                                    selection.DefinitionId,
                                    ValueId:
                                        valueId
                                )))
                .ToHashSet();

        if (
            !currentPairs.SetEquals(
                requestedPairs))
        {
            throw Conflict(
                "artifact.library.operation_reused",
                "Origin operation identifier was already used for a different Artifact creation intent.");
        }
    }

    private static bool ApplicabilityPairSetEquals(
        IReadOnlyCollection<
            OrganizationArtifactApplicabilitySelection>
            current,
        IReadOnlyList<
            NormalizedApplicabilitySelection>
            requested)
    {
        var currentPairs =
            current
                .Select(
                    value =>
                        (
                            value
                                .ArtifactApplicabilityDefinitionId,
                            value
                                .ArtifactApplicabilityValueId
                        ))
                .ToHashSet();

        var requestedPairs =
            requested
                .SelectMany(
                    selection =>
                        selection.ValueIds.Select(
                            valueId =>
                                (
                                    selection.DefinitionId,
                                    ValueId:
                                        valueId
                                )))
                .ToHashSet();

        return currentPairs.SetEquals(
            requestedPairs);
    }

    private static object ToApplicabilityAuditDetails(
        IReadOnlyList<
            ResolvedApplicabilitySelection>
            selections)
    {
        return selections
            .Select(
                selection =>
                    new
                    {
                        DefinitionId =
                            selection.Definition.Id,

                        DefinitionStableKey =
                            selection.Definition.StableKey,

                        SelectionMode =
                            selection.Definition.SelectionMode,

                        Values =
                            selection.Values.Select(
                                value =>
                                    new
                                    {
                                        ValueId =
                                            value.Value.Id,

                                        ValueStableKey =
                                            value.Value.StableKey
                                    })
                    })
            .ToArray();
    }
}
