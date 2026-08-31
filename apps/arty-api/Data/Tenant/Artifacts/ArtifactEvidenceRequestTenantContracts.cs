using Arty.Api.Data.Tenant.Definitions;

namespace Arty.Api.Data.Tenant.Artifacts;

// STEP234D1T_C_B1_EVIDENCE_REQUEST_CONTRACTS

public sealed record ArtifactEvidenceRequestQuery(
    Guid TargetOrganizationId,
    Guid? AssessmentId,
    string? Search,
    IReadOnlyList<string> Statuses,
    IReadOnlyList<string> Priorities,
    Guid? AssignedToUserId,
    DateTime? DueFromUtc,
    DateTime? DueToUtc,
    int Page,
    int PageSize);

public sealed record CreateArtifactEvidenceRequestCommand(
    Guid TargetOrganizationId,
    Guid AssessmentId,
    Guid? ArtifactDefinitionOwnerOrganizationId,
    Guid? ArtifactDefinitionId,
    Guid? ArtifactDefinitionVersionId,
    Guid? RequirementNodeId,
    IReadOnlyList<Guid> ObjectiveNodeIds,
    string Title,
    string EvidenceNeeded,
    string? Description,
    string? ExpectedFormat,
    string? CollectionMethod,
    Guid? AssignedToUserId,
    string? Priority,
    DateTime? DueAtUtc,
    string? Notes,
    DefinitionActorContext Actor);

public sealed record AssignArtifactEvidenceRequestCommand(
    Guid TargetOrganizationId,
    Guid AssessmentId,
    Guid EvidenceRequestId,
    Guid AssignedToUserId,
    Guid ExpectedConcurrencyToken,
    DefinitionActorContext Actor);

public sealed record TransitionArtifactEvidenceRequestCommand(
    Guid TargetOrganizationId,
    Guid AssessmentId,
    Guid EvidenceRequestId,
    string ToStatus,
    string? Reason,
    Guid ExpectedConcurrencyToken,
    DefinitionActorContext Actor);

public sealed record LinkArtifactToEvidenceRequestCommand(
    Guid TargetOrganizationId,
    Guid AssessmentId,
    Guid EvidenceRequestId,
    Guid ArtifactId,
    Guid? ArtifactVersionId,
    Guid ExpectedConcurrencyToken,
    DefinitionActorContext Actor);

public sealed record ArtifactEvidenceRequestObjectiveResult(
    Guid AssessmentFrameworkNodeId,
    string? ObjectiveCodeSnapshot);

public sealed record ArtifactEvidenceRequestArtifactResult(
    Guid AssociationId,
    Guid ArtifactId,
    Guid ArtifactVersionId,
    Guid ArtifactOwnerOrganizationId,
    Guid? ArtifactSourceDataInstanceId,
    string OwnershipKind,
    string ArtifactName,
    DateTime LinkedAtUtc);

public sealed record ArtifactEvidenceRequestItemResult(
    Guid Id,
    string RequestNumber,
    Guid AssessmentId,
    Guid TargetOrganizationId,
    Guid? ArtifactDefinitionOwnerOrganizationId,
    Guid? ArtifactDefinitionId,
    Guid? ArtifactDefinitionVersionId,
    Guid? RequirementNodeId,
    string Title,
    string EvidenceNeeded,
    string? FrameworkSnapshot,
    string? RequirementSnapshot,
    Guid RequestedByUserId,
    Guid? RecipientOrganizationId,
    Guid? AssignedToUserId,
    string Priority,
    DateTime RequestedAtUtc,
    DateTime? DueAtUtc,
    string Status,
    DateTime? ResolvedAtUtc,
    DateTime? UpdatedAtUtc,
    int ObjectiveCount,
    int LinkedArtifactCount,
    Guid ConcurrencyToken);

public sealed record ArtifactEvidenceRequestListResult(
    IReadOnlyList<ArtifactEvidenceRequestItemResult> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record ArtifactEvidenceRequestDetailResult(
    Guid Id,
    string RequestNumber,
    Guid AssessmentId,
    Guid TargetOrganizationId,
    Guid? ArtifactDefinitionOwnerOrganizationId,
    Guid? ArtifactDefinitionId,
    Guid? ArtifactDefinitionVersionId,
    Guid? RequirementNodeId,
    string Title,
    string EvidenceNeeded,
    string? Description,
    string? FrameworkSnapshot,
    string? RequirementSnapshot,
    string? ExpectedFormat,
    string CollectionMethod,
    Guid RequestedByUserId,
    Guid? ActorOrganizationId,
    Guid? RecipientOrganizationId,
    Guid? AssignedToUserId,
    string Priority,
    DateTime RequestedAtUtc,
    DateTime? DueAtUtc,
    string Status,
    string? Notes,
    DateTime? ResolvedAtUtc,
    DateTime? UpdatedAtUtc,
    IReadOnlyList<ArtifactEvidenceRequestObjectiveResult>
        Objectives,
    IReadOnlyList<ArtifactEvidenceRequestArtifactResult>
        Artifacts,
    Guid ConcurrencyToken);

public sealed class ArtifactEvidenceRequestTenantException
    : Exception
{
    public ArtifactEvidenceRequestTenantException(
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