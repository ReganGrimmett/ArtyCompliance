using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Arty.Api.Data.Tenant.Ssp;

public static class AssessmentSspSectionModes
{
    public const string Generated =
        "Generated";

    public const string Editable =
        "Editable";

    public const string GeneratedEditable =
        "GeneratedEditable";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Generated,
                Editable,
                GeneratedEditable
            },
            StringComparer.Ordinal);
}

public static class AssessmentSspPrefillModes
{
    public const string AssessmentSummary =
        "AssessmentSummary";

    public const string FrameworkSummary =
        "FrameworkSummary";

    public const string ResponsibilityScope =
        "ResponsibilityScope";

    public const string ImplementationStatements =
        "ImplementationStatements";

    public const string DeterminationSummary =
        "DeterminationSummary";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                AssessmentSummary,
                FrameworkSummary,
                ResponsibilityScope,
                ImplementationStatements,
                DeterminationSummary
            },
            StringComparer.Ordinal);
}

public sealed record AssessmentSspTemplateSection(
    string Key,
    string Title,
    int Level,
    string Mode,
    string? Prefill,
    string? DefaultBody);

public sealed record AssessmentSspTemplateDefinition(
    string SchemaVersion,
    IReadOnlyList<AssessmentSspTemplateSection>
        Sections);

public sealed record AssessmentSspGenerationNode(
    string Code,
    string Title,
    int SortOrder,
    string? Determination,
    string WorkflowState,
    string EvaluationState,
    string ResponsibilityType,
    Guid? InheritedFromOrganizationId,
    string? SharedResponsibilityNotes,
    string? ImplementationStatement,
    string? AssessmentNotes,
    string? DeterminationRationale);

public sealed record AssessmentSspGenerationSource(
    Guid AssessmentId,
    string AssessmentName,
    string? AssessmentDescription,
    Guid? FrameworkId,
    Guid? FrameworkVersionId,
    string Framework,
    string Level,
    string Revision,
    string AssessmentType,
    string Status,
    string? Outcome,
    int AssessmentVersionNumber,
    IReadOnlyList<AssessmentSspGenerationNode>
        Nodes);

public sealed record AssessmentSspGeneratedSection(
    string Key,
    string Title,
    int Level,
    string Anchor,
    string Mode,
    string? Prefill,
    string GeneratedText,
    string Body);

public sealed record AssessmentSspGeneratedContent(
    string ContentSchemaVersion,
    string ContentJson,
    long ContentLengthBytes,
    string ContentSha256Hash,
    IReadOnlyList<AssessmentSspGeneratedSection>
        Sections);

public sealed class AssessmentSspValidationException
    : Exception
{
    public AssessmentSspValidationException(
        string code,
        string message)
        : base(message)
    {
        Code =
            code;
    }

    public string Code { get; }
}

