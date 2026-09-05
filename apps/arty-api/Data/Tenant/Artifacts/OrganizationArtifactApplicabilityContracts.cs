using Arty.Api.Data.Tenant.Definitions;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed record
    OrganizationArtifactApplicabilitySelectionInput(
        Guid DefinitionId,
        IReadOnlyList<Guid> ValueIds);

public sealed record
    OrganizationArtifactApplicabilityValueSelectionResult(
        Guid ValueId,
        string StableKey,
        string Name);

public sealed record
    OrganizationArtifactApplicabilitySelectionResult(
        Guid DefinitionId,
        string StableKey,
        string Name,
        string SelectionMode,
        IReadOnlyList<
            OrganizationArtifactApplicabilityValueSelectionResult>
            Values);

public sealed record
    ReplaceOrganizationArtifactApplicabilityCommand(
        Guid TargetOrganizationId,
        Guid ArtifactId,
        Guid ExpectedConcurrencyToken,
        IReadOnlyList<
            OrganizationArtifactApplicabilitySelectionInput>
            Selections,
        DefinitionActorContext Actor);

public sealed record
    OrganizationArtifactApplicabilityMutationResult(
        Guid ArtifactId,
        Guid ConcurrencyToken,
        IReadOnlyList<
            OrganizationArtifactApplicabilitySelectionResult>
            Applicability);
