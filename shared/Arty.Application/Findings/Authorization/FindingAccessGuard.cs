using Arty.Application.Findings.Contracts;


namespace Arty.Application.Findings.Authorization;


public sealed class FindingAccessGuard :
    IFindingAccessGuard
{

    public void Validate(
        FindingAccessContext context)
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


        if(
            !context.IsProviderAccess &&
            context.CanViewProviderInternalNotes)
        {
            throw new UnauthorizedAccessException(
                "Provider internal notes cannot be exposed to organizations.");
        }

    }

}
