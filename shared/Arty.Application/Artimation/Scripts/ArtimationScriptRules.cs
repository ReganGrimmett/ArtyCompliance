using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Arty.Application.Artimation.Scripts;

public static class ArtimationScriptRules
{
    public const int MaximumScriptBytes =
        1_048_576;

    public const int MaximumParameters = 64;
    public const int MaximumOutputs = 32;
    public const int MaximumModules = 64;
    public const int MaximumCapabilities = 32;

    private static readonly Regex
        ParameterNamePattern =
            new(
                "^[A-Za-z][A-Za-z0-9_]{0,63}$",
                RegexOptions.Compiled |
                RegexOptions.CultureInvariant);

    private static readonly Regex
        StableKeyPattern =
            new(
                "^[A-Za-z0-9][A-Za-z0-9._:-]{0,127}$",
                RegexOptions.Compiled |
                RegexOptions.CultureInvariant);

    private static readonly Regex
        FileNamePattern =
            new(
                "^[A-Za-z0-9][A-Za-z0-9._ -]{0,199}$",
                RegexOptions.Compiled |
                RegexOptions.CultureInvariant);

    private static readonly Regex
        ModuleNamePattern =
            new(
                "^[A-Za-z0-9][A-Za-z0-9._-]{0,127}$",
                RegexOptions.Compiled |
                RegexOptions.CultureInvariant);

    public static ArtimationScriptDraftSeal Seal(
        ArtimationScriptDraft draft)
    {
        var normalized =
            Normalize(draft);

        var contentBytes =
            Encoding.UTF8.GetBytes(
                normalized.Content);

        var contentSha256 =
            Convert.ToHexString(
                    SHA256.HashData(contentBytes))
                .ToLowerInvariant();

        var contractFingerprint =
            ArtimationFingerprint.ComputeObject(
                new
                {
                    normalized.RuntimeEngine,
                    normalized.Parameters,
                    normalized.Outputs,
                    normalized.RequiredModules,
                    normalized.RequiredRunnerCapabilities
                });

        var draftFingerprint =
            ArtimationFingerprint.ComputeObject(
                new
                {
                    normalized.Name,
                    normalized.Description,
                    contentSha256,
                    contractFingerprint
                });

        return new(
            normalized,
            contentSha256,
            contractFingerprint,
            draftFingerprint);
    }

    public static NormalizedArtimationScriptDraft
        Normalize(
            ArtimationScriptDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        var name =
            RequireText(
                draft.Name,
                "artimation.script.name.required",
                "Script name",
                250);

        string? description = null;

        if (!string.IsNullOrWhiteSpace(
                draft.Description))
        {
            description =
                RequireText(
                    draft.Description,
                    "artimation.script.description.invalid",
                    "Script description",
                    4000);
        }

        var runtimeEngine =
            RequireCanonical(
                draft.RuntimeEngine,
                ArtimationScriptRuntimeEngines.All,
                "artimation.script.runtime.invalid",
                "Runtime engine");

        if (string.IsNullOrWhiteSpace(
                draft.Content))
        {
            throw Validation(
                "artimation.script.content.required",
                "PowerShell script content is required.");
        }

        if (
            Encoding.UTF8.GetByteCount(
                draft.Content) >
            MaximumScriptBytes)
        {
            throw Validation(
                "artimation.script.content.size",
                $"PowerShell script content cannot exceed {MaximumScriptBytes} UTF-8 bytes.");
        }

        return new(
            name,
            description,
            runtimeEngine,
            draft.Content,
            NormalizeParameters(
                draft.Parameters),
            NormalizeOutputs(
                draft.Outputs),
            NormalizeModules(
                draft.RequiredModules),
            NormalizeCapabilities(
                draft.RequiredRunnerCapabilities));
    }

