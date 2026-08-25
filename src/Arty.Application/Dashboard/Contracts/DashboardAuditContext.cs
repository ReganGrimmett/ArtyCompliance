namespace Arty.Application.Dashboard.Contracts;

public sealed record DashboardAuditContext
{
    public required Guid ActorOrganizationId { get; init; }

    public required Guid TargetOrganizationId { get; init; }

    public required DateTime RequestedAtUtc { get; init; }
}
