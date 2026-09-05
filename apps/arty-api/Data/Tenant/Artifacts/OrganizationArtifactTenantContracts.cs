using Arty.Api.Data.Tenant.Definitions;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed record OrganizationArtifactLibraryQuery(
    Guid TargetOrganizationId,
    string? Search,
    bool IncludeArchived,
    int Page,
    int PageSize,
    string? Status = null,
    string? ArtifactType = null,
    string? Framework = null,
    string? CollectionMethod = null,
    string? AssessmentUsage = null,
    int? UpdatedWithinDays = null,
    string? SourceType = null,
    string? SortField = null,
    string? SortDirection = null,
    IReadOnlyList<string>? ApplicabilityFilters = null);

public sealed record CreateOrganizationArtifactCommand(
    Guid TargetOrganizationId,
    string Name,
    string? Description,
    string? ArtifactType,
    string? CollectionMethod,
    string? SourceType,
    string? SourceSystem,
    Guid? ArtifactDefinitionId,
    Guid? ArtifactDefinitionVersionId,
    Guid? OriginOperationId,
    string? MetadataJson,
    string? ProvenanceJson,
    DefinitionActorContext Actor,
    IReadOnlyList<
        OrganizationArtifactApplicabilitySelectionInput>?
        ApplicabilitySelections = null);

public sealed record LinkOrganizationArtifactToAssessmentCommand(
    Guid TargetOrganizationId,
    Guid AssessmentId,
    Guid ArtifactId,
    Guid? ArtifactVersionId,
    IReadOnlyList<Guid> AssessmentFrameworkNodeIds,
    string? LinkReason,
    DefinitionActorContext Actor);

public sealed record OrganizationArtifactLibraryItemResult(
    Guid ArtifactId,
    Guid OwnerOrganizationId,
    string OwnershipKind,
    string AccessClassification,
    string Name,
    string? Description,
    string ArtifactType,
    string Status,
    string CollectionMethod,
    string SourceType,
    string? SourceSystem,
    Guid? ArtifactDefinitionId,
    Guid? ArtifactDefinitionVersionId,
    Guid? CurrentVersionId,
    Guid? CurrentFinalizedVersionId,
    int VersionCount,
    int AssessmentUseCount,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    Guid ConcurrencyToken,
    Guid? FrameworkId = null,
    string? FrameworkName = null,
    Guid? FrameworkVersionId = null,
    int ObjectiveMappingCount = 0);

public sealed record OrganizationArtifactLibraryResult(
    IReadOnlyList<OrganizationArtifactLibraryItemResult>
        Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record OrganizationArtifactAssessmentUseResult(
    Guid AssociationId,
    Guid AssessmentId,
    Guid? ArtifactVersionId,
    bool IsActive,
    IReadOnlyList<Guid> AssessmentFrameworkNodeIds,
    DateTime LinkedAtUtc);

public sealed record OrganizationArtifactDetailResult(
    OrganizationArtifactLibraryItemResult Artifact,
    IReadOnlyList<OrganizationArtifactAssessmentUseResult>
        AssessmentUses,
    IReadOnlyList<
        OrganizationArtifactApplicabilitySelectionResult>?
        Applicability = null);

public sealed record OrganizationArtifactAssessmentLinkResult(
    Guid AssociationId,
    Guid AssessmentId,
    Guid ArtifactId,
    Guid? ArtifactVersionId,
    IReadOnlyList<Guid> AssessmentFrameworkNodeIds,
    bool CreatedAssociation,
    bool ReactivatedAssociation,
    int CreatedObjectiveLinks);

public sealed class OrganizationArtifactTenantException
    : Exception
{
    public OrganizationArtifactTenantException(
        int statusCode,
        string code,
        string message,
        Exception? innerException = null)
        : base(
            message,
            innerException)
    {
        StatusCode =
            statusCode;

        Code =
            code;
    }

    public int StatusCode { get; }

    public string Code { get; }
}
