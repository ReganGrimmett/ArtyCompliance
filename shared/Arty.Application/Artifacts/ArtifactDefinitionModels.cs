using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Arty.Application.Artifacts;

public static class ArtifactDefinitionSourceTypes
{
    public const string Arty =
        "Arty";

    public const string Framework =
        "Framework";

    public const string Provider =
        "Provider";

    public const string Customer =
        "Customer";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Arty,
                Framework,
                Provider,
                Customer
            },
            StringComparer.Ordinal);
}

public static class ArtifactRequirementLevels
{
    public const string Required =
        "Required";

    public const string Optional =
        "Optional";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Required,
                Optional
            },
            StringComparer.Ordinal);
}

public static class ArtifactCollectionMethods
{
    public const string Manual =
        "Manual";

    public const string Automatic =
        "Automatic";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Manual,
                Automatic,
                Upload,
                Artimation,
                Integration,
                ComplianceOperations,
                ProviderDelivered
            },
            StringComparer.Ordinal);
    public const string Upload =
        "Upload";
    public const string Artimation =
        "Artimation";
    public const string Integration =
        "Integration";
    public const string ComplianceOperations =
        "ComplianceOperations";
    public const string ProviderDelivered =
        "ProviderDelivered";
}

public static class ArtifactDefinitionMappingScopes
{
    public const string Framework =
        "Framework";

    public const string Node =
        "Node";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Framework,
                Node
            },
            StringComparer.Ordinal);
}

public static class ArtifactDefinitionRelationshipTypes
{
    public const string Control =
        "Control";

    public const string Objective =
        "Objective";

    public const string SubObjective =
        "SubObjective";

    public const string Technology =
        "Technology";

    public const string Document =
        "Document";

    public const string Policy =
        "Policy";

    public const string Procedure =
        "Procedure";

    public const string Finding =
        "Finding";

    public const string Poam =
        "POAM";

    public const string Crm =
        "CRM";

    public const string Srm =
        "SRM";

    public const string Inheritance =
        "Inheritance";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Control,
                Objective,
                SubObjective,
                Technology,
                Document,
                Policy,
                Procedure,
                Finding,
                Poam,
                Crm,
                Srm,
                Inheritance
            },
            StringComparer.Ordinal);

    public static IReadOnlySet<string>
        FrameworkNodeTypes { get; } =
            new HashSet<string>(
                new[]
                {
                    Control,
                    Objective,
                    SubObjective
                },
                StringComparer.Ordinal);
}

public static class ArtifactReferenceModes
{
    public const string Live =
        "Live";

    public const string Pinned =
        "Pinned";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Live,
                Pinned
            },
            StringComparer.Ordinal);
}
public static class AssessmentArtifactRequirementStatuses
{
    public const string Pending =
        "Pending";

    public const string InProgress =
        "In Progress";

    public const string Satisfied =
        "Satisfied";

    public const string Waived =
        "Waived";

    public const string NotApplicable =
        "Not Applicable";
}

public sealed record ArtifactDefinitionFrameworkMappingInput(
    Guid FrameworkId,
    Guid FrameworkVersionId,
    Guid? LogicalNodeId,
    string MappingScope);

public sealed record ArtifactDefinitionRelationshipInput(
    string RelationshipType,
    Guid TargetId,
    string ReferenceMode =
        ArtifactReferenceModes.Live,
    Guid? TargetVersionId =
        null,
    Guid? LogicalNodeId =
        null);

public sealed record ArtifactDefinitionDraft(
    string Name,
    string? Description,
    string ArtifactType,
    string RequirementLevel,
    string CollectionMethod,
    string? CollectionInstructions,
    string ExpectedEvidenceMetadataJson,
    Guid? CustomFieldSchemaRegistryId,
    int? CustomFieldSchemaVersionNumber,
    Guid? ArtimationDefinitionId,
    Guid? ArtimationVersionId,
    DateTime? EffectiveFromUtc,
    DateTime? EffectiveToUtc,
    IReadOnlyList<ArtifactDefinitionFrameworkMappingInput>
        FrameworkMappings,
    IReadOnlyList<ArtifactDefinitionRelationshipInput>
        Relationships,
    ArtifactApplicabilityDraft? Applicability =
        null);

