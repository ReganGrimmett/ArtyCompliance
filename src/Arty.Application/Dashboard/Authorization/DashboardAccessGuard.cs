using Arty.Application.Dashboard.Contracts;

namespace Arty.Application.Dashboard.Authorization;

public sealed class DashboardAccessGuard :
    IDashboardAccessGuard
{
    public void Validate(
        DashboardSecurityContext context)
    {
        if(
            context.ActorOrganizationId ==
            Guid.Empty)
        {
            throw new UnauthorizedAccessException(
                "Actor organization context is required.");
        }


        if(
            context.TargetOrganizationId ==
            Guid.Empty)
        {
            throw new UnauthorizedAccessException(
                "Target organization context is required.");
        }


        /*
         * Provider access may view authorized
         * client organizations, but never changes
         * ownership of the target data.
         */
    }
}
