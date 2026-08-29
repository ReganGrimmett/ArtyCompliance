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
        bool IsCollected);

public sealed record
    AssessmentObjectiveDocumentProjectionResult(
        Guid MappingId,
        Guid ManagedDocumentId,
        Guid? ManagedDocumentVersionId,
        string Title,
        string WorkflowState,
        string RelationshipType,
        string? TargetStableKey,
        int? PageStart,
        Guid ConcurrencyToken);

public sealed record
    AssessmentObjectiveFindingProjectionResult(
        Guid FindingId,
        string ReferenceCode,
        string FindingTypeKey,
        string Title,
        string? SeverityKey,
        string LifecycleState,
        Guid ConcurrencyToken);

public sealed record
    AssessmentObjectiveTaskProjectionResult(
        Guid WorkItemId,
        string WorkItemKey,
        string Title,
        string Status,
        string Priority,
        Guid? OwnerUserId,
        DateTime? DueAtUtc,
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