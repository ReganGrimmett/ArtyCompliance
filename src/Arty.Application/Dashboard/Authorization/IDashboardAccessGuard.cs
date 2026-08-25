using Arty.Application.Dashboard.Contracts;

namespace Arty.Application.Dashboard.Authorization;

public interface IDashboardAccessGuard
{
    void Validate(
        DashboardSecurityContext context);
}
