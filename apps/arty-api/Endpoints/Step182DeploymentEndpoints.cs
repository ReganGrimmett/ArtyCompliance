using Arty.Api.Authorization;
using Arty.Api.Services.Deployment;
using Arty.Application.Deployment;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class Step182DeploymentEndpoints
{
    public static void MapStep182DeploymentEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/deployment");

        group.MapGet(
                "/profile",
                GetProfile)
            .RequirePermission(
                ArtyPermissions.Deployment.View);

        group.MapGet(
                "/storage-bindings",
                ListBindingsAsync)
            .RequirePermission(
                ArtyPermissions.Deployment.View);

        group.MapPost(
                "/storage-bindings",
                RegisterBindingAsync)
            .RequirePermission(
                ArtyPermissions.Storage.Manage);

        group.MapPost(
                "/storage-bindings/{bindingId:guid}/validate",
                ValidateBindingAsync)
            .RequirePermission(
                ArtyPermissions.Storage.Manage);

        group.MapPost(
                "/storage-bindings/{bindingId:guid}/disable",
                DisableBindingAsync)
            .RequirePermission(
                ArtyPermissions.Storage.Manage);
    }

    private static IResult GetProfile(
        Guid organizationId,
        DeploymentRuntimeProfile profile)
    {
        _ =
            organizationId;

        return Results.Ok(
            profile.Summary());
    }

    private static async Task<IResult>
        ListBindingsAsync(
            Guid organizationId,
            OrganizationStorageBindingService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.ListAsync(
                        organizationId,
                        cancellationToken)));
    }

    private static async Task<IResult>
        RegisterBindingAsync(
            Guid organizationId,
            RegisterOrganizationStorageBindingRequest
                request,
            OrganizationStorageBindingService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.RegisterAsync(
                        organizationId,
                        request,
                        cancellationToken)));
    }

    private static async Task<IResult>
        ValidateBindingAsync(
            Guid organizationId,
            Guid bindingId,
            ValidateOrganizationStorageBindingRequest
                request,
            OrganizationStorageBindingService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.ValidateAsync(
                        organizationId,
                        bindingId,
                        request,
                        cancellationToken)));
    }

    private static async Task<IResult>
        DisableBindingAsync(
            Guid organizationId,
            Guid bindingId,
            DisableOrganizationStorageBindingRequest
                request,
            OrganizationStorageBindingService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.DisableAsync(
                        organizationId,
                        bindingId,
                        request,
                        cancellationToken)));
    }

    private static async Task<IResult> ExecuteAsync(
        Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (
            OrganizationStorageBindingException exception)
        {
            return Results.Problem(
                title:
                    exception.Code,
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
        catch (ArgumentException exception)
        {
            return Results.Problem(
                detail:
                    exception.Message,
                statusCode:
                    StatusCodes.Status400BadRequest);
        }
    }
}