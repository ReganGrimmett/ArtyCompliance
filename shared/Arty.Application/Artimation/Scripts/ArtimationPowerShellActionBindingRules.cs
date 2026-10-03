using System.Text.Json;
using System.Text.RegularExpressions;
using Arty.Application.Artimation.Windows;

namespace Arty.Application.Artimation.Scripts;

public sealed record ArtimationPowerShellActionInputs(
    Guid ScriptOwnerOrganizationId,
    Guid ScriptDefinitionId,
    Guid ScriptVersionId,
    IReadOnlyDictionary<string, string>
        ParameterValueJsonByName);

public static partial class ArtimationPowerShellActionBindingRules
{
    private const int MaximumInputBytes =
        131_072;

    private const int MaximumParameterValueBytes =
        65_536;

    private static readonly Regex
        ParameterNamePattern =
            new(
                "^[A-Za-z][A-Za-z0-9_]{0,63}$",
                RegexOptions.Compiled |
                RegexOptions.CultureInvariant);

    private static readonly IReadOnlySet<string>
        RootProperties =
            new HashSet<string>(
                new[]
                {
                    "scriptOwnerOrganizationId",
                    "scriptDefinitionId",
                    "scriptVersionId",
                    "parameters"
                },
                StringComparer.Ordinal);

    private static readonly IReadOnlySet<string>
        ForbiddenSensitiveParameterNames =
            new HashSet<string>(
                new[]
                {
                    "secret",
                    "clientsecret",
                    "password",
                    "token",
                    "accesstoken",
                    "refreshtoken",
                    "apikey",
                    "credential",
                    "credentialreference",
                    "privatekey"
                },
                StringComparer.Ordinal);

    public static ArtimationPowerShellActionInputs
        Parse(
            string inputsJson)
    {
        if (
            string.IsNullOrWhiteSpace(
                inputsJson) ||
            System.Text.Encoding.UTF8
                .GetByteCount(
                    inputsJson) >
                MaximumInputBytes)
        {
            throw Validation(
                "artimation.script.runtime.inputs.invalid",
                "Governed PowerShell action inputs are missing or exceed their size limit.");
        }

        using var document =
            ParseJson(
                inputsJson);

        if (
            document.RootElement.ValueKind !=
                JsonValueKind.Object)
        {
            throw Validation(
                "artimation.script.runtime.inputs.shape",
                "Governed PowerShell action inputs must be a JSON object.");
        }

        foreach (
            var property in
                document.RootElement
                    .EnumerateObject())
        {
            if (
                !RootProperties.Contains(
                    property.Name))
            {
                throw Validation(
                    "artimation.script.runtime.inputs.property_forbidden",
                    $"Governed PowerShell action input '{property.Name}' is not permitted.");
            }
        }

        var owner =
            RequiredGuid(
                document.RootElement,
                "scriptOwnerOrganizationId");

        var definition =
            RequiredGuid(
                document.RootElement,
                "scriptDefinitionId");

        var version =
            RequiredGuid(
                document.RootElement,
                "scriptVersionId");

        if (
            !document.RootElement.TryGetProperty(
                "parameters",
                out var parameterElement) ||
            parameterElement.ValueKind !=
                JsonValueKind.Object)
        {
            throw Validation(
                "artimation.script.runtime.parameters.required",
                "Governed PowerShell action inputs require a parameters object.");
        }

        var values =
            new Dictionary<string, string>(
                StringComparer.Ordinal);

        foreach (
            var parameter in
                parameterElement.EnumerateObject())
        {
            if (
                !ParameterNamePattern.IsMatch(
                    parameter.Name))
            {
                throw Validation(
                    "artimation.script.runtime.parameter.name_invalid",
                    $"Governed PowerShell parameter '{parameter.Name}' is invalid.");
            }

            if (
                IsSensitiveParameterName(
                    parameter.Name))
            {
                throw Validation(
                    "artimation.script.runtime.parameter.secret_forbidden",
                    "Secret, token, password, API-key, credential, and private-key values cannot be supplied through workflow parameters.");
            }

            var raw =
                parameter.Value.GetRawText();

            if (
                System.Text.Encoding.UTF8
                    .GetByteCount(raw) >
                    MaximumParameterValueBytes)
            {
                throw Validation(
                    "artimation.script.runtime.parameter.value_too_large",
                    $"Governed PowerShell parameter '{parameter.Name}' exceeds its size limit.");
            }

            if (
                !values.TryAdd(
                    parameter.Name,
                    ArtimationFingerprint
                        .CanonicalizeJson(
                            raw)))
            {
                throw Validation(
                    "artimation.script.runtime.parameter.duplicate",
                    $"Governed PowerShell parameter '{parameter.Name}' is duplicated.");
            }
        }

        if (
            values.Count >
                ArtimationScriptRules.MaximumParameters)
        {
            throw Validation(
                "artimation.script.runtime.parameters.too_many",
                $"Governed PowerShell parameters cannot exceed {ArtimationScriptRules.MaximumParameters} entries.");
        }

        return new(
            owner,
            definition,
            version,
            values);
    }

