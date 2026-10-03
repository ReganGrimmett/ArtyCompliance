using Arty.Application.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;

namespace Arty.Api.Services.Artimation;

public sealed record ArtimationScriptAuthorityContext(
    ActiveSecurityContext Current,
    ArtimationActorContext Actor);

public static class ArtimationScriptAuthority
{
    public static ArtimationScriptAuthorityContext
        RequireOwner(
            ActiveSecurityContext? current,
            Guid ownerOrganizationId,
            string permission)
    {
        if (
            current is null ||
            ownerOrganizationId == Guid.Empty ||
            current.UserId == Guid.Empty ||
            current.TargetOrganizationId !=
                ownerOrganizationId ||
            current.AccessPath !=
                AccessPath.DirectMember ||
            current.AccessGrantId.HasValue ||
            !current.ActorOrganizationId.HasValue ||
            current.ActorOrganizationId.Value !=
                ownerOrganizationId ||
            !ArtimationPermissionCatalog.IsGranted(
                current.Permissions,
                permission))
        {
            throw new UnauthorizedAccessException(
                "Governed Script source is available only in the authorized owning Organization workspace.");
        }

        var actor =
            ArtimationRequestActorResolver.Require(
                current,
                ownerOrganizationId);

        if (
            actor.ActorOrganizationId !=
                ownerOrganizationId ||
            actor.TargetOrganizationId !=
                ownerOrganizationId)
        {
            throw new UnauthorizedAccessException(
                "Governed Script source is available only in the authorized owning Organization workspace.");
        }

        return new(
            current,
            actor);
    }
}