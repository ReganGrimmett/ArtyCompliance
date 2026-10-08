using Arty.Api.Data.Tenant.Definitions;

namespace Arty.Api.Data.Tenant.Artifacts;

public sealed record
    OrganizationArtifactRichTextDocument(
        int SchemaVersion,
        string ContentJson);

public sealed record
    OrganizationArtifactRichTextInput(
        OrganizationArtifactRichTextDocument?
            Description,
        OrganizationArtifactRichTextDocument?
            CollectionInstructions,
        OrganizationArtifactRichTextDocument?
            ReviewerGuidance);

public sealed record
    OrganizationArtifactRichTextResult(
        OrganizationArtifactRichTextDocument?
            Description,
        OrganizationArtifactRichTextDocument?
            CollectionInstructions,
        OrganizationArtifactRichTextDocument?
            ReviewerGuidance);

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
    IReadOnlyList<string>? ApplicabilityFilters = null,
    bool IncludeDeleted = false,
    bool DeletedOnly = false, Guid? ApplicableAssessmentId = null);

public sealed record
    OrganizationArtifactObjectiveMappingInput(
        Guid FrameworkId,
        Guid FrameworkVersionId,
        Guid FrameworkNodeId,
        Guid LogicalNodeId,
        string? MappingRationale);

public sealed record
    AddOrganizationArtifactObjectiveMappingsCommand(
        Guid TargetOrganizationId,
        Guid ArtifactId,
        Guid ExpectedConcurrencyToken,
        IReadOnlyList<
            OrganizationArtifactObjectiveMappingInput>
            Mappings,
        DefinitionActorContext Actor);

public sealed record
    UpdateOrganizationArtifactObjectiveMappingRationaleCommand(
        Guid TargetOrganizationId,
        Guid ArtifactId,
        Guid MappingId,
        Guid ExpectedConcurrencyToken,
        string? MappingRationale,
        DefinitionActorContext Actor);

public sealed record
    RemoveOrganizationArtifactObjectiveMappingCommand(
        Guid TargetOrganizationId,
        Guid ArtifactId,
        Guid MappingId,
        Guid ExpectedConcurrencyToken,
        DefinitionActorContext Actor);
public sealed record
    OrganizationArtifactConfigurationInput(
        string? ExpectedFileNamePattern,
        IReadOnlyList<string>? ExpectedFileExtensions,
        string? CollectionInstructions,
        string? ReviewerGuidance);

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
        ApplicabilitySelections = null,
    IReadOnlyList<
        OrganizationArtifactObjectiveMappingInput>?
            ObjectiveMappings = null,
    OrganizationArtifactConfigurationInput?
        Configuration = null,
    Guid? AuthenticationSourceId = null);

public sealed record UpdateOrganizationArtifactCommand(
    Guid TargetOrganizationId,
    Guid ArtifactId,
    Guid ExpectedConcurrencyToken,
    string Name,
    string? Description,
    string? ArtifactType,
    string? CollectionMethod,
    string? SourceType,
    string? SourceSystem,
    OrganizationArtifactConfigurationInput?
        Configuration,
    DefinitionActorContext Actor,
    OrganizationArtifactRichTextInput?
        RichText = null);

public sealed record ArchiveOrganizationArtifactCommand(
    Guid TargetOrganizationId,
    Guid ArtifactId,
    Guid ExpectedConcurrencyToken,
    string? Reason,
    DefinitionActorContext Actor);

public sealed record RestoreOrganizationArtifactCommand(
    Guid TargetOrganizationId,
    Guid ArtifactId,
    Guid ExpectedConcurrencyToken,
    DefinitionActorContext Actor);

public sealed record DeleteOrganizationArtifactCommand(
    Guid TargetOrganizationId,
    Guid ArtifactId,
    Guid ExpectedConcurrencyToken,
    string Reason,
    DefinitionActorContext Actor);

public sealed record
    RestoreDeletedOrganizationArtifactCommand(
        Guid TargetOrganizationId,
        Guid ArtifactId,
        Guid ExpectedConcurrencyToken,
        DefinitionActorContext Actor);

public sealed record
    DuplicateOrganizationArtifactCommand(
        Guid TargetOrganizationId,
        Guid ArtifactId,
        Guid ExpectedConcurrencyToken,
        string Name,
        Guid OperationId,
        DefinitionActorContext Actor);

public sealed record
    LinkOrganizationArtifactToAssessmentCommand(
        Guid TargetOrganizationId,
        Guid AssessmentId,
        Guid ArtifactId,
        Guid? ArtifactVersionId,
        IReadOnlyList<Guid> AssessmentFrameworkNodeIds,
        string? LinkReason,
        DefinitionActorContext Actor);

