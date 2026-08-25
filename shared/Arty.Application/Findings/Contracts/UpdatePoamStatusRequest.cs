namespace Arty.Application.Findings.Contracts;


public sealed record UpdatePoamStatusRequest
{

    public required Guid PoamId { get; init; }


    public required PoamLifecycleStatus CurrentStatus { get; init; }


    public required PoamLifecycleStatus RequestedStatus { get; init; }


    public required Guid ActorOrganizationId { get; init; }


    public string? Reason { get; init; }

}
