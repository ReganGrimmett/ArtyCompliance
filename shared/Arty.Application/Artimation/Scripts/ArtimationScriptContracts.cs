namespace Arty.Application.Artimation.Scripts;

public static class ArtimationScriptRuntimeEngines
{
    public const string PowerShell7 = "PowerShell7";

    public const string WindowsPowerShell51 =
        "WindowsPowerShell51";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                PowerShell7,
                WindowsPowerShell51
            },
            StringComparer.Ordinal);
}

public static class ArtimationScriptParameterValueTypes
{
    public const string String = "string";
    public const string Integer = "integer";
    public const string Boolean = "boolean";
    public const string Json = "json";
    public const string Guid = "guid";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                String,
                Integer,
                Boolean,
                Json,
                Guid
            },
            StringComparer.Ordinal);
}

public static class ArtimationScriptOutputKinds
{
    public const string File = "file";
    public const string Json = "json";
    public const string Metadata = "metadata";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                File,
                Json,
                Metadata
            },
            StringComparer.Ordinal);
}

public static class ArtimationScriptContentProtectionAlgorithms
{
    public const string Aes256Gcm =
        "AES-256-GCM";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Aes256Gcm
            },
            StringComparer.Ordinal);
}

public sealed record ArtimationScriptParameterDefinition(
    string Name,
    string ValueType,
    bool Required);

public sealed record ArtimationScriptOutputDefinition(
    string Key,
    string Kind,
    bool IsPrimary,
    string? FileName,
    string? ContentType);

public sealed record ArtimationScriptModuleRequirement(
    string Name,
    string MinimumVersion);

public sealed record ArtimationScriptDraft(
    string Name,
    string? Description,
    string RuntimeEngine,
    string Content,
    IReadOnlyList<ArtimationScriptParameterDefinition>
        Parameters,
    IReadOnlyList<ArtimationScriptOutputDefinition>
        Outputs,
    IReadOnlyList<ArtimationScriptModuleRequirement>
        RequiredModules,
    IReadOnlyList<string>
        RequiredRunnerCapabilities);

public sealed record NormalizedArtimationScriptDraft(
    string Name,
    string? Description,
    string RuntimeEngine,
    string Content,
    ArtimationScriptParameterDefinition[] Parameters,
    ArtimationScriptOutputDefinition[] Outputs,
    ArtimationScriptModuleRequirement[] RequiredModules,
    string[] RequiredRunnerCapabilities);

public sealed record ArtimationScriptDraftSeal(
    NormalizedArtimationScriptDraft Draft,
    string ContentSha256,
    string ContractFingerprint,
    string DraftFingerprint);

public static class ArtimationScriptValidationContracts
{
    public const int CurrentVersion = 1;
}