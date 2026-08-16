using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Evidence;
using Arty.Api.Services;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class
    ArtifactEvidenceReuseCandidateEndpoints
{
    public static void
        MapArtifactEvidenceReuseCandidateEndpoints(
            this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/evidence");

        group.MapGet(
                "/reuse-candidates",
                ListAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Reuse);
    }

    private static async Task<IResult>
        ListAsync(
            Guid organizationId,
            Guid assessmentId,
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
                organizationId
        )
        {
            return Results.NotFound();
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new
                ArtifactEvidenceReuseCandidateTenantService(
                    db);

        try
        {
            var result =
                await service.ListAsync(
                    organizationId,
                    assessmentId,
                    DateTime.UtcNow,
                    cancellationToken);

            return Results.Ok(result);
        }
        catch (
            ArtifactEvidenceReuseCandidateValidationException
                exception)
        {
            return Results.BadRequest(
                new
                {
                    error =
                        exception.Message,
                    code =
                        exception.Code
                });
        }
    }
}
