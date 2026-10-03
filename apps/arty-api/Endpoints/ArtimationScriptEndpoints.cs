using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class ArtimationScriptEndpoints
{
    public sealed record CreateScriptRequest(
        string Key,
        string SourceType);

    public sealed record SaveDraftRequest(
        Guid ExpectedConcurrencyToken,
        ArtimationScriptDraft Draft);

    public sealed record ConcurrencyRequest(
        Guid ExpectedConcurrencyToken);

    public sealed record PublishRequest(
        Guid ExpectedConcurrencyToken,
        Guid ValidationSnapshotId,
        Guid TestSnapshotId);

    public static void MapArtimationScriptEndpoints(
        this WebApplication app)
    {
        // STEP241EB2_CANONICAL_SCRIPT_TARGET_BOUNDARY
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/artimation/scripts")
                .EnforceTargetOrganizationBoundary();

        group.MapGet("", ListAsync)
            .RequirePermission(
                ArtyPermissions.Artimation.Script.View);

        group.MapGet(
                "/{scriptDefinitionId:guid}",
                GetAsync)
            .RequirePermission(
                ArtyPermissions.Artimation.Script.View);

        group.MapGet(
                "/{scriptDefinitionId:guid}/draft",
                GetDraftAsync)
            .RequirePermission(
                ArtyPermissions.Artimation.Script.View);

        group.MapGet(
                "/{scriptDefinitionId:guid}/versions",
                ListVersionsAsync)
            .RequirePermission(
                ArtyPermissions.Artimation.Script.View);

        group.MapGet(
                "/{scriptDefinitionId:guid}/versions/{scriptVersionId:guid}/source",
                GetVersionSourceAsync)
            .RequirePermission(
                ArtyPermissions.Artimation.Script.View);

        group.MapPost("", CreateAsync)
            .RequirePermission(
                ArtyPermissions.Artimation.Script.Create);

        group.MapPut(
                "/{scriptDefinitionId:guid}/draft",
                SaveDraftAsync)
            .RequirePermission(
                ArtyPermissions.Artimation.Script.Edit);

        group.MapPost(
                "/{scriptDefinitionId:guid}/validate",
                ValidateAsync)
            .RequirePermission(
                ArtyPermissions.Artimation.Script.Validate);

        group.MapPost(
                "/{scriptDefinitionId:guid}/publish",
                PublishAsync)
            .RequirePermission(
                ArtyPermissions.Artimation.Script.Publish);

        group.MapPost(
                "/{scriptDefinitionId:guid}/retire",
                RetireAsync)
            .RequirePermission(
                ArtyPermissions.Artimation.Script.Retire);
    }

    private static async Task<IResult> ListAsync(
        Guid organizationId,
        int? take,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        IArtimationScriptContentProtector protector,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                var authority =
                    await RequireAuthorityAsync(
                        securityContext,
                        organizationId,
                        ArtyPermissions.Artimation.Script.View,
                        cancellationToken);

                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var service =
                    new ArtimationScriptTenantService(
                        db,
                        protector);

                return Results.Ok(
                    await service.ListAsync(
                        organizationId,
                        authority.Actor,
                        take ?? 100,
                        cancellationToken));
            });
    }

    private static async Task<IResult> GetAsync(
        Guid organizationId,
        Guid scriptDefinitionId,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        IArtimationScriptContentProtector protector,
        CancellationToken cancellationToken)
    {
        return await WithServiceAsync(
            organizationId,
            ArtyPermissions.Artimation.Script.View,
            resolver,
            securityContext,
            protector,
            cancellationToken,
            (service, actor) =>
                service.GetAsync(
                    scriptDefinitionId,
                    actor,
                    cancellationToken));
    }

    private static async Task<IResult> GetDraftAsync(
        Guid organizationId,
        Guid scriptDefinitionId,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        IArtimationScriptContentProtector protector,
        CancellationToken cancellationToken)
    {
        return await WithServiceAsync(
            organizationId,
            ArtyPermissions.Artimation.Script.View,
            resolver,
            securityContext,
            protector,
            cancellationToken,
            (service, actor) =>
                service.GetDraftAsync(
                    scriptDefinitionId,
                    actor,
                    cancellationToken));
    }

    private static async Task<IResult> ListVersionsAsync(
        Guid organizationId,
        Guid scriptDefinitionId,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        IArtimationScriptContentProtector protector,
        CancellationToken cancellationToken)
    {
        return await WithServiceAsync(
            organizationId,
            ArtyPermissions.Artimation.Script.View,
            resolver,
            securityContext,
            protector,
            cancellationToken,
            (service, actor) =>
                service.ListVersionsAsync(
                    scriptDefinitionId,
                    actor,
                    cancellationToken));
    }

    private static async Task<IResult> GetVersionSourceAsync(
        Guid organizationId,
        Guid scriptDefinitionId,
        Guid scriptVersionId,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        IArtimationScriptContentProtector protector,
        CancellationToken cancellationToken)
    {
        return await WithServiceAsync(
            organizationId,
            ArtyPermissions.Artimation.Script.View,
            resolver,
            securityContext,
            protector,
            cancellationToken,
            (service, actor) =>
                service.GetPublishedSourceAsync(
                    scriptDefinitionId,
                    scriptVersionId,
                    actor,
                    cancellationToken));
    }

    private static async Task<IResult> CreateAsync(
        Guid organizationId,
        CreateScriptRequest request,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        IArtimationScriptContentProtector protector,
        CancellationToken cancellationToken)
    {
        return await WithServiceAsync(
            organizationId,
            ArtyPermissions.Artimation.Script.Create,
            resolver,
            securityContext,
            protector,
            cancellationToken,
            (service, actor) =>
                service.CreateAsync(
                    new CreateArtimationScriptCommand(
                        request.Key,
                        request.SourceType,
                        organizationId,
                        actor),
                    cancellationToken));
    }

    private static async Task<IResult> SaveDraftAsync(
        Guid organizationId,
        Guid scriptDefinitionId,
        SaveDraftRequest request,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        IArtimationScriptContentProtector protector,
        CancellationToken cancellationToken)
    {
        return await WithServiceAsync(
            organizationId,
            ArtyPermissions.Artimation.Script.Edit,
            resolver,
            securityContext,
            protector,
            cancellationToken,
            (service, actor) =>
                service.SaveDraftAsync(
                    new SaveArtimationScriptDraftCommand(
                        scriptDefinitionId,
                        request.ExpectedConcurrencyToken,
                        request.Draft,
                        actor),
                    cancellationToken));
    }

    private static async Task<IResult> ValidateAsync(
        Guid organizationId,
        Guid scriptDefinitionId,
        ConcurrencyRequest request,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        IArtimationScriptContentProtector protector,
        CancellationToken cancellationToken)
    {
        return await WithServiceAsync(
            organizationId,
            ArtyPermissions.Artimation.Script.Validate,
            resolver,
            securityContext,
            protector,
            cancellationToken,
            (service, actor) =>
                service.ValidateDraftAsync(
                    new ValidateArtimationScriptDraftCommand(
                        scriptDefinitionId,
                        request.ExpectedConcurrencyToken,
                        actor),
                    cancellationToken));
    }

    private static async Task<IResult> PublishAsync(
        Guid organizationId,
        Guid scriptDefinitionId,
        PublishRequest request,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        IArtimationScriptContentProtector protector,
        CancellationToken cancellationToken)
    {
        return await WithServiceAsync(
            organizationId,
            ArtyPermissions.Artimation.Script.Publish,
            resolver,
            securityContext,
            protector,
            cancellationToken,
            (service, actor) =>
                service.PublishAsync(
                    new PublishArtimationScriptCommand(
                        scriptDefinitionId,
                        request.ExpectedConcurrencyToken,
                        request.ValidationSnapshotId,
                        request.TestSnapshotId,
                        actor),
                    cancellationToken));
    }

    private static async Task<IResult> RetireAsync(
        Guid organizationId,
        Guid scriptDefinitionId,
        ConcurrencyRequest request,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        IArtimationScriptContentProtector protector,
        CancellationToken cancellationToken)
    {
        return await WithServiceAsync(
            organizationId,
            ArtyPermissions.Artimation.Script.Retire,
            resolver,
            securityContext,
            protector,
            cancellationToken,
            (service, actor) =>
                service.RetireAsync(
                    new RetireArtimationScriptCommand(
                        scriptDefinitionId,
                        request.ExpectedConcurrencyToken,
                        actor),
                    cancellationToken));
    }

    private static async Task<IResult> WithServiceAsync<T>(
        Guid organizationId,
        string permission,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        IArtimationScriptContentProtector protector,
        CancellationToken cancellationToken,
        Func<
            ArtimationScriptTenantService,
            ArtimationActorContext,
            Task<T>> operation)
    {
        return await ExecuteAsync(
            async () =>
            {
                var authority =
                    await RequireAuthorityAsync(
                        securityContext,
                        organizationId,
                        permission,
                        cancellationToken);

                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var service =
                    new ArtimationScriptTenantService(
                        db,
                        protector);

                return Results.Ok(
                    await operation(
                        service,
                        authority.Actor));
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
        catch (ArtimationValidationException exception)
        {
            return Problem(
                StatusCodes.Status400BadRequest,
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
    }

    private static IResult Problem(
        int status,
        string code,
        string message)
    {
        return Results.Problem(
            title: code,
            detail: message,
            statusCode: status);
    }
}