    public static WindowsPowerShellParameterBinding[]
        BindParameters(
            ArtimationPowerShellActionInputs inputs,
            IReadOnlyList<ArtimationScriptParameterDefinition>
                definitions) =>
        BindParametersCore(inputs, definitions, allowWorkflowReferences: false);

    private static WindowsPowerShellParameterBinding[] BindParametersCore(
        ArtimationPowerShellActionInputs inputs,
        IReadOnlyList<ArtimationScriptParameterDefinition> definitions,
        bool allowWorkflowReferences)
    {
        ArgumentNullException.ThrowIfNull(
            inputs);

        ArgumentNullException.ThrowIfNull(
            definitions);

        var declared =
            definitions.ToDictionary(
                value =>
                    value.Name,
                StringComparer.Ordinal);

        foreach (
            var supplied in
                inputs.ParameterValueJsonByName)
        {
            if (
                !declared.ContainsKey(
                    supplied.Key))
            {
                throw Validation(
                    "artimation.script.runtime.parameter.undeclared",
                    $"Governed PowerShell parameter '{supplied.Key}' is not declared by the published Script Version.");
            }
        }

        var result =
            new List<
                WindowsPowerShellParameterBinding>(
                    definitions.Count);

        foreach (
            var definition in
                definitions)
        {
            if (
                IsSensitiveParameterName(
                    definition.Name))
            {
                throw Validation(
                    "artimation.script.runtime.parameter.secret_contract_forbidden",
                    $"Published Script parameter '{definition.Name}' attempts to declare secret material as a workflow parameter.");
            }

            if (
                !inputs.ParameterValueJsonByName
                    .TryGetValue(
                        definition.Name,
                        out var valueJson))
            {
                if (definition.Required)
                {
                    throw Validation(
                        "artimation.script.runtime.parameter.required",
                        $"Required governed PowerShell parameter '{definition.Name}' was not supplied.");
                }

                result.Add(
                    new(
                        definition.Name,
                        definition.ValueType,
                        definition.Required,
                        null,
                        false));

                continue;
            }

            using var valueDocument = ParseJson(valueJson);
            if (!allowWorkflowReferences || !IsWorkflowReference(valueDocument.RootElement))
                ValidateValue(definition, valueJson);

            result.Add(
                new(
                    definition.Name,
                    definition.ValueType,
                    definition.Required,
                    valueJson,
                    false));
        }

        return result.ToArray();
    }

    private static void ValidateValue(
        ArtimationScriptParameterDefinition definition,
        string valueJson)
    {
        using var document =
            ParseJson(
                valueJson);

        var value =
            document.RootElement;

        if (
            string.Equals(
                definition.ValueType,
                ArtimationScriptParameterValueTypes.Json,
                StringComparison.Ordinal))
        {
            return;
        }

        if (
            string.Equals(
                definition.ValueType,
                ArtimationScriptParameterValueTypes.String,
                StringComparison.Ordinal) &&
            value.ValueKind ==
                JsonValueKind.String)
        {
            return;
        }

        if (
            string.Equals(
                definition.ValueType,
                ArtimationScriptParameterValueTypes.Boolean,
                StringComparison.Ordinal) &&
            value.ValueKind is
                JsonValueKind.True or
                JsonValueKind.False)
        {
            return;
        }

        if (
            string.Equals(
                definition.ValueType,
                ArtimationScriptParameterValueTypes.Integer,
                StringComparison.Ordinal) &&
            value.ValueKind ==
                JsonValueKind.Number &&
            value.TryGetInt64(
                out _))
        {
            return;
        }

        if (
            string.Equals(
                definition.ValueType,
                ArtimationScriptParameterValueTypes.Guid,
                StringComparison.Ordinal) &&
            value.ValueKind ==
                JsonValueKind.String &&
            Guid.TryParse(
                value.GetString(),
                out var guid) &&
            guid != Guid.Empty)
        {
            return;
        }

        throw Validation(
            "artimation.script.runtime.parameter.type_mismatch",
            $"Governed PowerShell parameter '{definition.Name}' does not match declared type '{definition.ValueType}'.");
    }

    private static JsonDocument ParseJson(
        string json)
    {
        try
        {
            return JsonDocument.Parse(
                json);
        }
        catch (JsonException)
        {
            throw Validation(
                "artimation.script.runtime.inputs.json_invalid",
                "Governed PowerShell action inputs contain invalid JSON.");
        }
    }

    private static Guid RequiredGuid(
        JsonElement root,
        string name)
    {
        if (
            !root.TryGetProperty(
                name,
                out var value) ||
            value.ValueKind !=
                JsonValueKind.String ||
            !Guid.TryParse(
                value.GetString(),
                out var result) ||
            result == Guid.Empty)
        {
            throw Validation(
                "artimation.script.runtime.identity.invalid",
                $"Governed PowerShell action input '{name}' must contain a non-empty GUID.");
        }

        return result;
    }

    private static bool IsSensitiveParameterName(
        string value)
    {
        var normalized =
            new string(
                value
                    .Where(
                        char.IsLetterOrDigit)
                    .Select(
                        char.ToLowerInvariant)
                    .ToArray());

        return ForbiddenSensitiveParameterNames
            .Contains(
                normalized);
    }

    private static ArtimationValidationException
        Validation(
            string code,
            string message) =>
        new(
            code,
            message);
}