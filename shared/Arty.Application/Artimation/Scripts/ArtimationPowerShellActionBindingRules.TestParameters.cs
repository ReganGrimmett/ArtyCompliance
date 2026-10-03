using System.Text;
using System.Text.Json;
using Arty.Application.Artimation.Windows;

namespace Arty.Application.Artimation.Scripts;

public sealed record ArtimationPowerShellBoundTestParameters(
    string CanonicalJson,
    IReadOnlyDictionary<string, string>
        ValueJsonByName,
    WindowsPowerShellParameterBinding[] Bindings);

public static partial class
    ArtimationPowerShellActionBindingRules
{
    public static ArtimationPowerShellBoundTestParameters
        BindTestParameters(
            string parametersJson,
            IReadOnlyList<
                ArtimationScriptParameterDefinition>
                    definitions)
    {
        if (
            string.IsNullOrWhiteSpace(
                parametersJson) ||
            Encoding.UTF8.GetByteCount(
                parametersJson) >
                MaximumInputBytes)
        {
            throw Validation(
                "artimation.script.test.parameters.invalid",
                "Governed Script test parameters are missing or exceed their size limit.");
        }

        using var document =
            ParseJson(
                parametersJson);

        if (
            document.RootElement.ValueKind !=
                JsonValueKind.Object)
        {
            throw Validation(
                "artimation.script.test.parameters.shape",
                "Governed Script test parameters must be a JSON object.");
        }

        var values =
            new Dictionary<string, string>(
                StringComparer.Ordinal);

        foreach (
            var parameter in
                document.RootElement
                    .EnumerateObject())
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
                    "Secret, token, password, API-key, credential, and private-key values cannot be supplied through governed Script test parameters.");
            }

            var raw =
                parameter.Value.GetRawText();

            if (
                Encoding.UTF8.GetByteCount(
                    raw) >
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

        var bindings =
            BindParameters(
                new ArtimationPowerShellActionInputs(
                    Guid.Empty,
                    Guid.Empty,
                    Guid.Empty,
                    values),
                definitions);

        return new(
            ArtimationFingerprint
                .CanonicalizeJson(
                    parametersJson),
            values,
            bindings);
    }
}