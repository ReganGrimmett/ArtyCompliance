using Arty.Application.Evidence.Contracts;


namespace Arty.Application.Evidence.Authorization;


public sealed class EvidenceAccessGuard :
    IEvidenceAccessGuard
{

    public void Validate(
        EvidenceAccessContext context)
    {

        if(
            context.ActorOrganizationId ==
            Guid.Empty)
        {
            throw new UnauthorizedAccessException(
                "Actor organization is required.");
        }


        if(
            context.TargetOrganizationId ==
            Guid.Empty)
        {
            throw new UnauthorizedAccessException(
                "Target organization is required.");
        }


        /*
         * Provider-owned reusable IP remains
         * in the provider management plane.
         *
         * Organization evidence may be viewed
         * only through the target organization
         * boundary.
         */

    }

}
