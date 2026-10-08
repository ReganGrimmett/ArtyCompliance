using System.Text.Json;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Frameworks;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed partial class OrganizationArtifactTenantService
{
    private const int MaximumObjectiveMappingsPerArtifact =
        500;

    private const int MaximumExpectedFileExtensions =
        25;

    private sealed record NormalizedObjectiveMapping(
        Guid FrameworkId,
        Guid FrameworkVersionId,
        Guid FrameworkNodeId,
        Guid LogicalNodeId,
        string? MappingRationale);

    private sealed record ResolvedObjectiveMapping(
        NormalizedObjectiveMapping Requested,
        FrameworkNode Node,
        string? ControlCode,
        string? ControlTitle,
        string? DomainTitle);

    private sealed record NormalizedArtifactConfiguration(
        string? ExpectedFileNamePattern,
        IReadOnlyList<string> ExpectedFileExtensions,
        string ExpectedFileExtensionsJson,
        string? CollectionInstructions,
        string? ReviewerGuidance);
    private sealed record OrganizationArtifactMappingProjection(
        Guid? FrameworkId,
        string? FrameworkName,
        Guid? FrameworkVersionId,
        int ObjectiveMappingCount);

    private static IReadOnlyList<
        NormalizedObjectiveMapping>
        NormalizeObjectiveMappingInputs(
            IReadOnlyList<
                OrganizationArtifactObjectiveMappingInput>?
                mappings)
    {
        if (
            mappings is null ||
            mappings.Count == 0)
        {
            return Array.Empty<
                NormalizedObjectiveMapping>();
        }

        if (
            mappings.Count >
            MaximumObjectiveMappingsPerArtifact)
        {
            throw Validation(
                "artifact.creation.mapping_limit",
                $"An Artifact cannot contain more than {MaximumObjectiveMappingsPerArtifact} Objective mappings.");
        }

        var normalized =
            new List<
                NormalizedObjectiveMapping>(
                mappings.Count);

        var identities =
            new HashSet<
                (Guid FrameworkVersionId, Guid LogicalNodeId)>();

        foreach (var mapping in mappings)
        {
            if (
                mapping.FrameworkId ==
                    Guid.Empty ||
                mapping.FrameworkVersionId ==
                    Guid.Empty ||
                mapping.FrameworkNodeId ==
                    Guid.Empty ||
                mapping.LogicalNodeId ==
                    Guid.Empty)
            {
                throw Validation(
                    "artifact.creation.mapping_identity_invalid",
                    "Artifact Objective mappings require Framework, Framework Version, Framework Node, and logical Objective identifiers.");
            }

            if (
                !identities.Add(
                    (
                        mapping.FrameworkVersionId,
                        mapping.LogicalNodeId
                    )))
            {
                throw Validation(
                    "artifact.creation.mapping_duplicate",
                    "Artifact Objective mappings cannot contain duplicate logical Objectives from the same Framework Version.");
            }

            var rationale =
                Normalize(
                    mapping.MappingRationale);

            ValidateLength(
                rationale,
                4000,
                "Artifact Objective mapping rationale");

            normalized.Add(
                new(
                    mapping.FrameworkId,
                    mapping.FrameworkVersionId,
                    mapping.FrameworkNodeId,
                    mapping.LogicalNodeId,
                    rationale));
        }

        var frameworkIds =
            normalized
                .Select(
                    value =>
                        value.FrameworkId)
                .Distinct()
                .ToArray();

        var frameworkVersionIds =
            normalized
                .Select(
                    value =>
                        value.FrameworkVersionId)
                .Distinct()
                .ToArray();

        if (
            frameworkIds.Length != 1 ||
            frameworkVersionIds.Length != 1)
        {
            throw Validation(
                "artifact.creation.mapping_framework_boundary",
                "A canonical Organization Artifact currently maps to one Framework and one exact Framework Version.");
        }

        return normalized;
    }

    private async Task<
        IReadOnlyList<
            ResolvedObjectiveMapping>>
        ResolveObjectiveMappingsAsync(
            IReadOnlyList<
                NormalizedObjectiveMapping>
                mappings,
            CancellationToken cancellationToken)
    {
        if (mappings.Count == 0)
        {
            return Array.Empty<
                ResolvedObjectiveMapping>();
        }

        var frameworkId =
            mappings[0].FrameworkId;

        var frameworkVersionId =
            mappings[0].FrameworkVersionId;

        var versionValid =
            await _db.FrameworkVersions
                .AsNoTracking()
                .AnyAsync(
                    version =>
                        version.Id ==
                            frameworkVersionId &&
                        version.FrameworkId ==
                            frameworkId &&
                        version.Status ==
                            "Published",
                    cancellationToken);

        if (!versionValid)
        {
            throw Validation(
                "artifact.creation.framework_version_invalid",
                "Artifact Objective mappings require an available published Framework Version belonging to the selected Framework.");
        }

        var requestedNodeIds =
            mappings
                .Select(
                    mapping =>
                        mapping.FrameworkNodeId)
                .Distinct()
                .ToArray();

        var nodes =
            await _db.FrameworkNodes
                .AsNoTracking()
                .Where(
                    node =>
                        node.FrameworkVersionId ==
                            frameworkVersionId &&
                        requestedNodeIds.Contains(
                            node.Id))
                .ToListAsync(
                    cancellationToken);

        if (
            nodes.Count !=
            requestedNodeIds.Length)
        {
            throw Validation(
                "artifact.creation.mapping_node_not_found",
                "One or more selected Objective nodes do not belong to the selected Framework Version.");
        }

        var allVersionNodes =
            await _db.FrameworkNodes
                .AsNoTracking()
                .Where(
                    node =>
                        node.FrameworkVersionId ==
                            frameworkVersionId)
                .ToListAsync(
                    cancellationToken);

        var nodeLookup =
            allVersionNodes.ToDictionary(
                node =>
                    node.Id);

        var selectedLookup =
            nodes.ToDictionary(
                node =>
                    node.Id);

        var resolved =
            new List<
                ResolvedObjectiveMapping>(
                mappings.Count);

        foreach (var mapping in mappings)
        {
            var node =
                selectedLookup[
                    mapping.FrameworkNodeId];

            if (
                node.LogicalNodeId !=
                    mapping.LogicalNodeId)
            {
                throw Validation(
                    "artifact.creation.mapping_logical_identity_mismatch",
                    "A selected Framework Node does not match the supplied stable logical Objective identity.");
            }

            if (
                !node.IsAssessable ||
                (
                    node.CanonicalType !=
                        FrameworkNodeTypes.Objective &&
                    node.CanonicalType !=
                        FrameworkNodeTypes.SubObjective
                ))
            {
                throw Validation(
                    "artifact.creation.mapping_type_invalid",
                    "Organization Artifact mappings require assessable Objective or SubObjective nodes.");
            }

            FrameworkNode? control =
                null;

            FrameworkNode? domain =
                null;

            var visited =
                new HashSet<Guid>();

            var parentId =
                node.ParentNodeId;

            while (
                parentId.HasValue &&
                visited.Add(
                    parentId.Value) &&
                nodeLookup.TryGetValue(
                    parentId.Value,
                    out var parent))
            {
                if (
                    control is null &&
                    (
                        parent.CanonicalType ==
                            "Control" ||
                        parent.CanonicalType ==
                            "Requirement"
                    ))
                {
                    control =
                        parent;
                }

                if (
                    domain is null &&
                    (
                        parent.CanonicalType ==
                            "Domain" ||
                        parent.CanonicalType ==
                            "Family"
                    ))
                {
                    domain =
                        parent;
                }

                parentId =
                    parent.ParentNodeId;
            }

            resolved.Add(
                new(
                    mapping,
                    node,
                    control?.Code,
                    control?.Title,
                    domain?.Title));
        }

        return resolved
            .OrderBy(
                value =>
                    value.Node.SortOrder)
            .ThenBy(
                value =>
                    value.Node.Code)
            .ThenBy(
                value =>
                    value.Node.Id)
            .ToArray();
    }

    private static
        NormalizedArtifactConfiguration?
        NormalizeCreationConfiguration(
            OrganizationArtifactConfigurationInput?
                configuration)
    {
        if (configuration is null)
        {
            return null;
        }

        var expectedFileNamePattern =
            Normalize(
                configuration.ExpectedFileNamePattern);

        ValidateLength(
            expectedFileNamePattern,
            500,
            "Expected file name pattern");

        if (
            expectedFileNamePattern is not null &&
            (
                expectedFileNamePattern.Contains('/') ||
                expectedFileNamePattern.Contains('\\') ||
                expectedFileNamePattern.Contains('\0') ||
                expectedFileNamePattern.Contains('\r') ||
                expectedFileNamePattern.Contains('\n')
            ))
        {
            throw Validation(
                "artifact.creation.expected_filename_invalid",
                "Expected file name patterns cannot contain path separators or control characters.");
        }

        var rawExtensions =
            configuration.ExpectedFileExtensions ??
            Array.Empty<string>();

        if (
            rawExtensions.Count >
            MaximumExpectedFileExtensions)
        {
            throw Validation(
                "artifact.creation.expected_extensions_limit",
                $"An Artifact cannot declare more than {MaximumExpectedFileExtensions} expected file extensions.");
        }

        var expectedExtensions =
            rawExtensions
                .Select(
                    NormalizeExpectedExtension)
                .Distinct(
                    StringComparer.Ordinal)
                .OrderBy(
                    value =>
                        value,
                    StringComparer.Ordinal)
                .ToArray();

        var collectionInstructions =
            Normalize(
                configuration.CollectionInstructions);

        ValidateLength(
            collectionInstructions,
            12000,
            "Artifact collection instructions");

        var reviewerGuidance =
            Normalize(
                configuration.ReviewerGuidance);

        ValidateLength(
            reviewerGuidance,
            12000,
            "Artifact reviewer guidance");

        return new(
            expectedFileNamePattern,
            expectedExtensions,
            JsonSerializer.Serialize(
                expectedExtensions),
            collectionInstructions,
            reviewerGuidance);
    }
    private void AddObjectiveMappingRows(
        Guid artifactId,
        Guid targetOrganizationId,
        IReadOnlyList<
            ResolvedObjectiveMapping>
            mappings,
        DefinitionActorContext actor,
        DateTime createdAtUtc)
    {
        foreach (var mapping in mappings)
        {
            _db.OrganizationArtifactObjectiveMappings
                .Add(
                    new OrganizationArtifactObjectiveMapping
                    {
                        TargetOrganizationId =
                            targetOrganizationId,

                        ArtifactId =
                            artifactId,

                        FrameworkId =
                            mapping.Requested.FrameworkId,

                        FrameworkVersionId =
                            mapping.Requested
                                .FrameworkVersionId,

                        FrameworkNodeId =
                            mapping.Node.Id,

                        LogicalNodeId =
                            mapping.Node.LogicalNodeId,

                        ObjectiveCodeSnapshot =
                            mapping.Node.Code,

                        ObjectiveTitleSnapshot =
                            mapping.Node.Title,

                        ControlCodeSnapshot =
                            mapping.ControlCode,

                        ControlTitleSnapshot =
                            mapping.ControlTitle,

                        DomainTitleSnapshot =
                            mapping.DomainTitle,

                        MappingRationale =
                            mapping.Requested
                                .MappingRationale,

                        CreatedByUserId =
                            actor.UserId!.Value,

                        ActorOrganizationId =
                            actor.ActorOrganizationId,

                        AccessPath =
                            actor.AccessPath!,

                        Designation =
                            actor.Designation,

                        AccessGrantId =
                            actor.AccessGrantId,

                        CreatedAtUtc =
                            createdAtUtc
                    });
        }
    }

    private void AddCreationConfigurationRow(
        Guid artifactId,
        Guid targetOrganizationId,
        NormalizedArtifactConfiguration?
            configuration,
        DefinitionActorContext actor,
        DateTime createdAtUtc,
        Guid? authenticationSourceId = null)
    {
        if (configuration is null)
        {
            return;
        }

        _db.OrganizationArtifactConfigurations
            .Add(
                new OrganizationArtifactConfiguration
                {
                    ArtifactId =
                        artifactId,

                    TargetOrganizationId =
                        targetOrganizationId,

                    ExpectedFileNamePattern =
                        configuration
                            .ExpectedFileNamePattern,

                    ExpectedFileExtensionsJson =
                        configuration
                            .ExpectedFileExtensionsJson,

                    CollectionInstructions =
                        configuration
                            .CollectionInstructions,

                    ReviewerGuidance =
                        configuration
                            .ReviewerGuidance,

                    ArtimationDefinitionId =
                        null,

                    ArtimationVersionId =
                        null,

                    IntegrationConnectionId =
                        authenticationSourceId,

                    ScheduleExpression =
                        null,

                    AutomationConfigurationJson =
                        "{}",

                    CreatedByUserId =
                        actor.UserId!.Value,

                    ActorOrganizationId =
                        actor.ActorOrganizationId,

                    AccessPath =
                        actor.AccessPath!,

                    Designation =
                        actor.Designation,

                    AccessGrantId =
                        actor.AccessGrantId,

                    CreatedAtUtc =
                        createdAtUtc,

                    ConcurrencyToken =
                        Guid.NewGuid()
                });
    }
    private async Task EnsureObjectiveMappingIntentMatchesAsync(
        Guid artifactId,
        IReadOnlyList<
            NormalizedObjectiveMapping>
            expected,
        CancellationToken cancellationToken)
    {
        var actual =
            await _db.OrganizationArtifactObjectiveMappings
                .AsNoTracking()
                .Where(
                    mapping =>
                        mapping.ArtifactId ==
                            artifactId)
                .Select(
                    mapping =>
                        new
                        {
                            mapping.FrameworkId,
                            mapping.FrameworkVersionId,
                            mapping.FrameworkNodeId,
                            mapping.LogicalNodeId,
                            mapping.MappingRationale
                        })
                .ToListAsync(
                    cancellationToken);

        var expectedValues =
            expected
                .Select(
                    mapping =>
                        (
                            mapping.FrameworkId,
                            mapping.FrameworkVersionId,
                            mapping.FrameworkNodeId,
                            mapping.LogicalNodeId,
                            mapping.MappingRationale
                        ))
                .OrderBy(
                    value =>
                        value.FrameworkVersionId)
                .ThenBy(
                    value =>
                        value.LogicalNodeId)
                .ToArray();

        var actualValues =
            actual
                .Select(
                    mapping =>
                        (
                            mapping.FrameworkId,
                            mapping.FrameworkVersionId,
                            mapping.FrameworkNodeId,
                            mapping.LogicalNodeId,
                            mapping.MappingRationale
                        ))
                .OrderBy(
                    value =>
                        value.FrameworkVersionId)
                .ThenBy(
                    value =>
                        value.LogicalNodeId)
                .ToArray();

        if (
            !expectedValues.SequenceEqual(
                actualValues))
        {
            throw Conflict(
                "artifact.library.operation_reused",
                "Origin operation identifier was already used for a different Artifact creation intent.");
        }
    }

    private async Task
        EnsureCreationConfigurationIntentMatchesAsync(
            Guid artifactId,
            NormalizedArtifactConfiguration?
                expected,
            Guid? expectedAuthenticationSourceId,
            CancellationToken cancellationToken)
    {
        var actual =
            await _db.OrganizationArtifactConfigurations
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    configuration =>
                        configuration.ArtifactId ==
                            artifactId,
                    cancellationToken);

        if (
            expected is null &&
            actual is null)
        {
            return;
        }

        /*
         * Automation can be configured after creation.
         * Creation retries compare only creation-owned state.
         */
        if (
            expected is null ||
            actual is null ||
            !string.Equals(
                actual.ExpectedFileNamePattern,
                expected.ExpectedFileNamePattern,
                StringComparison.Ordinal) ||
            !string.Equals(
                actual.ExpectedFileExtensionsJson,
                expected.ExpectedFileExtensionsJson,
                StringComparison.Ordinal) ||
            !string.Equals(
                actual.CollectionInstructions,
                expected.CollectionInstructions,
                StringComparison.Ordinal) ||
            !string.Equals(
                actual.ReviewerGuidance,
                expected.ReviewerGuidance,
                StringComparison.Ordinal) ||
            actual.IntegrationConnectionId !=
                expectedAuthenticationSourceId
        )
        {
            throw Conflict(
                "artifact.library.operation_reused",
                "Origin operation identifier was already used for a different Artifact creation intent.");
        }
    }

    private async Task ValidateAuthenticationSourceAsync(
        Guid targetOrganizationId,
        Guid? authenticationSourceId,
        CancellationToken cancellationToken)
    {
        if (!authenticationSourceId.HasValue)
        {
            return;
        }

        if (authenticationSourceId.Value == Guid.Empty)
        {
            throw Validation(
                "artifact.creation.authentication_source_invalid",
                "Choose an active Authentication Source for this Organization.");
        }

        var available =
            await _db.ArtimationConnections
                .AsNoTracking()
                .AnyAsync(
                    value =>
                        value.Id == authenticationSourceId.Value &&
                        value.TargetOrganizationId == targetOrganizationId &&
                        value.Status == "Active" &&
                        value.CurrentPublishedVersionNumber.HasValue,
                    cancellationToken);

        if (!available)
        {
            throw Validation(
                "artifact.creation.authentication_source_unavailable",
                "Choose an active, published Authentication Source for this Organization.");
        }
    }
    private async Task<
        IReadOnlyList<
            OrganizationArtifactObjectiveMappingResult>>
        LoadObjectiveMappingsAsync(
            Guid targetOrganizationId,
            Guid artifactId,
            CancellationToken cancellationToken)
    {
        return await _db
            .OrganizationArtifactObjectiveMappings
            .AsNoTracking()
            .Where(
                mapping =>
                    mapping.TargetOrganizationId ==
                        targetOrganizationId &&
                    mapping.ArtifactId ==
                        artifactId)
            .OrderBy(
                mapping =>
                    mapping.ObjectiveCodeSnapshot)
            .ThenBy(
                mapping =>
                    mapping.LogicalNodeId)
            .Select(
                mapping =>
                    new OrganizationArtifactObjectiveMappingResult(
                        mapping.Id,
                        mapping.FrameworkId,
                        mapping.FrameworkVersionId,
                        mapping.FrameworkNodeId,
                        mapping.LogicalNodeId,
                        mapping.ObjectiveCodeSnapshot,
                        mapping.ObjectiveTitleSnapshot,
                        mapping.ControlCodeSnapshot,
                        mapping.ControlTitleSnapshot,
                        mapping.DomainTitleSnapshot,
                        mapping.MappingRationale,
                        mapping.CreatedAtUtc,
                        mapping.UpdatedAtUtc))
            .ToArrayAsync(
                cancellationToken);
    }

    private async Task<
        OrganizationArtifactConfigurationResult?>
        LoadCreationConfigurationAsync(
            Guid targetOrganizationId,
            Guid artifactId,
            CancellationToken cancellationToken)
    {
        var value =
            await _db.OrganizationArtifactConfigurations
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    configuration =>
                        configuration.TargetOrganizationId ==
                            targetOrganizationId &&
                        configuration.ArtifactId ==
                            artifactId,
                    cancellationToken);

        if (value is null)
        {
            return null;
        }

        var extensions =
            JsonSerializer.Deserialize<string[]>(
                value.ExpectedFileExtensionsJson)
            ??
            Array.Empty<string>();

        return new(
            value.ExpectedFileNamePattern,
            extensions,
            value.CollectionInstructions,
            value.ReviewerGuidance,
            value.ArtimationDefinitionId,
            value.ArtimationVersionId,
            value.IntegrationConnectionId,
            value.ScheduleExpression,
            value.AutomationConfigurationJson,
            value.ConcurrencyToken);
    }

    private async Task<
        OrganizationArtifactMappingProjection>
        LoadOrganizationArtifactMappingProjectionAsync(
            Guid artifactId,
            CancellationToken cancellationToken)
    {
        var rows =
            await _db
                .OrganizationArtifactObjectiveMappings
                .AsNoTracking()
                .Where(
                    mapping =>
                        mapping.ArtifactId ==
                            artifactId)
                .ToListAsync(
                    cancellationToken);

        if (rows.Count == 0)
        {
            return new(
                null,
                null,
                null,
                0);
        }

        var frameworkId =
            rows[0].FrameworkId;

        var frameworkVersionId =
            rows[0].FrameworkVersionId;

        var frameworkName =
            await _db.Frameworks
                .AsNoTracking()
                .Where(
                    framework =>
                        framework.Id ==
                            frameworkId)
                .Select(
                    framework =>
                        framework.Name)
                .SingleOrDefaultAsync(
                    cancellationToken);

        return new(
            frameworkId,
            frameworkName,
            frameworkVersionId,
            rows
                .Select(
                    mapping =>
                        mapping.LogicalNodeId)
                .Distinct()
                .Count());
    }

    private static string NormalizeExpectedExtension(
        string value)
    {
        var normalized =
            value?.Trim()
                .ToLowerInvariant()
            ??
            string.Empty;

        if (
            normalized.Length == 0)
        {
            throw Validation(
                "artifact.creation.expected_extension_invalid",
                "Expected file extensions cannot be empty.");
        }

        if (
            !normalized.StartsWith(
                '.'))
        {
            normalized =
                "." + normalized;
        }

        if (
            normalized.Length >
                32 ||
            normalized.Length <
                2)
        {
            throw Validation(
                "artifact.creation.expected_extension_invalid",
                "Expected file extensions must be between 2 and 32 characters.");
        }

        foreach (
            var character
            in normalized[1..])
        {
            if (
                !char.IsAsciiLetterOrDigit(
                    character) &&
                character !=
                    '.' &&
                character !=
                    '_' &&
                character !=
                    '-' &&
                character !=
                    '+')
            {
                throw Validation(
                    "artifact.creation.expected_extension_invalid",
                    "Expected file extensions contain an invalid character.");
            }
        }

        return normalized;
    }

    private static Guid? NormalizeOptionalGuid(
        Guid? value,
        string field)
    {
        if (!value.HasValue)
        {
            return null;
        }

        if (
            value.Value ==
            Guid.Empty)
        {
            throw Validation(
                "artifact.creation.identity_invalid",
                $"{field} identifier cannot be empty.");
        }

        return value;
    }
}
