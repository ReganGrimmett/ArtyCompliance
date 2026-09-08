using Arty.Api.Data.Tenant.RichText;
using Arty.Api.Services;

namespace Arty.Api.Endpoints;

public static class
    GovernedRichTextEditLeaseEndpoints
{
    public static void
        MapGovernedRichTextEditLeaseEndpoints(
            this WebApplication app)
    {
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/rich-text/edit-leases/{resourceType}/{resourceId:guid}")
                .RequireAuthorization();

        group.MapGet(
            "",
            GetAsync);

        group.MapPost(
            "/acquire",
            AcquireAsync);

        group.MapPost(
            "/heartbeat",
            HeartbeatAsync);

        group.MapPost(
            "/release",
            ReleaseAsync);
    }

    private static async Task<IResult>
        GetAsync(
            Guid organizationId,
            string resourceType,
            Guid resourceId,
            Guid? assessmentId,
            string clientInstanceId,
            TenantDbContextResolver resolver,
            GovernedRichTextEditLeaseTenantService
                service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var lease =
                    await service.GetAsync(
                        db,
                        organizationId,
                        resourceType,
                        resourceId,
                        assessmentId,
                        clientInstanceId,
                        cancellationToken);

                return Results.Ok(
                    lease);
            });
    }

    private static async Task<IResult>
        AcquireAsync(
            Guid organizationId,
            string resourceType,
            Guid resourceId,
            AcquireGovernedRichTextEditLeaseRequest
                request,
            TenantDbContextResolver resolver,
            GovernedRichTextEditLeaseTenantService
                service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service.AcquireAsync(
                        db,
                        organizationId,
                        resourceType,
                        resourceId,
                        request,
                        cancellationToken));
            });
    }

    private static async Task<IResult>
        HeartbeatAsync(
            Guid organizationId,
            string resourceType,
            Guid resourceId,
            GovernedRichTextEditLeaseHeartbeatRequest
                request,
            TenantDbContextResolver resolver,
            GovernedRichTextEditLeaseTenantService
                service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service.HeartbeatAsync(
                        db,
                        organizationId,
                        resourceType,
                        resourceId,
                        request,
                        cancellationToken));
            });
    }

    private static async Task<IResult>
        ReleaseAsync(
            Guid organizationId,
            string resourceType,
            Guid resourceId,
            ReleaseGovernedRichTextEditLeaseRequest
                request,
            TenantDbContextResolver resolver,
            GovernedRichTextEditLeaseTenantService
                service,
            CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            async () =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return Results.Ok(
                    await service.ReleaseAsync(
                        db,
                        organizationId,
                        resourceType,
                        resourceId,
                        request,
                        cancellationToken));
            });
    }

    private static async Task<IResult>
        ExecuteAsync(
            Func<Task<IResult>> action)
    {
        try
        {
            return await action();
        }
        catch (
            GovernedRichTextEditLeaseTenantException
                exception)
        {
            return Results.Json(
                new
                {
                    error =
                        exception.Message,

                    code =
                        exception.Code,

                    lease =
                        exception.Lease
                },
                statusCode:
                    exception.StatusCode);
        }
    }
}
