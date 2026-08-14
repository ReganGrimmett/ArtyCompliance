using Arty.Api.Data.Tenant.Definitions;
using Arty.Application.Technologies;

namespace Arty.Api.Data.Tenant.Technologies;

public sealed record CreateTechnologyTaxonomyCommand(
    Guid TargetOrganizationId,
    string Scope,
    string Kind,
    string Key,
    string Name,
    string? Description,
    DefinitionActorContext Actor);

public sealed record CreateTechnologyCommand(
    Guid TargetOrganizationId,
    string Scope,
    string StableKey,
    TechnologyDefinitionDraft Draft,
    DefinitionActorContext Actor);

public sealed record CreateTechnologyVersionCommand(
    Guid TargetOrganizationId,
    Guid TechnologyDefinitionId,
    Guid ExpectedConcurrencyToken,
    TechnologyDefinitionDraft Draft,
    DefinitionActorContext Actor);

public sealed record PublishTechnologyVersionCommand(
    Guid TargetOrganizationId,
    Guid TechnologyDefinitionId,
    Guid TechnologyDefinitionVersionId,
    Guid ExpectedConcurrencyToken,
    DefinitionActorContext Actor);

public sealed record AddTechnologyOfferingCommand(
    Guid TargetOrganizationId,
    Guid TechnologyDefinitionId,
    Guid TechnologyDefinitionVersionId,
    string CloudEnvironment,
    string ServiceModel,
    string OfferingName,
    string Availability,
    string? MetadataJson,
    DefinitionActorContext Actor);

public sealed record AddTechnologyConnectorCapabilityCommand(
    Guid TargetOrganizationId,
    Guid TechnologyDefinitionId,
    Guid TechnologyDefinitionVersionId,
    string ConnectorKey,
    string CapabilityKey,
    string CapabilityType,
    string Direction,
    string? MinimumEdition,
    string? MetadataJson,
    DefinitionActorContext Actor);

public sealed record AddTechnologyMappingCommand(
    Guid TargetOrganizationId,
    Guid TechnologyDefinitionId,
    Guid TechnologyDefinitionVersionId,
    string MappingType,
    Guid TargetId,
    Guid? TargetVersionId,
    Guid? LogicalNodeId,
    string ReferenceMode,
    string? Notes,
    DefinitionActorContext Actor);

public sealed record AddAssessmentTechnologyCommand(
    Guid TargetOrganizationId,
    Guid AssessmentId,
    Guid TechnologyDefinitionId,
    Guid TechnologyDefinitionVersionId,
    Guid? TechnologyServiceOfferingId,
    string? ScopeReason,
    string? Notes,
    DefinitionActorContext Actor);

public sealed record TechnologyDefinitionResult(
    Guid TechnologyDefinitionId,
    string StableKey,
    string Scope,
    Guid TargetOrganizationId,
    Guid? OwnerOrganizationId,
    Guid? CurrentPublishedVersionId,
    bool IsArchived,
    Guid ConcurrencyToken);

public sealed record TechnologyVersionResult(
    Guid TechnologyDefinitionId,
    Guid TechnologyDefinitionVersionId,
    int VersionNumber,
    string State,
    string Name,
    string Vendor,
    string Product,
    string CategoryKey,
    string TypeKey,
    string Fingerprint);

public sealed record AssessmentTechnologyResult(
    Guid AssessmentTechnologyId,
    Guid AssessmentId,
    Guid TechnologyDefinitionId,
    Guid TechnologyDefinitionVersionId,
    Guid? TechnologyServiceOfferingId,
    string DisplayName,
    string Vendor,
    string CategoryKey,
    string TypeKey,
    string? CloudEnvironment,
    bool IsInScope,
    Guid ConcurrencyToken);

public sealed class TechnologyRegistryValidationException
    : Exception
{
    public TechnologyRegistryValidationException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}

public sealed class TechnologyRegistryConcurrencyException
    : Exception
{
    public TechnologyRegistryConcurrencyException(
        string message)
        : base(message)
    {
    }
}