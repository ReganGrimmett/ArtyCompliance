namespace Arty.Application.Findings.Contracts;


public sealed record FindingTransitionRequest
{

    public required Guid FindingId { get; init; }


    public required FindingLifecycleStatus CurrentStatus { get; init; }


    public required FindingLifecycleStatus RequestedStatus { get; init; }


    public required Guid ActorOrganizationId { get; init; }


    public string? Reason { get; init; }

}