    private static ArtimationScriptParameterDefinition[]
        NormalizeParameters(
            IReadOnlyList<
                ArtimationScriptParameterDefinition>?
                    values)
    {
        var source =
            values ??
            Array.Empty<
                ArtimationScriptParameterDefinition>();

        if (source.Count > MaximumParameters)
        {
            throw Validation(
                "artimation.script.parameters.limit",
                $"A governed Script cannot declare more than {MaximumParameters} parameters.");
        }

        var seen =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

        var result =
            new List<
                ArtimationScriptParameterDefinition>();

        foreach (var value in source)
        {
            ArgumentNullException.ThrowIfNull(value);

            var name =
                value.Name?.Trim() ??
                string.Empty;

            if (
                !ParameterNamePattern
                    .IsMatch(name))
            {
                throw Validation(
                    "artimation.script.parameter.name",
                    $"Script parameter '{name}' has an invalid name.");
            }

            if (!seen.Add(name))
            {
                throw Validation(
                    "artimation.script.parameter.duplicate",
                    $"Script parameter '{name}' is duplicated.");
            }

            result.Add(
                new(
                    name,
                    RequireCanonical(
                        value.ValueType,
                        ArtimationScriptParameterValueTypes.All,
                        "artimation.script.parameter.type",
                        $"Script parameter '{name}' type"),
                    value.Required));
        }

        return result
            .OrderBy(
                value => value.Name,
                StringComparer.OrdinalIgnoreCase)
            .ThenBy(
                value => value.Name,
                StringComparer.Ordinal)
            .ToArray();
    }

    private static ArtimationScriptOutputDefinition[]
        NormalizeOutputs(
            IReadOnlyList<
                ArtimationScriptOutputDefinition>?
                    values)
    {
        var source =
            values ??
            Array.Empty<
                ArtimationScriptOutputDefinition>();

        if (
            source.Count < 1 ||
            source.Count > MaximumOutputs)
        {
            throw Validation(
                "artimation.script.outputs.limit",
                $"A governed Script must declare 1-{MaximumOutputs} outputs.");
        }

        var seen =
            new HashSet<string>(
                StringComparer.Ordinal);

        var result =
            new List<
                ArtimationScriptOutputDefinition>();

        foreach (var value in source)
        {
            ArgumentNullException.ThrowIfNull(value);

            var key =
                value.Key?.Trim() ??
                string.Empty;

            if (
                !StableKeyPattern
                    .IsMatch(key))
            {
                throw Validation(
                    "artimation.script.output.key",
                    $"Script output key '{key}' is invalid.");
            }

            if (!seen.Add(key))
            {
                throw Validation(
                    "artimation.script.output.duplicate",
                    $"Script output key '{key}' is duplicated.");
            }

            var kind =
                RequireCanonical(
                    value.Kind,
                    ArtimationScriptOutputKinds.All,
                    "artimation.script.output.kind",
                    $"Script output '{key}' kind");

            string? fileName = null;
            string? contentType = null;

            if (
                string.Equals(
                    kind,
                    ArtimationScriptOutputKinds.File,
                    StringComparison.Ordinal))
            {
                fileName =
                    value.FileName?.Trim();

                if (
                    string.IsNullOrWhiteSpace(
                        fileName) ||
                    fileName == "." ||
                    fileName == ".." ||
                    fileName.Contains('/') ||
                    fileName.Contains('\\') ||
                    fileName.Contains(':') ||
                    !FileNamePattern.IsMatch(
                        fileName))
                {
                    throw Validation(
                        "artimation.script.output.file_name",
                        $"Script output '{key}' requires a safe leaf file name.");
                }

                contentType =
                    RequireText(
                        value.ContentType,
                        "artimation.script.output.content_type",
                        $"Script output '{key}' content type",
                        200);
            }
            else if (
                !string.IsNullOrWhiteSpace(
                    value.FileName) ||
                !string.IsNullOrWhiteSpace(
                    value.ContentType))
            {
                throw Validation(
                    "artimation.script.output.non_file_contract",
                    $"Non-file Script output '{key}' cannot declare file metadata.");
            }

            result.Add(
                new(
                    key,
                    kind,
                    value.IsPrimary,
                    fileName,
                    contentType));
        }

        if (
            result.Count(
                value => value.IsPrimary) != 1)
        {
            throw Validation(
                "artimation.script.output.primary",
                "A governed Script must declare exactly one primary output.");
        }

        return result
            .OrderBy(
                value => value.Key,
                StringComparer.Ordinal)
            .ToArray();
    }

