namespace Arty.Api.Data.Tenant.Findings;

public sealed record CreateAssessmentFindingRequest(
    Guid AssessmentId,
    Guid? AssessmentFrameworkNodeId,
    string? ReferenceCode,
    string FindingTypeKey,
    string Title,
    string Statement,
    string? Impact,
    string? Recommendation,
    string? SeverityKey,
    string SourceType = "Manual",
    string? SourceReference = null);

public sealed record UpdateAssessmentFindingRequest(
    Guid ExpectedConcurrencyToken,
    string FindingTypeKey,
    string Title,
    string Statement,
    string? Impact,
    string? Recommendation,
    string? SeverityKey);

public sealed record TransitionAssessmentFindingRequest(
    Guid ExpectedConcurrencyToken,
    string ToState,
    string? Comment = null);

public sealed record ArchiveAssessmentFindingRequest(
    Guid ExpectedConcurrencyToken);

public sealed record CreateAssessmentFindingLinkRequest(
    Guid ExpectedConcurrencyToken,
    string LinkType,
    Guid TargetId,
    Guid? TargetVersionId = null,
    string? TargetStableKey = null,
    string RelationshipType = "RelatesTo",
    string? Notes = null,
    int SortOrder = 0);

public sealed record AssessmentFindingResult(
    Guid FindingId,
    Guid? AssessmentId,
    Guid? AssessmentFrameworkNodeId,
    string ReferenceCode,
    string FindingTypeKey,
    string LifecycleState,
    string? DeterminationSnapshot,
    bool IsArchived,
    Guid ConcurrencyToken);