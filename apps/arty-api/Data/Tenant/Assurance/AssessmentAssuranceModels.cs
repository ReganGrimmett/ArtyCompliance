using Arty.Application.Assurance;

namespace Arty.Api.Data.Tenant.Assurance;

public sealed class AssessmentAssuranceReview
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid AssessmentId { get; set; }

    public string ReviewKey { get; set; } =
        string.Empty;

    public string ReviewType { get; set; } =
        string.Empty;

    public string Title { get; set; } =
        string.Empty;

    public string? Notes { get; set; }

    public string Status { get; set; } =
        AssuranceReviewStates.Open;

    public Guid OpenedByUserId { get; set; }

    public Guid? OpenedActorOrganizationId
    {
        get;
        set;
    }

    public Guid TargetOrganizationId { get; set; }

    public string OpenedAccessPath { get; set; } =
        string.Empty;

    public string? OpenedDesignation { get; set; }

    public Guid? OpenedAccessGrantId { get; set; }

    public DateTime OpenedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? CompletedByUserId { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    public Guid? CancelledByUserId { get; set; }

    public DateTime? CancelledAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class AssessmentAssuranceObservation
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ReviewId { get; set; }

    public Guid AssessmentId { get; set; }

    public string ReferenceCode { get; set; } =
        string.Empty;

    public string TargetType { get; set; } =
        string.Empty;

    public Guid TargetId { get; set; }

    public Guid? TargetVersionId { get; set; }

    public string Category { get; set; } =
        string.Empty;

    public string? SeverityKey { get; set; }

    public string Title { get; set; } =
        string.Empty;

    public string Body { get; set; } =
        string.Empty;

    public string Status { get; set; } =
        AssuranceObservationStates.Open;

    public string? Resolution { get; set; }

    public Guid CreatedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;

    public Guid? UpdatedByUserId { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public Guid? ResolvedByUserId { get; set; }

    public DateTime? ResolvedAtUtc { get; set; }

    public Guid? WithdrawnByUserId { get; set; }

    public DateTime? WithdrawnAtUtc { get; set; }

    public Guid ConcurrencyToken { get; set; } =
        Guid.NewGuid();
}

public sealed class AssessmentAssuranceComment
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ReviewId { get; set; }

    public Guid? ObservationId { get; set; }

    public Guid AssessmentId { get; set; }

    public string Body { get; set; } =
        string.Empty;

    public Guid CreatedByUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}

public sealed class AssessmentAssuranceHistory
{
    public Guid Id { get; set; } =
        Guid.NewGuid();

    public Guid ReviewId { get; set; }

    public Guid? ObservationId { get; set; }

    public Guid AssessmentId { get; set; }

    public string Action { get; set; } =
        string.Empty;

    public string? FromState { get; set; }

    public string? ToState { get; set; }

    public string SnapshotJson { get; set; } =
        "{}";

    public string? DetailJson { get; set; }

    public Guid ActorUserId { get; set; }

    public Guid? ActorOrganizationId { get; set; }

    public Guid TargetOrganizationId { get; set; }

    public string AccessPath { get; set; } =
        string.Empty;

    public string? Designation { get; set; }

    public Guid? AccessGrantId { get; set; }

    public DateTime CreatedAtUtc { get; set; } =
        DateTime.UtcNow;
}