public static class
    AssessmentSystemSecurityPlanTemplateRules
{
    public const string ContentSchemaVersion =
        "arty.ssp.v1";

    private const int MaximumSections =
        200;

    private const int MaximumContentBytes =
        4 * 1024 * 1024;

    private static readonly Regex SectionKeyPattern =
        new(
            "^[a-z0-9]+(?:-[a-z0-9]+)*$",
            RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(100));

    private static readonly JsonSerializerOptions
        SerializerOptions =
            new()
            {
                PropertyNamingPolicy =
                    JsonNamingPolicy.CamelCase
            };

    public static AssessmentSspTemplateDefinition
        ParseTemplate(
            string? metadataSchemaJson)
    {
        if (string.IsNullOrWhiteSpace(
                metadataSchemaJson))
        {
            throw Validation(
                "ssp.template.missing",
                "The published System Security Plan definition does not contain SSP template metadata.");
        }

        JsonDocument document;

        try
        {
            document =
                JsonDocument.Parse(
                    metadataSchemaJson);
        }
        catch (JsonException exception)
        {
            throw Validation(
                "ssp.template.invalid_json",
                $"The SSP template metadata is not valid JSON: {exception.Message}");
        }

        using (document)
        {
            if (
                document.RootElement.ValueKind !=
                    JsonValueKind.Object ||
                !document.RootElement.TryGetProperty(
                    "sspTemplate",
                    out var templateElement) ||
                templateElement.ValueKind !=
                    JsonValueKind.Object
            )
            {
                throw Validation(
                    "ssp.template.missing",
                    "The definition metadata must contain an sspTemplate object.");
            }

            var schemaVersion =
                RequiredString(
                    templateElement,
                    "schemaVersion",
                    50);

            if (!string.Equals(
                    schemaVersion,
                    "1",
                    StringComparison.Ordinal))
            {
                throw Validation(
                    "ssp.template.schema_unsupported",
                    $"SSP template schema version '{schemaVersion}' is not supported.");
            }

            if (
                !templateElement.TryGetProperty(
                    "sections",
                    out var sectionsElement) ||
                sectionsElement.ValueKind !=
                    JsonValueKind.Array
            )
            {
                throw Validation(
                    "ssp.template.sections_required",
                    "The SSP template must contain a sections array.");
            }

            var sectionElements =
                sectionsElement
                    .EnumerateArray()
                    .ToArray();

            if (
                sectionElements.Length == 0 ||
                sectionElements.Length >
                    MaximumSections
            )
            {
                throw Validation(
                    "ssp.template.section_count",
                    $"The SSP template must contain between 1 and {MaximumSections} sections.");
            }

            var keys =
                new HashSet<string>(
                    StringComparer.Ordinal);

            var sections =
                new List<
                    AssessmentSspTemplateSection>(
                    sectionElements.Length);

            for (
                var index = 0;
                index < sectionElements.Length;
                index++)
            {
                var section =
                    sectionElements[index];

                if (
                    section.ValueKind !=
                    JsonValueKind.Object
                )
                {
                    throw Validation(
                        "ssp.template.section_invalid",
                        $"SSP template section {index + 1} must be an object.");
                }

                var key =
                    RequiredString(
                        section,
                        "key",
                        100);

                if (!SectionKeyPattern.IsMatch(key))
                {
                    throw Validation(
                        "ssp.template.section_key_invalid",
                        $"SSP template section key '{key}' is invalid.");
                }

                if (!keys.Add(key))
                {
                    throw Validation(
                        "ssp.template.section_key_duplicate",
                        $"SSP template section key '{key}' is duplicated.");
                }

                var title =
                    RequiredString(
                        section,
                        "title",
                        250);

                var level =
                    RequiredInt32(
                        section,
                        "level");

                if (level < 1 || level > 6)
                {
                    throw Validation(
                        "ssp.template.section_level_invalid",
                        $"SSP template section '{key}' must use a level between 1 and 6.");
                }

                var mode =
                    RequiredString(
                        section,
                        "mode",
                        50);

                if (!AssessmentSspSectionModes
                        .All
                        .Contains(mode))
                {
                    throw Validation(
                        "ssp.template.section_mode_invalid",
                        $"SSP template section '{key}' uses unsupported mode '{mode}'.");
                }

                var prefill =
                    OptionalString(
                        section,
                        "prefill",
                        100);

                var defaultBody =
                    OptionalString(
                        section,
                        "defaultBody",
                        50_000);

                if (
                    mode ==
                        AssessmentSspSectionModes
                            .Editable &&
                    prefill is not null
                )
                {
                    throw Validation(
                        "ssp.template.editable_prefill_invalid",
                        $"Editable SSP section '{key}' cannot declare generated prefill content.");
                }

                if (
                    mode !=
                        AssessmentSspSectionModes
                            .Editable &&
                    prefill is null
                )
                {
                    throw Validation(
                        "ssp.template.prefill_required",
                        $"Generated SSP section '{key}' requires a prefill mode.");
                }

                if (
                    prefill is not null &&
                    !AssessmentSspPrefillModes
                        .All
                        .Contains(prefill)
                )
                {
                    throw Validation(
                        "ssp.template.prefill_invalid",
                        $"SSP template section '{key}' uses unsupported prefill mode '{prefill}'.");
                }

                if (
                    mode ==
                        AssessmentSspSectionModes
                            .Generated &&
                    defaultBody is not null
                )
                {
                    throw Validation(
                        "ssp.template.generated_body_invalid",
                        $"Generated-only SSP section '{key}' cannot declare defaultBody.");
                }

                sections.Add(
                    new AssessmentSspTemplateSection(
                        key,
                        title,
                        level,
                        mode,
                        prefill,
                        defaultBody));
            }

            return new AssessmentSspTemplateDefinition(
                schemaVersion,
                sections);
        }
    }

    public static AssessmentSspGeneratedContent
        Generate(
            AssessmentSspTemplateDefinition
                template,
            Guid definitionVersionId,
            int definitionVersionNumber,
            int generationNumber,
            DateTime generatedAtUtc,
            AssessmentSspGenerationSource source,
            string? previousContentJson = null)
    {
        ArgumentNullException.ThrowIfNull(
            template);

        ArgumentNullException.ThrowIfNull(
            source);

        if (definitionVersionId == Guid.Empty)
        {
            throw Validation(
                "ssp.generation.definition_required",
                "An exact SSP definition version is required.");
        }

        if (definitionVersionNumber < 1)
        {
            throw Validation(
                "ssp.generation.definition_version_invalid",
                "The SSP definition version number must be positive.");
        }

        if (generationNumber < 1)
        {
            throw Validation(
                "ssp.generation.number_invalid",
                "The SSP generation number must be positive.");
        }

        if (source.AssessmentId == Guid.Empty)
        {
            throw Validation(
                "ssp.generation.assessment_required",
                "An exact assessment is required.");
        }

        var utc =
            generatedAtUtc.Kind ==
                DateTimeKind.Utc
                ? generatedAtUtc
                : generatedAtUtc.ToUniversalTime();

        var previousBodies =
            ReadPreviousBodies(
                previousContentJson);

        var generatedSections =
            template.Sections
                .Select(
                    section =>
                    {
                        var generatedText =
                            BuildGeneratedText(
                                section.Prefill,
                                source);

                        var body =
                            ResolveBody(
                                section,
                                previousBodies);

                        return new
                            AssessmentSspGeneratedSection(
                                section.Key,
                                section.Title,
                                section.Level,
                                section.Key,
                                section.Mode,
                                section.Prefill,
                                generatedText,
                                body);
                    })
                .ToArray();

        var payload =
            new
            {
                Schema =
                    ContentSchemaVersion,

                Template =
                    new
                    {
                        DefinitionVersionId =
                            definitionVersionId,

                        VersionNumber =
                            definitionVersionNumber,

                        SchemaVersion =
                            template.SchemaVersion
                    },

                Generation =
                    new
                    {
                        Number =
                            generationNumber,

                        GeneratedAtUtc =
                            utc,

                        AssessmentVersionNumber =
                            source
                                .AssessmentVersionNumber
                    },

                Assessment =
                    new
                    {
                        source.AssessmentId,
                        Name =
                            source.AssessmentName,
                        source.FrameworkId,
                        source.FrameworkVersionId
                    },

                Sections =
                    generatedSections
            };

        var json =
            JsonSerializer.Serialize(
                payload,
                SerializerOptions);

        var bytes =
            Encoding.UTF8.GetBytes(json);

        if (bytes.LongLength >
            MaximumContentBytes)
        {
            throw Validation(
                "ssp.generation.content_too_large",
                $"Generated SSP content exceeds the {MaximumContentBytes}-byte governed content limit.");
        }

        var hash =
            Convert.ToHexString(
                    SHA256.HashData(bytes))
                .ToLowerInvariant();

        return new AssessmentSspGeneratedContent(
            ContentSchemaVersion,
            json,
            bytes.LongLength,
            hash,
            generatedSections);
    }

    private static string ResolveBody(
        AssessmentSspTemplateSection section,
        IReadOnlyDictionary<string, string>
            previousBodies)
    {
        if (
            section.Mode ==
                AssessmentSspSectionModes.Generated
        )
        {
            return string.Empty;
        }

        if (previousBodies.TryGetValue(
                section.Key,
                out var existing))
        {
            return existing;
        }

        return section.DefaultBody ??
            string.Empty;
    }

    private static Dictionary<string, string>
        ReadPreviousBodies(
            string? previousContentJson)
    {
        var values =
            new Dictionary<string, string>(
                StringComparer.Ordinal);

        if (string.IsNullOrWhiteSpace(
                previousContentJson))
        {
            return values;
        }

        JsonDocument document;

        try
        {
            document =
                JsonDocument.Parse(
                    previousContentJson);
        }
        catch (JsonException exception)
        {
            throw Validation(
                "ssp.generation.previous_content_invalid",
                $"The previous SSP content revision is invalid JSON: {exception.Message}");
        }

        using (document)
        {
            if (
                document.RootElement.ValueKind !=
                    JsonValueKind.Object ||
                !document.RootElement.TryGetProperty(
                    "schema",
                    out var schema) ||
                schema.ValueKind !=
                    JsonValueKind.String ||
                !string.Equals(
                    schema.GetString(),
                    ContentSchemaVersion,
                    StringComparison.Ordinal)
            )
            {
                throw Validation(
                    "ssp.generation.previous_schema_invalid",
                    "The previous SSP content revision does not use the supported SSP content schema.");
            }

            if (
                !document.RootElement.TryGetProperty(
                    "sections",
                    out var sections) ||
                sections.ValueKind !=
                    JsonValueKind.Array
            )
            {
                throw Validation(
                    "ssp.generation.previous_sections_invalid",
                    "The previous SSP content revision does not contain a valid sections array.");
            }

            foreach (
                var section in
                sections.EnumerateArray())
            {
                if (
                    section.ValueKind !=
                        JsonValueKind.Object ||
                    !section.TryGetProperty(
                        "key",
                        out var keyElement) ||
                    keyElement.ValueKind !=
                        JsonValueKind.String
                )
                {
                    continue;
                }

                var key =
                    keyElement.GetString();

                if (string.IsNullOrWhiteSpace(key))
                {
                    continue;
                }

                var body =
                    section.TryGetProperty(
                            "body",
                            out var bodyElement) &&
                        bodyElement.ValueKind ==
                            JsonValueKind.String
                        ? bodyElement.GetString() ??
                            string.Empty
                        : string.Empty;

                if (!values.TryAdd(
                        key,
                        body))
                {
                    throw Validation(
                        "ssp.generation.previous_section_duplicate",
                        $"Previous SSP content contains duplicate section key '{key}'.");
                }
            }
        }

        return values;
    }

    private static string BuildGeneratedText(
        string? prefill,
        AssessmentSspGenerationSource source)
    {
        if (prefill is null)
        {
            return string.Empty;
        }

        return prefill switch
        {
            AssessmentSspPrefillModes
                .AssessmentSummary =>
                    BuildAssessmentSummary(
                        source),

            AssessmentSspPrefillModes
                .FrameworkSummary =>
                    BuildFrameworkSummary(
                        source),

            AssessmentSspPrefillModes
                .ResponsibilityScope =>
                    BuildResponsibilityScope(
                        source),

            AssessmentSspPrefillModes
                .ImplementationStatements =>
                    BuildImplementationStatements(
                        source),

            AssessmentSspPrefillModes
                .DeterminationSummary =>
                    BuildDeterminationSummary(
                        source),

            _ =>
                throw Validation(
                    "ssp.generation.prefill_invalid",
                    $"Unsupported SSP prefill mode '{prefill}'.")
        };
    }

    private static string BuildAssessmentSummary(
        AssessmentSspGenerationSource source)
    {
        var lines =
            new List<string>
            {
                $"Assessment: {source.AssessmentName}",
                $"Framework: {source.Framework}",
                $"Level: {source.Level}",
                $"Revision: {source.Revision}",
                $"Assessment type: {source.AssessmentType}",
                $"Status: {source.Status}",
                $"Outcome: {ValueOrNotDetermined(source.Outcome)}"
            };

        if (!string.IsNullOrWhiteSpace(
                source.AssessmentDescription))
        {
            lines.Add(
                $"Description: {source.AssessmentDescription.Trim()}");
        }

        return string.Join(
            Environment.NewLine,
            lines);
    }

    private static string BuildFrameworkSummary(
        AssessmentSspGenerationSource source)
    {
        var nodes =
            OrderedNodes(source)
                .Select(
                    node =>
                        $"{node.Code} - {node.Title}")
                .ToArray();

        return nodes.Length == 0
            ? "No assessment framework nodes are currently materialized."
            : string.Join(
                Environment.NewLine,
                nodes);
    }

    private static string BuildResponsibilityScope(
        AssessmentSspGenerationSource source)
    {
        var lines =
            OrderedNodes(source)
                .Select(
                    node =>
                    {
                        var line =
                            $"{node.Code}: {node.ResponsibilityType}";

                        if (
                            node.InheritedFromOrganizationId
                                .HasValue)
                        {
                            line +=
                                $" | inherited from {node.InheritedFromOrganizationId.Value}";
                        }

                        if (!string.IsNullOrWhiteSpace(
                                node.SharedResponsibilityNotes))
                        {
                            line +=
                                $" | {node.SharedResponsibilityNotes.Trim()}";
                        }

                        return line;
                    })
                .ToArray();

        return lines.Length == 0
            ? "No responsibility assignments are currently materialized."
            : string.Join(
                Environment.NewLine,
                lines);
    }

    private static string
        BuildImplementationStatements(
            AssessmentSspGenerationSource source)
    {
        var lines =
            OrderedNodes(source)
                .Where(
                    node =>
                        !string.IsNullOrWhiteSpace(
                            node.ImplementationStatement))
                .Select(
                    node =>
                        $"{node.Code} - {node.Title}{Environment.NewLine}{node.ImplementationStatement!.Trim()}")
                .ToArray();

        return lines.Length == 0
            ? "No implementation statements are currently recorded."
            : string.Join(
                Environment.NewLine +
                Environment.NewLine,
                lines);
    }

    private static string BuildDeterminationSummary(
        AssessmentSspGenerationSource source)
    {
        var lines =
            OrderedNodes(source)
                .Select(
                    node =>
                    {
                        var value =
                            $"{node.Code}: " +
                            $"determination={ValueOrNotDetermined(node.Determination)}; " +
                            $"evaluation={node.EvaluationState}; " +
                            $"workflow={node.WorkflowState}";

                        if (!string.IsNullOrWhiteSpace(
                                node.DeterminationRationale))
                        {
                            value +=
                                $"; rationale={node.DeterminationRationale.Trim()}";
                        }

                        return value;
                    })
                .ToArray();

        return lines.Length == 0
            ? "No assessment determinations are currently materialized."
            : string.Join(
                Environment.NewLine,
                lines);
    }

    private static IEnumerable<
        AssessmentSspGenerationNode>
        OrderedNodes(
            AssessmentSspGenerationSource source) =>
        source.Nodes
            .OrderBy(x => x.SortOrder)
            .ThenBy(
                x => x.Code,
                StringComparer.Ordinal)
            .ThenBy(
                x => x.Title,
                StringComparer.Ordinal);

    private static string ValueOrNotDetermined(
        string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? "Not determined"
            : value.Trim();

    private static string RequiredString(
        JsonElement element,
        string propertyName,
        int maximumLength)
    {
        var value =
            OptionalString(
                element,
                propertyName,
                maximumLength);

        if (value is null)
        {
            throw Validation(
                "ssp.template.value_required",
                $"SSP template property '{propertyName}' is required.");
        }

        return value;
    }

    private static string? OptionalString(
        JsonElement element,
        string propertyName,
        int maximumLength)
    {
        if (
            !element.TryGetProperty(
                propertyName,
                out var property) ||
            property.ValueKind ==
                JsonValueKind.Null
        )
        {
            return null;
        }

        if (
            property.ValueKind !=
                JsonValueKind.String
        )
        {
            throw Validation(
                "ssp.template.value_invalid",
                $"SSP template property '{propertyName}' must be a string.");
        }

        var value =
            property.GetString();

        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        value =
            value.Trim();

        if (value.Length > maximumLength)
        {
            throw Validation(
                "ssp.template.value_too_long",
                $"SSP template property '{propertyName}' exceeds {maximumLength} characters.");
        }

        return value;
    }

    private static int RequiredInt32(
        JsonElement element,
        string propertyName)
    {
        if (
            !element.TryGetProperty(
                propertyName,
                out var property) ||
            property.ValueKind !=
                JsonValueKind.Number ||
            !property.TryGetInt32(
                out var value)
        )
        {
            throw Validation(
                "ssp.template.number_required",
                $"SSP template property '{propertyName}' must be an integer.");
        }

        return value;
    }

    private static AssessmentSspValidationException
        Validation(
            string code,
            string message) =>
        new(
            code,
            message);
}