public sealed record ArtifactDefinitionValidationError(
    string Code,
    string Path,
    string Message);

public sealed class ArtifactDefinitionValidationResult
{
    public ArtifactDefinitionValidationResult(
        IReadOnlyList<ArtifactDefinitionValidationError> errors)
    {
        Errors =
            errors ??
            throw new ArgumentNullException(
                nameof(errors));
    }

    public IReadOnlyList<ArtifactDefinitionValidationError>
        Errors { get; }

    public bool IsValid =>
        Errors.Count == 0;
}

public static class ArtifactDefinitionValidator
{
    private static readonly Regex StableKeyPattern =
        new(
            "^[a-z][a-z0-9._-]{0,127}$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    public static ArtifactDefinitionValidationResult
        ValidateSource(
            string sourceType,
            Guid? sourceOrganizationId)
    {
        var errors =
            new List<ArtifactDefinitionValidationError>();

        if (!ArtifactDefinitionSourceTypes.All.Contains(
                sourceType))
        {
            errors.Add(
                Error(
                    "artifact_definition.source.invalid",
                    "$.sourceType",
                    "Artifact definition source type is invalid."));

            return new ArtifactDefinitionValidationResult(
                errors);
        }

        if (
            (
                sourceType ==
                    ArtifactDefinitionSourceTypes.Provider ||
                sourceType ==
                    ArtifactDefinitionSourceTypes.Customer
            ) &&
            !sourceOrganizationId.HasValue)
        {
            errors.Add(
                Error(
                    "artifact_definition.source.organization_required",
                    "$.sourceOrganizationId",
                    "Provider and Customer definitions require a source organization."));
        }

        if (
            (
                sourceType ==
                    ArtifactDefinitionSourceTypes.Arty ||
                sourceType ==
                    ArtifactDefinitionSourceTypes.Framework
            ) &&
            sourceOrganizationId.HasValue)
        {
            errors.Add(
                Error(
                    "artifact_definition.source.organization_forbidden",
                    "$.sourceOrganizationId",
                    "Arty and Framework definitions cannot contain a source organization."));
        }

        return new ArtifactDefinitionValidationResult(
            errors);
    }

    public static ArtifactDefinitionValidationResult
        Validate(
            ArtifactDefinitionDraft draft)
    {
        ArgumentNullException.ThrowIfNull(
            draft);

        var errors =
            new List<ArtifactDefinitionValidationError>();

        if (string.IsNullOrWhiteSpace(
                draft.Name) ||
            draft.Name.Trim().Length > 250)
        {
            errors.Add(
                Error(
                    "artifact_definition.name.invalid",
                    "$.name",
                    "Artifact definition name is required and may not exceed 250 characters."));
        }

        if (draft.Description?.Length > 4000)
        {
            errors.Add(
                Error(
                    "artifact_definition.description.too_long",
                    "$.description",
                    "Artifact definition description may not exceed 4000 characters."));
        }

        if (string.IsNullOrWhiteSpace(
                draft.ArtifactType) ||
            !StableKeyPattern.IsMatch(
                draft.ArtifactType))
        {
            errors.Add(
                Error(
                    "artifact_definition.type.invalid",
                    "$.artifactType",
                    "Artifact type must use the stable lowercase key format."));
        }

        if (!ArtifactRequirementLevels.All.Contains(
                draft.RequirementLevel))
        {
            errors.Add(
                Error(
                    "artifact_definition.requirement_level.invalid",
                    "$.requirementLevel",
                    "Requirement level must be Required or Optional."));
        }

        if (!ArtifactCollectionMethods.All.Contains(
                draft.CollectionMethod))
        {
            errors.Add(
                Error(
                    "artifact_definition.collection_method.invalid",
                    "$.collectionMethod",
                    "Collection method must be Manual or Automatic."));
        }

        if (draft.CollectionInstructions?.Length >
            12000)
        {
            errors.Add(
                Error(
                    "artifact_definition.instructions.too_long",
                    "$.collectionInstructions",
                    "Collection instructions may not exceed 12000 characters."));
        }

        ValidateCollectionBinding(
            draft,
            errors);

        ValidateExpectedMetadata(
            draft.ExpectedEvidenceMetadataJson,
            errors);

        ValidateCustomFieldSchemaBinding(
            draft,
            errors);

        ValidateEffectiveDates(
            draft,
            errors);

        ValidateFrameworkMappings(
            draft.FrameworkMappings,
            errors);

        ValidateRelationships(
            draft.Relationships,
            errors);

        return new ArtifactDefinitionValidationResult(
            errors);
    }

    private static void ValidateCollectionBinding(
        ArtifactDefinitionDraft draft,
        ICollection<ArtifactDefinitionValidationError> errors)
    {
        if (draft.CollectionMethod ==
            ArtifactCollectionMethods.Automatic)
        {
            if (!draft.ArtimationDefinitionId.HasValue ||
                !draft.ArtimationVersionId.HasValue)
            {
                errors.Add(
                    Error(
                        "artifact_definition.artimation.required",
                        "$.artimation",
                        "Automatic collection requires an exact Artimation definition and version."));
            }

            return;
        }

        if (draft.CollectionMethod ==
                ArtifactCollectionMethods.Manual &&
            (
                draft.ArtimationDefinitionId.HasValue ||
                draft.ArtimationVersionId.HasValue
            ))
        {
            errors.Add(
                Error(
                    "artifact_definition.artimation.forbidden",
                    "$.artimation",
                    "Manual collection cannot reference an Artimation definition or version."));
        }
    }

    private static void ValidateExpectedMetadata(
        string json,
        ICollection<ArtifactDefinitionValidationError> errors)
    {
        if (string.IsNullOrWhiteSpace(
                json))
        {
            errors.Add(
                Error(
                    "artifact_definition.expected_metadata.required",
                    "$.expectedEvidenceMetadataJson",
                    "Expected evidence metadata must contain a JSON object."));

            return;
        }

        try
        {
            using var document =
                JsonDocument.Parse(
                    json);

            if (document.RootElement.ValueKind !=
                JsonValueKind.Object)
            {
                errors.Add(
                    Error(
                        "artifact_definition.expected_metadata.object_required",
                        "$.expectedEvidenceMetadataJson",
                        "Expected evidence metadata must be a JSON object."));
            }
        }
        catch (JsonException)
        {
            errors.Add(
                Error(
                    "artifact_definition.expected_metadata.invalid_json",
                    "$.expectedEvidenceMetadataJson",
                    "Expected evidence metadata must contain valid JSON."));
        }
    }

    private static void ValidateCustomFieldSchemaBinding(
        ArtifactDefinitionDraft draft,
        ICollection<ArtifactDefinitionValidationError> errors)
    {
        var hasRegistry =
            draft.CustomFieldSchemaRegistryId.HasValue;

        var hasVersion =
            draft.CustomFieldSchemaVersionNumber.HasValue;

        if (hasRegistry != hasVersion)
        {
            errors.Add(
                Error(
                    "artifact_definition.custom_schema.incomplete",
                    "$.customFieldSchema",
                    "Custom field schema registry and version must be supplied together."));
        }

        if (draft.CustomFieldSchemaVersionNumber.HasValue &&
            draft.CustomFieldSchemaVersionNumber.Value <= 0)
        {
            errors.Add(
                Error(
                    "artifact_definition.custom_schema.version_invalid",
                    "$.customFieldSchemaVersionNumber",
                    "Custom field schema version must be greater than zero."));
        }
    }

    private static void ValidateEffectiveDates(
        ArtifactDefinitionDraft draft,
        ICollection<ArtifactDefinitionValidationError> errors)
    {
        if (
            draft.EffectiveFromUtc.HasValue &&
            draft.EffectiveToUtc.HasValue &&
            draft.EffectiveToUtc.Value <=
                draft.EffectiveFromUtc.Value)
        {
            errors.Add(
                Error(
                    "artifact_definition.effective_dates.invalid",
                    "$.effectiveToUtc",
                    "Effective end date must be later than the effective start date."));
        }
    }

    private static void ValidateFrameworkMappings(
        IReadOnlyList<ArtifactDefinitionFrameworkMappingInput> mappings,
        ICollection<ArtifactDefinitionValidationError> errors)
    {
        if (mappings is null)
        {
            errors.Add(
                Error(
                    "artifact_definition.framework_mappings.required",
                    "$.frameworkMappings",
                    "Framework mappings collection is required."));

            return;
        }

        var identities =
            new HashSet<string>(
                StringComparer.Ordinal);

        for (
            var index = 0;
            index < mappings.Count;
            index++)
        {
            var mapping =
                mappings[index];

            var path =
                $"$.frameworkMappings[{index}]";

            if (mapping.FrameworkId ==
                    Guid.Empty ||
                mapping.FrameworkVersionId ==
                    Guid.Empty)
            {
                errors.Add(
                    Error(
                        "artifact_definition.framework_mapping.framework_required",
                        path,
                        "Framework and framework version IDs are required."));
            }

            if (!string.Equals(
                    mapping.MappingScope,
                    ArtifactDefinitionMappingScopes.Node,
                    StringComparison.Ordinal))
            {
                errors.Add(
                    Error(
                        "artifact_definition.framework_mapping.scope_invalid",
                        $"{path}.mappingScope",
                        "Only direct control or requirement node mappings are allowed."));
            }

            if (
                mapping.MappingScope ==
                    ArtifactDefinitionMappingScopes.Node &&
                (
                    !mapping.LogicalNodeId.HasValue ||
                    mapping.LogicalNodeId.Value ==
                        Guid.Empty
                ))
            {
                errors.Add(
                    Error(
                        "artifact_definition.framework_mapping.node_required",
                        $"{path}.logicalNodeId",
                        "Node mappings require a stable logical node ID."));
            }

            if (
                mapping.MappingScope ==
                    ArtifactDefinitionMappingScopes.Framework &&
                mapping.LogicalNodeId.HasValue)
            {
                errors.Add(
                    Error(
                        "artifact_definition.framework_mapping.node_forbidden",
                        $"{path}.logicalNodeId",
                        "Framework level mappings cannot specify a logical node ID."));
            }

            var identity =
                string.Join(
                    "|",
                    mapping.FrameworkId,
                    mapping.FrameworkVersionId,
                    mapping.MappingScope,
                    mapping.LogicalNodeId);

            if (!identities.Add(
                    identity))
            {
                errors.Add(
                    Error(
                        "artifact_definition.framework_mapping.duplicate",
                        path,
                        "Duplicate framework mapping detected."));
            }
        }
    }

    private static void ValidateRelationships(
        IReadOnlyList<ArtifactDefinitionRelationshipInput> relationships,
        ICollection<ArtifactDefinitionValidationError> errors)
    {
        if (relationships is null)
        {
            errors.Add(
                Error(
                    "artifact_definition.relationships.required",
                    "$.relationships",
                    "Relationships collection is required."));

            return;
        }

        var identities =
            new HashSet<string>(
                StringComparer.Ordinal);

        for (
            var index = 0;
            index < relationships.Count;
            index++)
        {
            var relationship =
                relationships[index];

            var path =
                $"$.relationships[{index}]";

            if (!ArtifactDefinitionRelationshipTypes.All.Contains(
                    relationship.RelationshipType))
            {
                errors.Add(
                    Error(
                        "artifact_definition.relationship.type_invalid",
                        $"{path}.relationshipType",
                        "Relationship type is not supported."));
            }

            if (relationship.TargetId ==
                Guid.Empty)
            {
                errors.Add(
                    Error(
                        "artifact_definition.relationship.target_required",
                        $"{path}.targetId",
                        "Relationship target ID is required."));
            }

            if (!ArtifactReferenceModes.All.Contains(
                    relationship.ReferenceMode))
            {
                errors.Add(
                    Error(
                        "artifact_definition.relationship.reference_mode_invalid",
                        $"{path}.referenceMode",
                        "Reference mode must be Live or Pinned."));
            }

            if (
                relationship.ReferenceMode ==
                    ArtifactReferenceModes.Pinned &&
                !relationship.TargetVersionId.HasValue)
            {
                errors.Add(
                    Error(
                        "artifact_definition.relationship.pinned_version_required",
                        $"{path}.targetVersionId",
                        "Pinned references require an exact target version."));
            }

            if (
                relationship.ReferenceMode ==
                    ArtifactReferenceModes.Live &&
                relationship.TargetVersionId.HasValue)
            {
                errors.Add(
                    Error(
                        "artifact_definition.relationship.live_version_forbidden",
                        $"{path}.targetVersionId",
                        "Live references cannot pin a target version."));
            }

            var isFrameworkNode =
                ArtifactDefinitionRelationshipTypes
                    .FrameworkNodeTypes
                    .Contains(
                        relationship.RelationshipType);

            if (
                isFrameworkNode &&
                (
                    !relationship.LogicalNodeId.HasValue ||
                    relationship.LogicalNodeId.Value ==
                        Guid.Empty
                ))
            {
                errors.Add(
                    Error(
                        "artifact_definition.relationship.logical_node_required",
                        $"{path}.logicalNodeId",
                        "Control, Objective, and Sub-objective references require a stable logical node ID."));
            }

            if (
                !isFrameworkNode &&
                relationship.LogicalNodeId.HasValue)
            {
                errors.Add(
                    Error(
                        "artifact_definition.relationship.logical_node_forbidden",
                        $"{path}.logicalNodeId",
                        "Logical node IDs are reserved for framework node references."));
            }

            var identity =
                string.Join(
                    "|",
                    relationship.RelationshipType,
                    relationship.TargetId,
                    relationship.ReferenceMode,
                    relationship.TargetVersionId,
                    relationship.LogicalNodeId);

            if (!identities.Add(
                    identity))
            {
                errors.Add(
                    Error(
                        "artifact_definition.relationship.duplicate",
                        path,
                        "Duplicate Artifact Definition relationship detected."));
            }
        }
    }
    private static ArtifactDefinitionValidationError Error(
        string code,
        string path,
        string message)
    {
        return new ArtifactDefinitionValidationError(
            code,
            path,
            message);
    }
}

public static class ArtifactDefinitionFingerprint
{
    private static readonly JsonSerializerOptions
        SerializerOptions =
            new()
            {
                PropertyNamingPolicy =
                    JsonNamingPolicy.CamelCase,

                WriteIndented =
                    false
            };

