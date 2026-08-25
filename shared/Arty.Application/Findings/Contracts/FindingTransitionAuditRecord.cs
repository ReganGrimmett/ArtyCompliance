namespace Arty.Application.Findings.Contracts;


public sealed record FindingTransitionAuditRecord
{

    public required Guid AuditId { get; init; }


    public required Guid FindingId { get; init; }


    public required Guid ActorOrganizationId { get; init; }


    public required FindingLifecycleStatus PreviousStatus { get; init; }


    public required FindingLifecycleStatus NewStatus { get; init; }


    public string? Reason { get; init; }


    public required DateTime CreatedAtUtc { get; init; }

}
