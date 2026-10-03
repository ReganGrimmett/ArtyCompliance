using System.Text.Json;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class ArtimationScriptTestRunEndpoints
{
    public sealed record QueueTestRunRequest(
        Guid ExpectedConcurrencyToken,
        Guid ValidationSnapshotId,
        Guid ConnectionId,
        Guid ConnectionVersionId,
        JsonElement Parameters,
        int? TimeoutSeconds);

    public sealed record CancelTestRunRequest(
        Guid ExpectedConcurrencyToken);

    public static void MapArtimationScriptTestRunEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/artimation/scripts/{scriptDefinitionId:guid}/test-runs")
                .EnforceTargetOrganizationBoundary();

        group.MapGet(
                "",
                ListAsync)
            .RequirePermission(
                ArtyPermissions.Artimation.Script.View);

        group.MapGet(
                "/{testRunId:guid}",
                GetAsync)
            .RequirePermission(
                ArtyPermissions.Artimation.Script.View);

        group.MapPost(
                "",
                QueueAsync)
            .RequirePermission(
                ArtyPermissions.Artimation.Script.Test);

        group.MapPost(
                "/{testRunId:guid}/cancel",
                CancelAsync)
            .RequirePermission(
                ArtyPermissions.Artimation.Script.Test);
    }

    private static async Task<IResult> ListAsync(
        Guid organizationId,
        Guid scriptDefinitionId,
        int? take,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        ArtimationScriptTestRunTenantService service,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                var authority =
                    await RequireAuthorityAsync(
                        securityContext,
                        organizationId,
                        ArtyPermissions.Artimation
                            .Script.View,
                        cancellationToken);

                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service.ListAsync(
                        db,
                        organizationId,
                        scriptDefinitionId,
                        authority.Actor,
                        take ?? 100,
                        cancellationToken));
            });
    }

    private static async Task<IResult> GetAsync(
        Guid organizationId,
        Guid scriptDefinitionId,
        Guid testRunId,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        ArtimationScriptTestRunTenantService service,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                var authority =
                    await RequireAuthorityAsync(
                        securityContext,
                        organizationId,
                        ArtyPermissions.Artimation
                            .Script.View,
                        cancellationToken);

                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service.GetAsync(
                        db,
                        organizationId,
                        scriptDefinitionId,
                        testRunId,
                        authority.Actor,
                        cancellationToken));
            });
    }

    private static async Task<IResult> QueueAsync(
        Guid organizationId,
        Guid scriptDefinitionId,
        QueueTestRunRequest request,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        ArtimationScriptTestRunTenantService service,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                var authority =
                    await RequireAuthorityAsync(
                        securityContext,
                        organizationId,
                        ArtyPermissions.Artimation
                            .Script.Test,
                        cancellationToken);

                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var result =
                    await service.QueueAsync(
                        db,
                        new QueueArtimationScriptTestRunCommand(
                            scriptDefinitionId,
                            organizationId,
                            request.ExpectedConcurrencyToken,
                            request.ValidationSnapshotId,
                            request.ConnectionId,
                            request.ConnectionVersionId,
                            request.Parameters
                                .GetRawText(),
                            request.TimeoutSeconds,
                            authority.Actor),
                        cancellationToken);

                return Results.Accepted(
                    $"/api/organizations/{organizationId}/artimation/scripts/{scriptDefinitionId}/test-runs/{result.Id}",
                    result);
            });
    }

    private static async Task<IResult> CancelAsync(
        Guid organizationId,
        Guid scriptDefinitionId,
        Guid testRunId,
        CancelTestRunRequest request,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        ArtimationScriptTestRunTenantService service,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                var authority =
                    await RequireAuthorityAsync(
                        securityContext,
                        organizationId,
                        ArtyPermissions.Artimation
                            .Script.Test,
                        cancellationToken);

                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service.CancelAsync(
                        db,
                        new CancelArtimationScriptTestRunCommand(
                            scriptDefinitionId,
                            organizationId,
                            testRunId,
                            request.ExpectedConcurrencyToken,
                            authority.Actor),
                        cancellationToken));
            });
    }

    private static async Task<ArtimationScriptAuthorityContext>
        RequireAuthorityAsync(
            ICurrentSecurityContext securityContext,
            Guid organizationId,
            string permission,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken);

        return ArtimationScriptAuthority.RequireOwner(
            current,
            organizationId,
            permission);
    }

    private static async Task<IResult> ExecuteAsync(
        Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (ArtimationScriptTestRunException exception)
        {
            return Problem(
                exception.StatusCode,
                exception.Code,
                exception.Message);
        }
        catch (ArtimationValidationException exception)
        {
            return Problem(
                StatusCodes.Status400BadRequest,
                exception.Code,
                exception.Message);
        }
        catch (ArtimationNotFoundException exception)
        {
            return Problem(
                StatusCodes.Status404NotFound,
                "artimation.script.not_found",
                exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            return Problem(
                StatusCodes.Status403Forbidden,
                "artimation.script.forbidden",
                exception.Message);
        }
        catch (ArtimationConcurrencyException exception)
        {
            return Problem(
                StatusCodes.Status409Conflict,
                "artimation.script.concurrency",
                exception.Message);
        }
        catch (ArtimationPolicyException exception)
        {
            return Problem(
                StatusCodes.Status409Conflict,
                exception.Code,
                exception.Message);
        }
        catch (ArtimationScriptProtectionException exception)
        {
            return Problem(
                exception.StatusCode,
                exception.Code,
                exception.Message);
        }
    }

    private static IResult Problem(
        int status,
        string code,
        string message)
    {
        return Results.Problem(
            title:
                code,
            detail:
                message,
            statusCode:
                status);
    }
}