    public static string Compute(
        ArtifactDefinitionDraft draft)
    {
        ArgumentNullException.ThrowIfNull(
            draft);

        var validation =
            ArtifactDefinitionValidator.Validate(
                draft);

        if (!validation.IsValid)
        {
            throw new ArgumentException(
                "Cannot fingerprint an invalid Artifact Definition.",
                nameof(draft));
        }

        var canonical =
            new
            {
                Name =
                    draft.Name.Trim(),

                Description =
                    Normalize(
                        draft.Description),

                ArtifactType =
                    draft.ArtifactType.Trim(),

                RequirementLevel =
                    draft.RequirementLevel,

                CollectionMethod =
                    draft.CollectionMethod,

                CollectionInstructions =
                    Normalize(
                        draft.CollectionInstructions),

                ExpectedEvidenceMetadataJson =
                    CanonicalizeJson(
                        draft.ExpectedEvidenceMetadataJson),

                draft.CustomFieldSchemaRegistryId,
                draft.CustomFieldSchemaVersionNumber,
                draft.ArtimationDefinitionId,
                draft.ArtimationVersionId,
                draft.EffectiveFromUtc,
                draft.EffectiveToUtc,

                FrameworkMappings =
                    draft.FrameworkMappings
                        .OrderBy(
                            x => x.FrameworkId)
                        .ThenBy(
                            x => x.FrameworkVersionId)
                        .ThenBy(
                            x => x.MappingScope,
                            StringComparer.Ordinal)
                        .ThenBy(
                            x => x.LogicalNodeId)
                        .ToArray(),

                Relationships =
                    draft.Relationships
                        .OrderBy(
                            x => x.RelationshipType,
                            StringComparer.Ordinal)
                        .ThenBy(
                            x => x.TargetId)
                        .ThenBy(
                            x => x.ReferenceMode,
                            StringComparer.Ordinal)
                        .ThenBy(
                            x => x.TargetVersionId)
                        .ThenBy(
                            x => x.LogicalNodeId)
                        .ToArray()
            };

        var json =
            JsonSerializer.Serialize(
                canonical,
                SerializerOptions);
        var normalizedApplicability =
            draft.Applicability ??
            new ArtifactApplicabilityDraft(
                ArtifactApplicabilityModes.Unrestricted,
                Array.Empty<Guid>(),
                ArtifactApplicabilityModes.Unrestricted,
                Array.Empty<Guid>());

        normalizedApplicability.Deconstruct(
            out var technologyMode,
            out var technologyIds,
            out var serviceAgreementMode,
            out var serviceAgreementIds);

        var normalizedTechnologyIds =
            technologyIds ??
            Array.Empty<Guid>();

        var normalizedServiceAgreementIds =
            serviceAgreementIds ??
            Array.Empty<Guid>();

        var applicabilityFingerprintInput =
            string.Join(
                "|",
                technologyMode,
                string.Join(
                    ",",
                    normalizedTechnologyIds
                        .OrderBy(x => x)
                        .Select(
                            x =>
                                x.ToString("D"))),
                serviceAgreementMode,
                string.Join(
                    ",",
                    normalizedServiceAgreementIds
                        .OrderBy(x => x)
                        .Select(
                            x =>
                                x.ToString("D"))));

        json =
            string.Concat(
                json,
                "|applicability|",
                applicabilityFingerprintInput);

        return Convert
            .ToHexString(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes(
                        json)))
            .ToLowerInvariant();
    }

    private static string CanonicalizeJson(
        string json)
    {
        using var document =
            JsonDocument.Parse(
                json);

        using var stream =
            new MemoryStream();

        using (
            var writer =
                new Utf8JsonWriter(
                    stream))
        {
            WriteCanonical(
                writer,
                document.RootElement);
        }

        return Encoding.UTF8.GetString(
            stream.ToArray());
    }

    private static void WriteCanonical(
        Utf8JsonWriter writer,
        JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();

                foreach (
                    var property
                    in element
                        .EnumerateObject()
                        .OrderBy(
                            x => x.Name,
                            StringComparer.Ordinal))
                {
                    writer.WritePropertyName(
                        property.Name);

                    WriteCanonical(
                        writer,
                        property.Value);
                }

                writer.WriteEndObject();
                break;

            case JsonValueKind.Array:
                writer.WriteStartArray();

                foreach (
                    var item
                    in element.EnumerateArray())
                {
                    WriteCanonical(
                        writer,
                        item);
                }

                writer.WriteEndArray();
                break;

            default:
                element.WriteTo(
                    writer);
                break;
        }
    }

    private static string? Normalize(
        string? value)
    {
        return string.IsNullOrWhiteSpace(
                value)
            ? null
            : value.Trim();
    }
}