using Arty.Api.Data.Tenant.Frameworks;
using Arty.Api.Services;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static partial class FrameworksEndpoints
{
    /*
     * STEP238JA_SERVER_AUTHORITATIVE_DELETION_ELIGIBILITY
     *
     * Permanent deletion eligibility is derived from tenant
     * persistence at request time. The portal must never infer
     * downstream reference safety from cached Framework metadata.
     */
    private static async Task<IResult>
        GetFrameworkDeletionEligibilityAsync(
            Guid organizationId,
            Guid frameworkId,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken);

        if (current is null)
        {
            return Results.Unauthorized();
        }

        if (
            current.TargetOrganizationId !=
            organizationId)
        {
            return Results.NotFound();
        }

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var authoringOrganizationId =
            current.ActorOrganizationId ??
            current.TargetOrganizationId;

        var service =
            new FrameworkDeletionEligibilityTenantService(
                tenantDb);

        var result =
            await service.GetAsync(
                frameworkId,
                authoringOrganizationId,
                cancellationToken);

        return result is null
            ? Results.NotFound()
            : Results.Ok(result);
    }
}