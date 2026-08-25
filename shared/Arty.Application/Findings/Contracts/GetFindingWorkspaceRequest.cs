namespace Arty.Application.Findings.Contracts;


public sealed record GetFindingWorkspaceRequest
{

    public required Guid ActorOrganizationId { get; init; }

    public required Guid TargetOrganizationId { get; init; }

    public bool IsProviderAccess { get; init; }

}
