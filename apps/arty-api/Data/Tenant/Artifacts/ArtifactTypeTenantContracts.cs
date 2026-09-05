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


public sealed record CreateArtifactTypeCommand(
    Guid TargetOrganizationId,
    string Scope,
    string StableKey,
    string Name,
    string? Description,
    DefinitionActorContext Actor);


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
