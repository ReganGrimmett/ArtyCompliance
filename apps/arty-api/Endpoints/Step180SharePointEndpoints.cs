using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Data.Tenant.Integrations.SharePoint;
using Arty.Api.Services;
using Arty.Api.Services.Integrations.SharePoint;
using Arty.Application.Artimation;
using Arty.Application.Integrations.SharePoint;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class Step180SharePointEndpoints
{
    private const string Prefix =
        "/api/organizations/{organizationId:guid}/integrations/sharepoint/connections/{connectionId:guid}/versions/{connectionVersionId:guid}";

    public static void MapStep180SharePointEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                Prefix);

        group.MapGet(
                "/profile",
                GetProfileAsync)
            .RequirePermission(
                ArtyPermissions.Integration.View);

        group.MapGet(
                "/items/{itemId}",
                GetItemAsync)
            .RequirePermission(
                ArtyPermissions.Integration.View);

        group.MapGet(
                "/items/{itemId}/children",
                ListChildrenAsync)
            .RequirePermission(
                ArtyPermissions.Integration.View);

        group.MapPost(
                "/items/{itemId}/import-document",
                ImportDocumentAsync)
            .RequirePermission(
                ArtyPermissions.Integration.Import)
            .RequirePermission(
                ArtyPermissions.Document.Upload);
    }

    private static async Task<IResult>
        GetProfileAsync(
            Guid organizationId,
            Guid connectionId,
            Guid connectionVersionId,
            TenantDbContextResolver resolver,
            SharePointIntegrationTenantService service,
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
                    await service.GetProfileAsync(
                        db,
                        organizationId,
                        connectionId,
                        connectionVersionId,
                        cancellationToken));
            });
    }

    private static async Task<IResult>
        GetItemAsync(
            Guid organizationId,
            Guid connectionId,
            Guid connectionVersionId,
            string itemId,
            TenantDbContextResolver resolver,
            SharePointIntegrationTenantService service,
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
                    await service.GetItemAsync(
                        db,
                        organizationId,
                        connectionId,
                        connectionVersionId,
                        itemId,
                        cancellationToken));
            });
    }

    private static async Task<IResult>
        ListChildrenAsync(
            Guid organizationId,
            Guid connectionId,
            Guid connectionVersionId,
            string itemId,
            int? take,
            TenantDbContextResolver resolver,
            SharePointIntegrationTenantService service,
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
                    await service.ListChildrenAsync(
                        db,
                        organizationId,
                        connectionId,
                        connectionVersionId,
                        itemId,
                        take ?? 50,
                        cancellationToken));
            });
    }

    private static async Task<IResult>
        ImportDocumentAsync(
            Guid organizationId,
            Guid connectionId,
            Guid connectionVersionId,
            string itemId,
            SharePointManagedDocumentImportRequest
                request,
            TenantDbContextResolver resolver,
            SharePointManagedDocumentImportTenantService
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
                    await service.ImportAsync(
                        db,
                        organizationId,
                        connectionId,
                        connectionVersionId,
                        itemId,
                        request,
                        cancellationToken));
            });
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
            SharePointManagedDocumentImportException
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
            ManagedDocumentRegistryException
                exception)
        {
            return Results.Problem(
                title:
                    "sharepoint.import.document_denied",
                detail:
                    exception.Message,
                statusCode:
                    exception.StatusCode);
        }
        catch (
            SharePointIntegrationRuntimeException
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
            SharePointIntegrationValidationException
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
        catch (
            ArtimationNotFoundException
                exception)
        {
            return Results.Problem(
                title:
                    "sharepoint.connection.not_found",
                detail:
                    exception.Message,
                statusCode:
                    StatusCodes.Status404NotFound);
        }
        catch (
            ArtimationPolicyException
                exception)
        {
            return Results.Problem(
                title:
                    "sharepoint.connection.denied",
                detail:
                    exception.Message,
                statusCode:
                    StatusCodes.Status403Forbidden);
        }
        catch (
            UnauthorizedAccessException
                exception)
        {
            return Results.Problem(
                detail:
                    exception.Message,
                statusCode:
                    StatusCodes.Status403Forbidden);
        }
    }
}