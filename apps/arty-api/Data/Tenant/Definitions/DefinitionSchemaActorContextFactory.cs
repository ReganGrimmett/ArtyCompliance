using Arty.Application.Security;

namespace Arty.Api.Data.Tenant.Definitions;

public static class DefinitionSchemaActorContextFactory
{
    public static bool TryCreate(
        ActiveSecurityContext? current,
        Guid targetOrganizationId,
        out DefinitionActorContext actor)
    {
        actor = null!;

        if (current is null ||
            targetOrganizationId == Guid.Empty ||
            current.TargetOrganizationId !=
                targetOrganizationId)
        {
            return false;
        }

        actor =
            new DefinitionActorContext(
                UserId:
                    current.UserId,

                ActorOrganizationId:
                    current.ActorOrganizationId,

                AccessPath:
                    current.AccessPath.ToString(),

                Designation:
                    current.Designation?.ToString(),

                AccessGrantId:
                    current.AccessGrantId);

        return true;
    }
}