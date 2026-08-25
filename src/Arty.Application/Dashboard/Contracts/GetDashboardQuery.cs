namespace Arty.Application.Dashboard.Contracts;

public sealed record GetDashboardQuery(
    Guid TargetOrganizationId,
    Guid ActorOrganizationId
);