    private static ArtimationScriptModuleRequirement[]
        NormalizeModules(
            IReadOnlyList<
                ArtimationScriptModuleRequirement>?
                    values)
    {
        var source =
            values ??
            Array.Empty<
                ArtimationScriptModuleRequirement>();

        if (source.Count > MaximumModules)
        {
            throw Validation(
                "artimation.script.modules.limit",
                $"A governed Script cannot require more than {MaximumModules} PowerShell modules.");
        }

        var seen =
            new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);

        var result =
            new List<
                ArtimationScriptModuleRequirement>();

        foreach (var value in source)
        {
            ArgumentNullException.ThrowIfNull(value);

            var name =
                value.Name?.Trim() ??
                string.Empty;

            if (
                !ModuleNamePattern
                    .IsMatch(name))
            {
                throw Validation(
                    "artimation.script.module.name",
                    $"PowerShell module name '{name}' is invalid.");
            }

            if (!seen.Add(name))
            {
                throw Validation(
                    "artimation.script.module.duplicate",
                    $"PowerShell module '{name}' is duplicated.");
            }

            var versionText =
                value.MinimumVersion?.Trim() ??
                string.Empty;

            if (
                !Version.TryParse(
                    versionText,
                    out var version))
            {
                throw Validation(
                    "artimation.script.module.version",
                    $"PowerShell module '{name}' minimum version is invalid.");
            }

            result.Add(
                new(
                    name,
                    version.ToString()));
        }

        return result
            .OrderBy(
                value => value.Name,
                StringComparer.OrdinalIgnoreCase)
            .ThenBy(
                value => value.Name,
                StringComparer.Ordinal)
            .ToArray();
    }

    private static string[]
        NormalizeCapabilities(
            IReadOnlyList<string>? values)
    {
        var source =
            values ??
            Array.Empty<string>();

        if (source.Count > MaximumCapabilities)
        {
            throw Validation(
                "artimation.script.capabilities.limit",
                $"A governed Script cannot require more than {MaximumCapabilities} runner capabilities.");
        }

        var result =
            new HashSet<string>(
                StringComparer.Ordinal);

        foreach (var raw in source)
        {
            var value =
                raw?.Trim() ??
                string.Empty;

            if (
                !StableKeyPattern
                    .IsMatch(value))
            {
                throw Validation(
                    "artimation.script.capability.invalid",
                    $"Runner capability '{value}' is invalid.");
            }

            result.Add(value);
        }

        return result
            .OrderBy(
                value => value,
                StringComparer.Ordinal)
            .ToArray();
    }

    private static string RequireCanonical(
        string? value,
        IReadOnlySet<string> allowed,
        string code,
        string field)
    {
        var normalized =
            value?.Trim() ??
            string.Empty;

        if (!allowed.Contains(normalized))
        {
            throw Validation(
                code,
                $"{field} is not supported.");
        }

        return normalized;
    }

    private static string RequireText(
        string? value,
        string code,
        string field,
        int maximumLength)
    {
        var normalized =
            value?.Trim() ??
            string.Empty;

        if (
            normalized.Length < 1 ||
            normalized.Length > maximumLength)
        {
            throw Validation(
                code,
                $"{field} must be 1-{maximumLength} characters.");
        }

        return normalized;
    }

    private static ArtimationValidationException
        Validation(
            string code,
            string message) =>
            new(
                code,
                message);
}