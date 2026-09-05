using Arty.Api.Data.Tenant.Definitions;
using Arty.Application.Artifacts;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed record CreateApplicabilityCatalogEntryCommand(
    Guid TargetOrganizationId,
    string SourceType,
    string StableKey,
    string Name,
    string? Description,
    DefinitionActorContext Actor);

public sealed record UpdateArtifactApplicabilitySettingsCommand(
    Guid TargetOrganizationId,
    bool RequireTechnologyAssociations,
    bool RequireServiceAgreementAssociations,
    Guid? ExpectedConcurrencyToken,
    DefinitionActorContext Actor);

public sealed record AssessmentTechnologyScopeSelection(
    Guid InScopeTechnologyDefinitionId,
    bool IsInScope,
    string? ScopeReason);

public sealed record ReplaceAssessmentTechnologyScopeCommand(
    Guid TargetOrganizationId,
    Guid AssessmentId,
    Guid ExpectedAssessmentConcurrencyToken,
    IReadOnlyList<AssessmentTechnologyScopeSelection>
        Technologies,
    DefinitionActorContext Actor);

public sealed record ReplaceAssessmentServiceAgreementsCommand(
    Guid TargetOrganizationId,
    Guid AssessmentId,
    Guid ExpectedAssessmentConcurrencyToken,
    IReadOnlyList<Guid> ServiceAgreementDefinitionIds,
    string? ScopeReason,
    DefinitionActorContext Actor);

public sealed record ApplicabilityCatalogEntryResult(
    Guid Id,
    string StableKey,
    string Name,
    string SourceType,
    Guid TargetOrganizationId,
    Guid? OwnerOrganizationId,
    Guid ConcurrencyToken);

public sealed record ArtifactApplicabilitySettingsResult(
    Guid Id,
    Guid TargetOrganizationId,
    bool RequireTechnologyAssociations,
    bool RequireServiceAgreementAssociations,
    Guid ConcurrencyToken);

public sealed record AssessmentApplicabilityMutationResult(
    Guid AssessmentId,
    int VersionNumber,
    Guid ConcurrencyToken);

public sealed record ArtifactPublicationApplicabilityPlan(
    ArtifactApplicabilityDraft Applicability,
    IReadOnlyList<Guid> TechnologyDefinitionIds,
    IReadOnlyList<Guid> ServiceAgreementDefinitionIds);

public sealed class ArtifactApplicabilityValidationException
    : Exception
{
    public ArtifactApplicabilityValidationException(
        string code,
        string message)
        : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}

public sealed class ArtifactApplicabilityConcurrencyException
    : Exception
{
    public ArtifactApplicabilityConcurrencyException(
        string message)
        : base(message)
    {
    }
}
/*
 * Legacy snapshot type name retained for compatibility.
 * It represents an exact assessable Objective/SubObjective
 * mapping resolved into an Assessment by stable logical identity.
 */
public sealed record ApplicableAssessmentControlSnapshot(
    Guid AssessmentFrameworkNodeId,
    Guid FrameworkVersionId,
    Guid LogicalNodeId,
    string NodeKey,
    string Code,
    string Title);
