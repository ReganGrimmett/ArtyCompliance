namespace Arty.Api.Data.Tenant.Poam;

public sealed record CreatePoamPlanRequest(
    Guid AssessmentId,
    string? PlanKey,
    string PurposeKey,
    string Title,
    string? ComplianceLevelKey = null,
    DateTime? ConditionalStatusDateUtc = null,
    string? AssessmentTrackKey = null);

public sealed record UpdatePoamPlanRequest(
    Guid ExpectedConcurrencyToken,
    string Title);

public sealed record TransitionPoamPlanRequest(
    Guid ExpectedConcurrencyToken,
    string ToState,
    string? Comment = null);

public sealed record ArchivePoamPlanRequest(
    Guid ExpectedConcurrencyToken);

public sealed record CreatePoamItemRequest(
    Guid ExpectedPlanConcurrencyToken,
    Guid? FindingId,
    Guid? AssessmentFrameworkNodeId,
    string? RequirementStableKey,
    string Title,
    string Deficiency,
    string RemediationPlan,
    Guid? ResponsibleUserId = null,
    string? ResponsibleParty = null,
    DateTime? TargetCompletionDateUtc = null,
    int SortOrder = 0);

public sealed record UpdatePoamItemRequest(
    Guid ExpectedConcurrencyToken,
    string Title,
    string Deficiency,
    string RemediationPlan,
    Guid? ResponsibleUserId,
    string? ResponsibleParty,
    DateTime? TargetCompletionDateUtc,
    int SortOrder);

public sealed record TransitionPoamItemRequest(
    Guid ExpectedConcurrencyToken,
    string ToState,
    string? Comment = null);

public sealed record CreatePoamMilestoneRequest(
    Guid ExpectedItemConcurrencyToken,
    int Sequence,
    string Title,
    string? Description,
    DateTime? DueAtUtc);

public sealed record TransitionPoamMilestoneRequest(
    Guid ExpectedConcurrencyToken,
    string ToState,
    string? Comment = null);

public sealed record EvaluateCmmcPoamItemEligibilityRequest(
    Guid ExpectedConcurrencyToken,
    int? Level2AssessmentScore = null,
    int? DeductionPoints = null,
    bool EncryptionEmployedButNotFipsValidated = false,
    int? Level3EnhancedRequirementScore = null,
    int? Level3TotalEnhancedRequirements = null);

public sealed record PoamPlanResult(
    Guid PlanId,
    Guid AssessmentId,
    string PlanKey,
    string PurposeKey,
    string Status,
    string? ComplianceLevelKey,
    string? AssessmentTrackKey,
    string? PolicyProfile,
    DateTime? ConditionalStatusDateUtc,
    DateTime? CloseoutDueAtUtc,
    bool IsArchived,
    Guid ConcurrencyToken);

public sealed record PoamItemResult(
    Guid ItemId,
    Guid PlanId,
    Guid? FindingId,
    Guid? AssessmentFrameworkNodeId,
    string? RequirementStableKey,
    string Status,
    string EligibilityState,
    string? EligibilityReasonCode,
    DateTime? TargetCompletionDateUtc,
    bool IsArchived,
    Guid ConcurrencyToken);
public sealed record CreatePoamEvidenceLinkRequest(
    Guid ExpectedPlanConcurrencyToken,
    Guid? PoamItemId,
    Guid? MilestoneId,
    string LinkType,
    Guid TargetId,
    Guid? TargetVersionId,
    string? TargetStableKey,
    string? Notes);

public sealed record RevokePoamEvidenceLinkRequest(
    Guid ExpectedPlanConcurrencyToken,
    string Reason);

public sealed record RecordPoamCloseoutAssessmentRequest(
    Guid ExpectedPlanConcurrencyToken,
    string AuthorityKind,
    DateTime PerformedAtUtc,
    Guid? AuthorityOrganizationId = null,
    string? Notes = null);

public sealed record ClosePoamPlanRequest(
    Guid ExpectedConcurrencyToken,
    string? Comment = null);

public sealed record PoamCloseoutAssessmentResult(
    Guid CloseoutAssessmentId,
    Guid PlanId,
    int AttemptNumber,
    string AssessmentTrackKey,
    string AuthorityKind,
    string Outcome,
    DateTime PerformedAtUtc);