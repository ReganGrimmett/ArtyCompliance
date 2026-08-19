using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services;
using Arty.Application.Artimation;
using Arty.Application.Auditing;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class ArtimationJobEndpoints
{
    public sealed record CreateJobRequest(
        Guid ExecutionBindingId,
        string IdempotencyKey,
        int? MaxAttempts,
        int? RetryBaseDelaySeconds,
        int? TimeoutSeconds);

    public sealed record CancelJobRequest(
        Guid ExpectedConcurrencyToken);

    public static void MapArtimationJobEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/artimation/jobs");

        group.MapGet(
                "",
                async (
                    Guid organizationId,
                    int take,
                    TenantDbContextResolver resolver,
                    ICurrentSecurityContext securityContext,
                    ArtimationJobTenantService service,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            var actor =
                                await RequireActorAsync(
                                    securityContext,
                                    organizationId,
                                    cancellationToken);

                            await using var db =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            return Results.Ok(
                                await service.ListAsync(
                                    db,
                                    organizationId,
                                    actor,
                                    take,
                                    cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions.Artimation.View);

        group.MapGet(
                "/{jobId:guid}",
                async (
                    Guid organizationId,
                    Guid jobId,
                    TenantDbContextResolver resolver,
                    ICurrentSecurityContext securityContext,
                    ArtimationJobTenantService service,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            var actor =
                                await RequireActorAsync(
                                    securityContext,
                                    organizationId,
                                    cancellationToken);

                            await using var db =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            return Results.Ok(
                                await service.GetAsync(
                                    db,
                                    organizationId,
                                    jobId,
                                    actor,
                                    cancellationToken));
                        }))
            .RequirePermission(
                ArtyPermissions.Artimation.View);

        group.MapPost(
                "",
                async (
                    Guid organizationId,
                    CreateJobRequest request,
                    TenantDbContextResolver resolver,
                    ICurrentSecurityContext securityContext,
                    ISecurityAuditWriter auditWriter,
                    ArtimationJobTenantService service,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            var current =
                                await RequireCurrentAsync(
                                    securityContext,
                                    organizationId,
                                    cancellationToken);

                            var actor =
                                ToActor(current);

                            await using var db =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            var created =
                                await service.CreateAsync(
                                    db,
                                    organizationId,
                                    new CreateArtimationJobCommand(
                                        request.ExecutionBindingId,
                                        request.IdempotencyKey,
                                        request.MaxAttempts,
                                        request.RetryBaseDelaySeconds,
                                        request.TimeoutSeconds,
                                        actor),
                                    cancellationToken);

                            await auditWriter.WriteAsync(
                                new SecurityAuditWriteRequest(
                                    SecurityAuditEventTypes
                                        .ArtimationJobQueued,
                                    SecurityAuditOutcomes
                                        .Succeeded,
                                    UserId:
                                        current.UserId
                                            .ToString(),
                                    TargetOrganizationId:
                                        current
                                            .TargetOrganizationId,
                                    ActorOrganizationId:
                                        current
                                            .ActorOrganizationId,
                                    AccessPath:
                                        current.AccessPath
                                            .ToString(),
                                    Designation:
                                        current.Designation?
                                            .ToString(),
                                    AccessGrantId:
                                        current.AccessGrantId,
                                    Permission:
                                        ArtyPermissions
                                            .Artimation.Execute,
                                    Reason:
                                        $"JobId={created.Id};ExecutionId={created.ExecutionId}"),
                                cancellationToken);

                            return Results.Ok(created);
                        }))
            .RequirePermission(
                ArtyPermissions.Artimation.Execute);

        group.MapPost(
                "/{jobId:guid}/cancel",
                async (
                    Guid organizationId,
                    Guid jobId,
                    CancelJobRequest request,
                    TenantDbContextResolver resolver,
                    ICurrentSecurityContext securityContext,
                    ISecurityAuditWriter auditWriter,
                    ArtimationJobTenantService service,
                    CancellationToken cancellationToken) =>
                    await ExecuteAsync(
                        async () =>
                        {
                            var current =
                                await RequireCurrentAsync(
                                    securityContext,
                                    organizationId,
                                    cancellationToken);

                            var actor =
                                ToActor(current);

                            await using var db =
                                await resolver.CreateAsync(
                                    organizationId,
                                    cancellationToken);

                            var result =
                                await service.CancelAsync(
                                    db,
                                    organizationId,
                                    new CancelArtimationJobCommand(
                                        jobId,
                                        request
                                            .ExpectedConcurrencyToken,
                                        actor),
                                    cancellationToken);

                            await auditWriter.WriteAsync(
                                new SecurityAuditWriteRequest(
                                    SecurityAuditEventTypes
                                        .ArtimationJobCancellationRequested,
                                    SecurityAuditOutcomes
                                        .Succeeded,
                                    UserId:
                                        current.UserId
                                            .ToString(),
                                    TargetOrganizationId:
                                        current
                                            .TargetOrganizationId,
                                    ActorOrganizationId:
                                        current
                                            .ActorOrganizationId,
                                    AccessPath:
                                        current.AccessPath
                                            .ToString(),
                                    Designation:
                                        current.Designation?
                                            .ToString(),
                                    AccessGrantId:
                                        current.AccessGrantId,
                                    Permission:
                                        ArtyPermissions
                                            .Artimation.Cancel,
                                    Reason:
                                        $"JobId={result.Id};State={result.State}"),
                                cancellationToken);

                            return Results.Ok(result);
                        }))
            .RequirePermission(
                ArtyPermissions.Artimation.Cancel);
    }

    private static async Task<ArtimationActorContext>
        RequireActorAsync(
            ICurrentSecurityContext securityContext,
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var current =
            await RequireCurrentAsync(
                securityContext,
                organizationId,
                cancellationToken);

        return ToActor(current);
    }

    private static async Task<ActiveSecurityContext>
        RequireCurrentAsync(
            ICurrentSecurityContext securityContext,
            Guid organizationId,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken);

        if (
            current is null ||
            current.TargetOrganizationId !=
                organizationId)
        {
            throw new UnauthorizedAccessException(
                "Access to the requested organization is forbidden.");
        }

        return current;
    }

    private static ArtimationActorContext ToActor(
        ActiveSecurityContext current)
    {
        return new ArtimationActorContext(
            current.UserId,
            current.ActorOrganizationId ??
                Guid.Empty,
            current.TargetOrganizationId,
            current.AccessPath.ToString(),
            current.Designation?.ToString(),
            current.AccessGrantId);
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
            ArtimationJobTenantException
                exception)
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
            ArtimationValidationException
                exception)
        {
            return Results.Problem(
                title:
                    exception.Code,
                detail:
                    exception.Message,
                statusCode:
                    StatusCodes.Status400BadRequest);
        }
        catch (UnauthorizedAccessException exception)
        {
            return Results.Problem(
                detail:
                    exception.Message,
                statusCode:
                    StatusCodes.Status403Forbidden);
        }
    }
}