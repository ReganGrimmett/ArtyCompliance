using Arty.Api.Data.Tenant.Definitions;

namespace Arty.Api.Data.Tenant.Artifacts;

public static class ArtifactTypeScopes
{
    public const string Organization =
        "Organization";

    public const string Provider =
        "Provider";

    public static bool IsSupported(
        string? value) =>
        string.Equals(
            value,
            Organization,
            StringComparison.Ordinal) ||
        string.Equals(
            value,
            Provider,
            StringComparison.Ordinal);
}

public sealed record CreateArtifactTypeCommand
{
    public CreateArtifactTypeCommand(
        Guid targetOrganizationId,
        string name,
        string? description,
        DefinitionActorContext actor)
    {
        TargetOrganizationId =
            targetOrganizationId;

        Scope =
            ArtifactTypeScopes.Organization;

        Name =
            name;

        Description =
            description;

        Actor =
            actor;
    }

    /*
     * Internal compatibility constructor.
     *
     * Provider scope remains a supported persistence/security
     * boundary for previously established provider-managed
     * definitions. StableKey is intentionally ignored by the
     * service because identity is now generated server-side.
     *
     * The public Artifact Settings API does not expose either
     * Scope or StableKey.
     */
    public CreateArtifactTypeCommand(
        Guid targetOrganizationId,
        string scope,
        string stableKey,
        string name,
        string? description,
        DefinitionActorContext actor)
    {
        TargetOrganizationId =
            targetOrganizationId;

        Scope =
            scope;

        LegacyStableKey =
            stableKey;

        Name =
            name;

        Description =
            description;

        Actor =
            actor;
    }

    public Guid TargetOrganizationId { get; init; }

    public string Scope { get; init; }

    public string? LegacyStableKey { get; init; }

    public string Name { get; init; }

    public string? Description { get; init; }

    public DefinitionActorContext Actor { get; init; }
}

public sealed record UpdateArtifactTypeCommand(
    Guid TargetOrganizationId,
    Guid ArtifactTypeDefinitionId,
    Guid ExpectedConcurrencyToken,
    string Name,
    string? Description,
    DefinitionActorContext Actor);

public sealed record SetArtifactTypeActiveCommand(
    Guid TargetOrganizationId,
    Guid ArtifactTypeDefinitionId,
    Guid ExpectedConcurrencyToken,
    bool IsActive,
    DefinitionActorContext Actor);

public sealed record ArtifactTypeDefinitionResult(
    Guid Id,
    Guid TargetOrganizationId,
    Guid OwnerOrganizationId,
    string Scope,
    string StableKey,
    string Name,
    string? Description,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    Guid ConcurrencyToken);

public sealed record ArtifactTypeAuditResult(
    Guid Id,
    Guid TargetOrganizationId,
    Guid ArtifactTypeDefinitionId,
    string EventType,
    Guid UserId,
    Guid? ActorOrganizationId,
    string AccessPath,
    string? Designation,
    Guid? AccessGrantId,
    string MetadataJson,
    DateTime OccurredAtUtc);

public sealed class ArtifactTypeValidationException
    : Exception
{
    public ArtifactTypeValidationException(
        string code,
        string message)
        : base(message)
    {
        Code =
            code;
    }

    public string Code { get; }
}

public sealed class ArtifactTypeNotFoundException
    : Exception
{
    public ArtifactTypeNotFoundException(
        string message)
        : base(message)
    {
    }
}

public sealed class ArtifactTypeConcurrencyException
    : Exception
{
    public ArtifactTypeConcurrencyException(
        string message)
        : base(message)
    {
    }
}