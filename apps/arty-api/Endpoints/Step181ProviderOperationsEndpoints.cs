using Arty.Api.Authorization;
using Arty.Api.Services.Authority;
using Arty.Application.ProviderOperations;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class Step181ProviderOperationsEndpoints
{
    private const string Prefix =
        "/api/provider-operations/organizations/{organizationId:guid}/authority";

    public static void MapStep181ProviderOperationsEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                Prefix);

        group.MapGet(
                "",
                GetAuthorityAsync)
            .RequirePermission(
                ArtyPermissions.ProviderOperations.View);

        group.MapGet(
                "/transitions",
                ListTransitionsAsync)
            .RequirePermission(
                ArtyPermissions.ProviderOperations.View);

        group.MapPost(
                "/instances",
                RegisterReplicaAsync)
            .RequirePermission(
                ArtyPermissions.ProviderOperations.Manage);

        group.MapPost(
                "/replicas/{replicaInstanceId:guid}/checkpoints",
                ReportCheckpointAsync)
            .RequirePermission(
                ArtyPermissions.Replica.Manage);

        group.MapPost(
                "/transitions",
                BeginTransitionAsync)
            .RequirePermission(
                ArtyPermissions.Authority.Transfer);

        group.MapPost(
                "/transitions/{transitionId:guid}/validate",
                ValidateTransitionAsync)
            .RequirePermission(
                ArtyPermissions.Authority.Transfer);

        group.MapPost(
                "/transitions/{transitionId:guid}/commit",
                CommitTransitionAsync)
            .RequirePermission(
                ArtyPermissions.Authority.Transfer);

        group.MapPost(
                "/transitions/{transitionId:guid}/cancel",
                CancelTransitionAsync)
            .RequirePermission(
                ArtyPermissions.Authority.Transfer);

        group.MapPost(
                "/transitions/{transitionId:guid}/reconcile",
                ReconcileTransitionAsync)
            .RequirePermission(
                ArtyPermissions.Replica.Reconcile);
    }

    private static async Task<IResult>
        GetAuthorityAsync(
            Guid organizationId,
            ProviderOperationsAuthorityService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.GetAuthorityAsync(
                        organizationId,
                        cancellationToken)));
    }

    private static async Task<IResult>
        ListTransitionsAsync(
            Guid organizationId,
            ProviderOperationsAuthorityService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.ListTransitionsAsync(
                        organizationId,
                        cancellationToken)));
    }

    private static async Task<IResult>
        RegisterReplicaAsync(
            Guid organizationId,
            RegisterOrganizationReplicaRequest request,
            ProviderOperationsAuthorityService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.RegisterReplicaAsync(
                        organizationId,
                        request,
                        cancellationToken)));
    }

    private static async Task<IResult>
        ReportCheckpointAsync(
            Guid organizationId,
            Guid replicaInstanceId,
            ReportOrganizationReplicaCheckpointRequest
                request,
            ProviderOperationsAuthorityService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.ReportReplicaCheckpointAsync(
                        organizationId,
                        replicaInstanceId,
                        request,
                        cancellationToken)));
    }

    private static async Task<IResult>
        BeginTransitionAsync(
            Guid organizationId,
            BeginOrganizationAuthorityTransitionRequest
                request,
            ProviderOperationsAuthorityService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.BeginTransitionAsync(
                        organizationId,
                        request,
                        cancellationToken)));
    }

    private static async Task<IResult>
        ValidateTransitionAsync(
            Guid organizationId,
            Guid transitionId,
            OrganizationAuthorityTransitionCommandRequest
                request,
            ProviderOperationsAuthorityService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.ValidateTransitionAsync(
                        organizationId,
                        transitionId,
                        request,
                        cancellationToken)));
    }

    private static async Task<IResult>
        CommitTransitionAsync(
            Guid organizationId,
            Guid transitionId,
            OrganizationAuthorityTransitionCommandRequest
                request,
            ProviderOperationsAuthorityService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.CommitTransitionAsync(
                        organizationId,
                        transitionId,
                        request,
                        cancellationToken)));
    }

    private static async Task<IResult>
        CancelTransitionAsync(
            Guid organizationId,
            Guid transitionId,
            OrganizationAuthorityTransitionCommandRequest
                request,
            ProviderOperationsAuthorityService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.CancelTransitionAsync(
                        organizationId,
                        transitionId,
                        request,
                        cancellationToken)));
    }

    private static async Task<IResult>
        ReconcileTransitionAsync(
            Guid organizationId,
            Guid transitionId,
            ReconcileOrganizationAuthorityTransitionRequest
                request,
            ProviderOperationsAuthorityService service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.ReconcileTransitionAsync(
                        organizationId,
                        transitionId,
                        request,
                        cancellationToken)));
    }

    private static async Task<IResult>
        ExecuteAsync(
            Func<Task<IResult>> operation)
    {
        try
        {
            return await operation();
        }
        catch (
            ProviderOperationsException exception)
        {
            return Results.Problem(
                title:
                    exception.Code,
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
        catch (
            OrganizationDataAuthorityUnavailableException
                exception)
        {
            return Results.Problem(
                title:
                    exception.Code,
                detail:
                    exception.Message,
                statusCode:
                    StatusCodes.Status409Conflict);
        }
        catch (
            ArgumentException exception)
        {
            return Results.Problem(
                detail:
                    exception.Message,
                statusCode:
                    StatusCodes.Status400BadRequest);
        }
        catch (
            OverflowException)
        {
            return Results.Problem(
                detail:
                    "Authority epoch cannot advance further.",
                statusCode:
                    StatusCodes.Status409Conflict);
        }
    }
}