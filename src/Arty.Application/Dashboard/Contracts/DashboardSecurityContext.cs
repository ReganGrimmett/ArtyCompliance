namespace Arty.Application.Dashboard.Contracts;

public sealed record DashboardSecurityContext
{
    public required Guid ActorOrganizationId { get; init; }

    public required Guid TargetOrganizationId { get; init; }

    public bool IsProviderAccess { get; init; }
}
