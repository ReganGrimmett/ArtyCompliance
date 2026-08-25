namespace Arty.Application.Organizations.Contracts;

public sealed record GetOrganizationWorkspaceRequest
{
    public required Guid ActorOrganizationId { get; init; }

    public required Guid TargetOrganizationId { get; init; }

    public bool IsProviderAccess { get; init; }
}
