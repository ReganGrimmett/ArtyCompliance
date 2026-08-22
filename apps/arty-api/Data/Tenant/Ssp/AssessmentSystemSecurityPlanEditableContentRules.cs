using System.Text.Json;
using System.Text.Json.Nodes;

namespace Arty.Api.Data.Tenant.Ssp;

public static class
    AssessmentSystemSecurityPlanEditableContentRules
{
    private const int MaximumSectionBodyCharacters =
        1_000_000;

    private static readonly string[]
        ProtectedRootProperties =
        {
            "template",
            "generation",
            "assessment"
        };

    private static readonly string[]
        ProtectedSectionProperties =
        {
            "title",
            "level",
            "anchor",
            "mode",
            "prefill",
            "generatedText"
        };

    public static string MergeEditableBodies(
        string currentContentJson,
        string proposedContentJson,
        AssessmentSspTemplateDefinition template)
    {
        ArgumentNullException.ThrowIfNull(
            template);

        var current =
            ParseRoot(
                currentContentJson,
                "current");

        var proposed =
            ParseRoot(
                proposedContentJson,
                "proposed");

        RequireSchema(current);
        RequireSchema(proposed);

        foreach (
            var propertyName in
            ProtectedRootProperties)
        {
            if (
                !JsonNode.DeepEquals(
                    current[propertyName],
                    proposed[propertyName])
            )
            {
                throw Validation(
                    "ssp.edit.protected_root_modified",
                    $"SSP property '{propertyName}' is generated and cannot be modified directly.");
            }
        }

        var currentSections =
            ReadSections(
                current,
                "current");

        var proposedSections =
            ReadSections(
                proposed,
                "proposed");

        if (
            currentSections.Count !=
                template.Sections.Count ||
            proposedSections.Count !=
                template.Sections.Count
        )
        {
            throw Validation(
                "ssp.edit.section_set_invalid",
                "The SSP section set does not match the bound SSP template.");
        }

        foreach (
            var templateSection in
            template.Sections)
        {
            if (
                !currentSections.TryGetValue(
                    templateSection.Key,
                    out var currentSection) ||
                !proposedSections.TryGetValue(
                    templateSection.Key,
                    out var proposedSection)
            )
            {
                throw Validation(
                    "ssp.edit.section_missing",
                    $"SSP section '{templateSection.Key}' is missing.");
            }

            foreach (
                var protectedProperty in
                ProtectedSectionProperties)
            {
                if (
                    !JsonNode.DeepEquals(
                        currentSection[
                            protectedProperty],
                        proposedSection[
                            protectedProperty])
                )
                {
                    throw Validation(
                        "ssp.edit.generated_field_modified",
                        $"SSP section '{templateSection.Key}' property '{protectedProperty}' is generated and cannot be modified directly.");
                }
            }

            var proposedBody =
                ReadBody(
                    proposedSection,
                    templateSection.Key);

            if (
                templateSection.Mode ==
                    AssessmentSspSectionModes.Generated)
            {
                if (
                    !string.IsNullOrEmpty(
                        proposedBody)
                )
                {
                    throw Validation(
                        "ssp.edit.generated_body_modified",
                        $"Generated SSP section '{templateSection.Key}' cannot contain user-authored body content.");
                }

                currentSection["body"] =
                    string.Empty;

                continue;
            }

            if (
                proposedBody.Length >
                    MaximumSectionBodyCharacters
            )
            {
                throw Validation(
                    "ssp.edit.section_body_too_large",
                    $"SSP section '{templateSection.Key}' exceeds the supported editable body size.");
            }

            currentSection["body"] =
                proposedBody;
        }

        return current.ToJsonString(
            new JsonSerializerOptions
            {
                PropertyNamingPolicy =
                    JsonNamingPolicy.CamelCase,
                WriteIndented =
                    false
            });
    }

    private static JsonObject ParseRoot(
        string json,
        string source)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw Validation(
                "ssp.edit.content_required",
                $"The {source} SSP content is required.");
        }

        try
        {
            return JsonNode.Parse(json)
                as JsonObject
                ?? throw Validation(
                    "ssp.edit.root_invalid",
                    $"The {source} SSP content must be a JSON object.");
        }
        catch (
            AssessmentSspValidationException)
        {
            throw;
        }
        catch (JsonException exception)
        {
            throw Validation(
                "ssp.edit.invalid_json",
                $"The {source} SSP content is invalid JSON: {exception.Message}");
        }
    }

    private static void RequireSchema(
        JsonObject root)
    {
        if (
            root["schema"] is not
                JsonValue schemaValue ||
            !schemaValue.TryGetValue<string>(
                out var schema) ||
            !string.Equals(
                schema,
                AssessmentSystemSecurityPlanTemplateRules
                    .ContentSchemaVersion,
                StringComparison.Ordinal)
        )
        {
            throw Validation(
                "ssp.edit.schema_invalid",
                "The SSP content does not use the supported governed SSP schema.");
        }
    }

    private static Dictionary<string, JsonObject>
        ReadSections(
            JsonObject root,
            string source)
    {
        if (
            root["sections"] is not
                JsonArray sections)
        {
            throw Validation(
                "ssp.edit.sections_invalid",
                $"The {source} SSP content does not contain a valid sections array.");
        }

        var result =
            new Dictionary<string, JsonObject>(
                StringComparer.Ordinal);

        foreach (var node in sections)
        {
            if (node is not JsonObject section)
            {
                throw Validation(
                    "ssp.edit.section_invalid",
                    $"The {source} SSP contains an invalid section.");
            }

            if (
                section["key"] is not
                    JsonValue keyValue ||
                !keyValue.TryGetValue<string>(
                    out var key) ||
                string.IsNullOrWhiteSpace(key)
            )
            {
                throw Validation(
                    "ssp.edit.section_key_invalid",
                    $"The {source} SSP contains a section without a valid key.");
            }

            if (!result.TryAdd(
                    key,
                    section))
            {
                throw Validation(
                    "ssp.edit.section_key_duplicate",
                    $"The {source} SSP contains duplicate section key '{key}'.");
            }
        }

        return result;
    }

    private static string ReadBody(
        JsonObject section,
        string sectionKey)
    {
        var bodyNode =
            section["body"];

        if (bodyNode is null)
        {
            return string.Empty;
        }

        if (
            bodyNode is not JsonValue value ||
            !value.TryGetValue<string>(
                out var body)
        )
        {
            throw Validation(
                "ssp.edit.section_body_invalid",
                $"SSP section '{sectionKey}' body must be a string.");
        }

        return body ??
            string.Empty;
    }

    private static
        AssessmentSspValidationException
        Validation(
            string code,
            string message) =>
        new(
            code,
            message);
}