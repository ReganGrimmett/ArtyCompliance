namespace Arty.Application.Evidence.Contracts;


public sealed record GetEvidenceWorkspaceRequest
{

    public required Guid ActorOrganizationId { get; init; }


    public required Guid TargetOrganizationId { get; init; }


    public bool IsProviderAccess { get; init; }

}
