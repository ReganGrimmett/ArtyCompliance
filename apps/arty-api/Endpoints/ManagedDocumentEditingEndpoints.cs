using Arty.Api.Authorization;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Services;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class ManagedDocumentEditingEndpoints
{
    public static void MapManagedDocumentEditingEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/documents/{documentId:guid}/editing");

        group.MapGet(
            "",
            async (
                Guid organizationId,
                Guid documentId,
                TenantDbContextResolver resolver,
                ManagedDocumentEditingTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var blocked =
                    await RejectSystemSecurityPlanRouteAsync(
                        db,
                        documentId,
                        cancellationToken);

                if (blocked is not null)
                {
                    return blocked;
                }

                return await ExecuteAsync(
                    async () =>
                        await service.GetStateAsync(
                            db,
                            organizationId,
                            documentId,
                            cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.View);

        group.MapPost(
            "/lease",
            async (
                Guid organizationId,
                Guid documentId,
                AcquireManagedDocumentEditLeaseRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentEditingTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var blocked =
                    await RejectSystemSecurityPlanRouteAsync(
                        db,
                        documentId,
                        cancellationToken);

                if (blocked is not null)
                {
                    return blocked;
                }

                return await ExecuteAsync(
                    async () =>
                        await service.AcquireLeaseAsync(
                            db,
                            organizationId,
                            documentId,
                            request,
                            cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.Manage);

        group.MapPost(
            "/heartbeat",
            async (
                Guid organizationId,
                Guid documentId,
                ManagedDocumentEditHeartbeatRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentEditingTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var blocked =
                    await RejectSystemSecurityPlanRouteAsync(
                        db,
                        documentId,
                        cancellationToken);

                if (blocked is not null)
                {
                    return blocked;
                }

                return await ExecuteAsync(
                    async () =>
                        await service.HeartbeatAsync(
                            db,
                            organizationId,
                            documentId,
                            request,
                            cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.Manage);

        group.MapPost(
            "/autosave",
            async (
                Guid organizationId,
                Guid documentId,
                ManagedDocumentAutosaveRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentEditingTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var blocked =
                    await RejectSystemSecurityPlanRouteAsync(
                        db,
                        documentId,
                        cancellationToken);

                if (blocked is not null)
                {
                    return blocked;
                }

                return await ExecuteAsync(
                    async () =>
                        await service.AutosaveAsync(
                            db,
                            organizationId,
                            documentId,
                            request,
                            cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.Manage);

        group.MapPost(
            "/release",
            async (
                Guid organizationId,
                Guid documentId,
                ReleaseManagedDocumentEditLeaseRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentEditingTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var blocked =
                    await RejectSystemSecurityPlanRouteAsync(
                        db,
                        documentId,
                        cancellationToken);

                if (blocked is not null)
                {
                    return blocked;
                }

                return await ExecuteAsync(
                    async () =>
                        await service.ReleaseLeaseAsync(
                            db,
                            organizationId,
                            documentId,
                            request,
                            cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.Manage);

        group.MapGet(
            "/revisions",
            async (
                Guid organizationId,
                Guid documentId,
                int? take,
                TenantDbContextResolver resolver,
                ManagedDocumentEditingTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var blocked =
                    await RejectSystemSecurityPlanRouteAsync(
                        db,
                        documentId,
                        cancellationToken);

                if (blocked is not null)
                {
                    return blocked;
                }

                return await ExecuteAsync(
                    async () =>
                        await service.ListRevisionsAsync(
                            db,
                            organizationId,
                            documentId,
                            take ?? 50,
                            cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.View);

        group.MapGet(
            "/revisions/{revisionId:guid}",
            async (
                Guid organizationId,
                Guid documentId,
                Guid revisionId,
                TenantDbContextResolver resolver,
                ManagedDocumentEditingTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var blocked =
                    await RejectSystemSecurityPlanRouteAsync(
                        db,
                        documentId,
                        cancellationToken);

                if (blocked is not null)
                {
                    return blocked;
                }

                return await ExecuteAsync(
                    async () =>
                        await service.GetRevisionAsync(
                            db,
                            organizationId,
                            documentId,
                            revisionId,
                            cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.View);
    }

    private static async Task<IResult?>
        RejectSystemSecurityPlanRouteAsync(
            TenantDbContext db,
            Guid documentId,
            CancellationToken cancellationToken)
    {
        var isSystemSecurityPlan =
            await (
                from document in
                    db.ManagedDocuments
                        .AsNoTracking()
                join definitionVersion in
                    db.ManagedDocumentDefinitionVersions
                        .AsNoTracking()
                    on document
                        .ManagedDocumentDefinitionVersionId
                    equals definitionVersion.Id
                where
                    document.Id == documentId &&
                    definitionVersion.DocumentTypeKey ==
                        ManagedDocumentTypes
                            .SystemSecurityPlan
                select document.Id)
                .AnyAsync(
                    cancellationToken);

        if (!isSystemSecurityPlan)
        {
            return null;
        }

        return Results.Problem(
            statusCode:
                StatusCodes.Status403Forbidden,
            title:
                "Dedicated SSP route required.",
            detail:
                "System Security Plan content must be accessed through the Assessment SSP API so SSP-specific authorization and generated-content protections are enforced.");
    }

    private static async Task<IResult>
        ExecuteAsync(
            Func<Task<object>> action)
    {
        try
        {
            var result =
                await action();

            return Results.Ok(result);
        }
        catch (
            ManagedDocumentRegistryException exception)
        {
            return Results.Problem(
                statusCode:
                    exception.StatusCode,
                title:
                    "Managed document editing request failed.",
                detail:
                    exception.Message);
        }
    }
}