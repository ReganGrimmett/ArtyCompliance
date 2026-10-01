using Arty.Application.Artimation;
using Arty.Application.Security;

namespace Arty.Api.Services.Artimation;

public static class ArtimationRequestActorResolver
{
    // STEP241C1_CANONICAL_REQUEST_ACTOR

    public static ArtimationActorContext Require(
        ActiveSecurityContext current,
        Guid targetOrganizationId)
    {
        ArgumentNullException.ThrowIfNull(
            current);

        if (
            targetOrganizationId ==
                Guid.Empty ||
            current.UserId ==
                Guid.Empty ||
            current.TargetOrganizationId !=
                targetOrganizationId ||
            !current.ActorOrganizationId.HasValue ||
            current.ActorOrganizationId.Value ==
                Guid.Empty)
        {
            throw Denied();
        }

        var actor =
            new ArtimationActorContext(
                current.UserId,
                current.ActorOrganizationId.Value,
                current.TargetOrganizationId,
                current.AccessPath.ToString(),
                current.Designation?.ToString(),
                current.AccessGrantId);

        try
        {
            ArtimationGovernanceRules
                .ValidateExecutionActor(
                    actor,
                    targetOrganizationId);
        }
        catch (
            ArtimationValidationException
            exception)
        {
            throw new UnauthorizedAccessException(
                "Artimation request actor context is not authorized.",
                exception);
        }

        return actor;
    }

    private static UnauthorizedAccessException
        Denied() =>
        new(
            "Artimation request actor context is not authorized.");
}