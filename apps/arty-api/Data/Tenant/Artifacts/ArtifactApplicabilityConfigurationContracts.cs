using Arty.Api.Data.Tenant.Definitions;

namespace Arty.Api.Data.Tenant.Artifacts;

public static class ArtifactApplicabilitySelectionModes
{
    public const string Single =
        "Single";

    public const string Multiple =
        "Multiple";

    public static readonly IReadOnlySet<string> All =
        new HashSet<string>(
            StringComparer.Ordinal)
        {
            Single,
            Multiple
        };
}

public sealed record
    CreateArtifactApplicabilityDefinitionCommand(
        Guid TargetOrganizationId,
        string Name,
        string? Description,
        string SelectionMode,
        int DisplayOrder,
        DefinitionActorContext Actor);

public sealed record
    UpdateArtifactApplicabilityDefinitionCommand(
        Guid TargetOrganizationId,
        Guid DefinitionId,
        Guid ExpectedConcurrencyToken,
        string Name,
        string? Description,
        string SelectionMode,
        int DisplayOrder,
        bool IsActive,
        bool IsArchived,
        DefinitionActorContext Actor);

public sealed record
    CreateArtifactApplicabilityValueCommand(
        Guid TargetOrganizationId,
        Guid DefinitionId,
        string Name,
        string? Description,
        int DisplayOrder,
        DefinitionActorContext Actor);

public sealed record
    UpdateArtifactApplicabilityValueCommand(
        Guid TargetOrganizationId,
        Guid DefinitionId,
        Guid ValueId,
        Guid ExpectedConcurrencyToken,
        string Name,
        string? Description,
        int DisplayOrder,
        bool IsActive,
        bool IsArchived,
        DefinitionActorContext Actor);

public sealed record ArtifactApplicabilityValueResult(
    Guid Id,
    Guid TargetOrganizationId,
    Guid DefinitionId,
    string StableKey,
    string Name,
    string? Description,
    int DisplayOrder,
    bool IsActive,
    bool IsArchived,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    Guid ConcurrencyToken);

public sealed record ArtifactApplicabilityDefinitionResult(
    Guid Id,
    Guid TargetOrganizationId,
    string StableKey,
    string Name,
    string? Description,
    string SelectionMode,
    int DisplayOrder,
    bool IsActive,
    bool IsArchived,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    Guid ConcurrencyToken,
    IReadOnlyList<ArtifactApplicabilityValueResult> Values);

public sealed record ArtifactApplicabilityConfigurationAuditResult(
    Guid Id,
    Guid TargetOrganizationId,
    Guid DefinitionId,
    Guid? ValueId,
    string EventType,
    Guid UserId,
    Guid? ActorOrganizationId,
    string AccessPath,
    string? Designation,
    Guid? AccessGrantId,
    string MetadataJson,
    DateTime OccurredAtUtc);

public sealed class
    ArtifactApplicabilityConfigurationValidationException
    : Exception
{
    public ArtifactApplicabilityConfigurationValidationException(
        string code,
        string message)
        : base(message)
    {
        Code =
            code;
    }

    public string Code { get; }
}

public sealed class
    ArtifactApplicabilityConfigurationNotFoundException
    : Exception
{
    public ArtifactApplicabilityConfigurationNotFoundException(
        string message)
        : base(message)
    {
    }
}

public sealed class
    ArtifactApplicabilityConfigurationConcurrencyException
    : Exception
{
    public ArtifactApplicabilityConfigurationConcurrencyException(
        string message)
        : base(message)
    {
    }
}