/// <summary>
/// Organization Artifact library projection.
/// Status represents the governed publication lifecycle exposed by the
/// Organization Artifact workspace. Evidence/file lifecycle remains a
/// separate authority on Artifact and ArtifactVersion workflows.
/// </summary>
public sealed record OrganizationArtifactLibraryItemResult(
    Guid ArtifactId,
    Guid OwnerOrganizationId,
    string OwnershipKind,
    string AccessClassification,
    string Name,
    string? Description,
    string ArtifactType,
    string Status,
    bool IsArchived,
    bool IsDeleted,
    DateTime? DeletedAtUtc,
    string? ArchivedFromStatus,
    string? ArchiveReason,
    DateTime? RestoredAtUtc,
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

public sealed record
    OrganizationArtifactAssessmentPrimaryResourceResult(
        Guid AssignmentId,
        string RoleKey,
        string RoleName,
        Guid AssignedUserId,
        string? DisplayName = null);

public sealed record
    OrganizationArtifactAssessmentUseResult(
        Guid AssociationId,
        Guid AssessmentId,
        Guid? ArtifactVersionId,
        bool IsActive,
        IReadOnlyList<Guid> AssessmentFrameworkNodeIds,
        DateTime LinkedAtUtc,
        string? AssessmentName = null,
        string? AssessmentType = null,
        string? AssessmentStatus = null,
        DateTime? ArtifactDueDate = null,
        DateTime? LastActivityAtUtc = null,
        IReadOnlyList<
            OrganizationArtifactAssessmentPrimaryResourceResult>?
            PrimaryResources = null,
        string? SubmissionStatus = null,
        int EvidenceRequestCount = 0);

public sealed record
    OrganizationArtifactRecentActivityResult(
        Guid AuditEventId,
        string EventType,
        Guid? AssessmentId,
        Guid? ArtifactVersionId,
        Guid UserId,
        Guid ActorOrganizationId,
        string AccessPath,
        string? Designation,
        DateTime OccurredAtUtc);
public sealed record
    OrganizationArtifactObjectiveMappingResult(
        Guid MappingId,
        Guid FrameworkId,
        Guid FrameworkVersionId,
        Guid FrameworkNodeId,
        Guid LogicalNodeId,
        string ObjectiveCode,
        string ObjectiveTitle,
        string? ControlCode,
        string? ControlTitle,
        string? DomainTitle,
        string? MappingRationale,
        DateTime CreatedAtUtc,
        DateTime? UpdatedAtUtc);

public sealed record
    OrganizationArtifactObjectiveMappingMutationResult(
        Guid ArtifactId,
        Guid ConcurrencyToken,
        int ObjectiveMappingCount,
        IReadOnlyList<
            OrganizationArtifactObjectiveMappingResult>
            Mappings);
public sealed record
    OrganizationArtifactConfigurationResult(
        string? ExpectedFileNamePattern,
        IReadOnlyList<string> ExpectedFileExtensions,
        string? CollectionInstructions,
        string? ReviewerGuidance,
        Guid? ArtimationDefinitionId,
        Guid? ArtimationVersionId,
        Guid? IntegrationConnectionId,
        string? ScheduleExpression,
        string AutomationConfigurationJson,
        Guid ConcurrencyToken);

public sealed record OrganizationArtifactDetailResult(
    OrganizationArtifactLibraryItemResult Artifact,
    IReadOnlyList<OrganizationArtifactAssessmentUseResult>
        AssessmentUses,
    IReadOnlyList<
        OrganizationArtifactApplicabilitySelectionResult>?
        Applicability = null,
    IReadOnlyList<
        OrganizationArtifactObjectiveMappingResult>?
        ObjectiveMappings = null,
    OrganizationArtifactConfigurationResult?
        Configuration = null,
    IReadOnlyList<
        OrganizationArtifactRecentActivityResult>?
        RecentActivity = null,
    OrganizationArtifactRichTextResult?
        RichText = null);

public sealed record
    OrganizationArtifactLifecycleMutationResult(
        Guid ArtifactId,
        string Status,
        bool IsArchived,
        bool IsDeleted,
        DateTime? DeletedAtUtc,
        string? ArchivedFromStatus,
        string? ArchiveReason,
        DateTime? RestoredAtUtc,
        Guid ConcurrencyToken);

public sealed record
    OrganizationArtifactAssessmentLinkResult(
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
