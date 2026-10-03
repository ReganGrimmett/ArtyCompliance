namespace Arty.Application.Artimation;

public static class ArtimationRunnerTypes
{
    public const string Web = "Web";
    public const string Windows = "Windows";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Web,
                Windows
            },
            StringComparer.Ordinal);
}

public static class ArtimationRecipeSourceTypes
{
    public const string Arty = "Arty";
    public const string Provider = "Provider";
    public const string Organization = "Organization";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                Arty,
                Provider,
                Organization
            },
            StringComparer.Ordinal);
}

public static class ArtimationLifecycleStatuses
{
    public const string Draft = "Draft";
    public const string Published = "Published";
    public const string Retired = "Retired";
}

public static class ArtimationConnectionStatuses
{
    public const string Draft = "Draft";
    public const string Active = "Active";
    public const string Disabled = "Disabled";
    public const string Retired = "Retired";
}

public static class ArtimationAuthenticationModes
{
    public const string None = "None";
    public const string Interactive = "Interactive";
    public const string DelegatedOAuth = "DelegatedOAuth";
    public const string ApplicationOAuth = "ApplicationOAuth";
    public const string Certificate = "Certificate";
    public const string ManagedIdentity = "ManagedIdentity";
    public const string WindowsIntegrated = "WindowsIntegrated";
    public const string ApiKey = "ApiKey";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(
            new[]
            {
                None,
                Interactive,
                DelegatedOAuth,
                ApplicationOAuth,
                Certificate,
                ManagedIdentity,
                WindowsIntegrated,
                ApiKey
            },
            StringComparer.Ordinal);
}

public sealed record ArtimationActorContext(
    Guid? UserId,
    Guid ActorOrganizationId,
    Guid TargetOrganizationId,
    string AccessPath,
    string? Designation,
    Guid? AccessGrantId);

public sealed record ArtimationRecipeDraft(
    string Name,
    string? Description,
    int SchemaVersion,
    string RunnerType,
    string ServiceType,
    string RecipeJson,
    IReadOnlyList<string> SupportedCloudEnvironments,
    IReadOnlyList<string> DestinationHosts);

public sealed record PublishedArtimationRecipeDescriptor(
    Guid ArtimationDefinitionId,
    Guid ArtimationVersionId,
    int VersionNumber,
    string SourceType,
    Guid? OwnerOrganizationId,
    string RunnerType,
    string ServiceType,
    int SchemaVersion,
    string Fingerprint,
    IReadOnlyList<string> SupportedCloudEnvironments,
    IReadOnlyList<string> DestinationHosts)
{
    public int? ExecutablePlanSchemaVersion
    {
        get;
        init;
    }

    public string? ExecutablePlanJson
    {
        get;
        init;
    }

    public string? ExecutablePlanFingerprint
    {
        get;
        init;
    }

    public string? WorkflowCompatibilityMode
    {
        get;
        init;
    }
}

public sealed record ArtimationConnectionVersionDraft(
    string CloudEnvironment,
    string AuthenticationMode,
    string? CredentialReference,
    IReadOnlyList<string> ApprovedHosts,
    IReadOnlyList<string> ApprovedScopes,
    IReadOnlyList<string> ApprovedFileRoots,
    IReadOnlyList<string> ApprovedRegistryRoots,
    string MetadataJson);

public sealed record ArtimationConnectionVersionDescriptor(
    Guid ConnectionId,
    Guid ConnectionVersionId,
    Guid TargetOrganizationId,
    int VersionNumber,
    string ServiceType,
    string CloudEnvironment,
    string AuthenticationMode,
    string Fingerprint,
    IReadOnlyList<string> ApprovedHosts,
    IReadOnlyList<string> ApprovedScopes,
    IReadOnlyList<string> ApprovedFileRoots,
    IReadOnlyList<string> ApprovedRegistryRoots);