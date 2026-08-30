namespace Arty.Api.Data.Tenant.Execution;

public sealed record
    AssessmentObjectiveConnectedSection<T>(
        bool CanView,
        IReadOnlyList<T> Items);

public sealed record
    AssessmentObjectiveArtifactProjectionResult(
        Guid RelationshipId,
        Guid AssessmentArtifactRequirementId,
        Guid? ArtifactId,
        string Name,
        string ArtifactType,
        string RelationshipType,
        string ReferenceMode,
        bool IsCollected,
        int? VersionNumber,
        string Status,
        string? Source,
        string? CreatedBy,
        DateTime? CollectionDateUtc,
        DateTime? UpdatedAtUtc);

public sealed record
    AssessmentObjectiveDocumentProjectionResult(
        Guid MappingId,
        Guid ManagedDocumentId,
        Guid? ManagedDocumentVersionId,
        string Title,
        string DocumentType,
        Guid? OwnerOrganizationId,
        int? VersionNumber,
        string WorkflowState,
        string RelationshipType,
        string? TargetStableKey,
        int? PageStart,
        int? PageEnd,
        string? SectionAnchor,
        string BindingMode,
        DateTime? UpdatedAtUtc,
        Guid ConcurrencyToken);

public sealed record
    AssessmentObjectiveFindingProjectionResult(
        Guid FindingId,
        string ReferenceCode,
        string FindingTypeKey,
        string Title,
        string Statement,
        string? SeverityKey,
        string LifecycleState,
        DateTime CreatedAtUtc,
        DateTime? UpdatedAtUtc,
        DateTime? ResolvedAtUtc,
        DateTime? ClosedAtUtc,
        Guid ConcurrencyToken);

public sealed record
    AssessmentObjectiveTaskProjectionResult(
        Guid WorkItemId,
        string WorkItemKey,
        string Title,
        string? Description,
        string Status,
        string Priority,
        Guid? OwnerUserId,
        Guid? OwnerResourceRoleDefinitionId,
        DateTime? StartAtUtc,
        DateTime? DueAtUtc,
        DateTime? CompletedAtUtc,
        DateTime CreatedAtUtc,
        DateTime? UpdatedAtUtc,
        Guid ConcurrencyToken);

public sealed record
    AssessmentObjectiveConnectedCountsResult(
        int ArtifactCount,
        int DocumentCount,
        int FindingCount,
        int TaskCount);

public sealed record
    AssessmentObjectiveConnectedWorkspaceResult(
        Guid AssessmentId,
        Guid AssessmentFrameworkNodeId,
        Guid LogicalNodeId,
        AssessmentObjectiveConnectedSection<
            AssessmentObjectiveArtifactProjectionResult>
            Artifacts,
        AssessmentObjectiveConnectedSection<
            AssessmentObjectiveDocumentProjectionResult>
            Documentation,
        AssessmentObjectiveConnectedSection<
            AssessmentObjectiveFindingProjectionResult>
            Findings,
        AssessmentObjectiveConnectedSection<
            AssessmentObjectiveTaskProjectionResult>
            Tasks,
        AssessmentObjectiveConnectedCountsResult Counts);