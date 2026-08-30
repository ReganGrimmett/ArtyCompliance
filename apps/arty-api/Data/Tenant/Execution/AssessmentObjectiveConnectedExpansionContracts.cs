namespace Arty.Api.Data.Tenant.Execution;

public sealed record
    AssessmentObjectivePoamPlanOptionResult(
        Guid PlanId,
        string PlanKey,
        string Title,
        string Status,
        Guid ConcurrencyToken);

public sealed record
    AssessmentObjectivePoamProjectionResult(
        Guid PlanId,
        string PlanKey,
        string PlanTitle,
        string PlanStatus,
        Guid ItemId,
        Guid? FindingId,
        Guid AssessmentFrameworkNodeId,
        string? RequirementStableKey,
        string Title,
        string Deficiency,
        string RemediationPlan,
        string Status,
        string EligibilityState,
        string? EligibilityReasonCode,
        Guid? ResponsibleUserId,
        string? ResponsibleParty,
        DateTime? TargetCompletionDateUtc,
        DateTime? ActualCompletionDateUtc,
        DateTime? UpdatedAtUtc,
        Guid ConcurrencyToken);

public sealed record
    AssessmentObjectiveDiscussionResult(
        bool SourceAvailable,
        string? Discussion,
        string? FurtherDiscussion,
        string DiscussionEmptyState,
        string FurtherDiscussionEmptyState,
        string EmptyState);

public sealed record
    AssessmentObjectiveConnectedCapabilitiesResult(
        bool CanViewArtifacts,
        bool CanViewDocumentation,
        bool CanViewFindings,
        bool CanCreateFinding,
        bool CanViewPoam,
        bool CanCreatePoam,
        bool CanViewTasks,
        bool CanCreateTask,
        bool CanAssignTask,
        bool CanViewHistory);

public sealed record
    CreateAssessmentObjectiveFindingRequest(
        string? ReferenceCode,
        string FindingTypeKey,
        string Title,
        string Statement,
        string? Impact,
        string? Recommendation,
        string? SeverityKey,
        string SourceType = "Manual",
        string? SourceReference = null);

public sealed record
    CreateAssessmentObjectivePoamItemRequest(
        Guid ExpectedPlanConcurrencyToken,
        Guid? FindingId,
        string Title,
        string Deficiency,
        string RemediationPlan,
        Guid? ResponsibleUserId = null,
        string? ResponsibleParty = null,
        DateTime? TargetCompletionDateUtc = null,
        int SortOrder = 0);

public sealed record
    CreateAssessmentObjectiveTaskRequest(
        string? WorkItemKey,
        string Title,
        string? Description,
        string Priority,
        Guid? OwnerUserId,
        Guid? OwnerResourceRoleDefinitionId,
        DateTime? StartAtUtc,
        DateTime? DueAtUtc);

public sealed record
    AssessmentObjectiveTaskCreateResult(
        Guid WorkItemId,
        Guid AssessmentFrameworkNodeId,
        Guid WorkItemLinkId,
        string WorkItemKey,
        string Title,
        string Status,
        string Priority,
        Guid? OwnerUserId,
        DateTime? DueAtUtc,
        Guid ConcurrencyToken);

public sealed record
    AssessmentObjectiveAggregateHistoryItemResult(
        Guid Id,
        string Source,
        string EntityType,
        Guid EntityId,
        string Action,
        string? BeforeJson,
        string? AfterJson,
        string? DetailJson,
        Guid? ActorUserId,
        Guid? ActorOrganizationId,
        Guid? TargetOrganizationId,
        string? AccessPath,
        string? Designation,
        Guid? AccessGrantId,
        DateTime OccurredAtUtc)
{
    /*
     * Presentation-only identity enrichment.
     *
     * Tenant audit persistence intentionally retains stable
     * canonical identifiers. Human-readable identity remains
     * authoritative in the Arty control plane and is resolved
     * when the authorized History response is projected.
     */
    public string? ActorDisplayName { get; init; }

    public string? ActorOrganizationName { get; init; }

    public string? TargetOrganizationName { get; init; }
}
