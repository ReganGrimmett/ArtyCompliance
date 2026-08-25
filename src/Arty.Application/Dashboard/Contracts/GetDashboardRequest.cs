namespace Arty.Application.Dashboard.Contracts;

public sealed record GetDashboardRequest(
    DashboardSecurityContext SecurityContext);
