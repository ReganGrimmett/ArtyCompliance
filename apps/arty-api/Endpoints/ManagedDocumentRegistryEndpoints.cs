using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Documents;
using Arty.Api.Services;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class ManagedDocumentRegistryEndpoints
{
    public static void MapManagedDocumentRegistryEndpoints(
        this WebApplication app)
    {
        var registry =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/document-registry");

        registry.MapGet(
            "/definitions",
            async (
                Guid organizationId,
                TenantDbContextResolver resolver,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var definitions =
                    await db.ManagedDocumentDefinitions
                        .AsNoTracking()
                        .OrderBy(x => x.StableKey)
                        .Select(
                            x => new
                            {
                                x.Id,
                                x.StableKey,
                                x.Scope,
                                x.OwnerOrganizationId,
                                x.CurrentPublishedVersionId,
                                x.NextVersionNumber,
                                x.IsSystemBaseline,
                                x.IsArchived,
                                x.ConcurrencyToken
                            })
                        .ToListAsync(
                            cancellationToken);

                return Results.Ok(definitions);
            })
            .RequirePermission(
                ArtyPermissions.Document.View);

        registry.MapPost(
            "/definitions",
            async (
                Guid organizationId,
                CreateManagedDocumentDefinitionRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentRegistryTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service
                            .CreateDefinitionAsync(
                                db,
                                organizationId,
                                request,
                                cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.ManageTemplates);

        registry.MapPost(
            "/definitions/{definitionId:guid}/versions",
            async (
                Guid organizationId,
                Guid definitionId,
                CreateManagedDocumentDefinitionVersionRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentRegistryTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service
                            .CreateDefinitionVersionAsync(
                                db,
                                organizationId,
                                definitionId,
                                request,
                                cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.ManageTemplates);

        registry.MapPost(
            "/definitions/{definitionId:guid}/versions/{versionId:guid}/publish",
            async (
                Guid organizationId,
                Guid definitionId,
                Guid versionId,
                PublishManagedDocumentDefinitionVersionRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentRegistryTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service
                            .PublishDefinitionVersionAsync(
                                db,
                                organizationId,
                                definitionId,
                                versionId,
                                request,
                                cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.ManageTemplates);

        registry.MapGet(
            "/categories",
            async (
                Guid organizationId,
                TenantDbContextResolver resolver,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var categories =
                    await db.ManagedDocumentCategories
                        .AsNoTracking()
                        .Where(x => !x.IsArchived)
                        .OrderBy(x => x.SortOrder)
                        .ThenBy(x => x.Name)
                        .Select(
                            x => new
                            {
                                x.Id,
                                x.StableKey,
                                x.Scope,
                                x.OwnerOrganizationId,
                                x.ParentCategoryId,
                                x.Name,
                                x.SortOrder,
                                x.IsSystemBaseline,
                                x.ConcurrencyToken
                            })
                        .ToListAsync(
                            cancellationToken);

                return Results.Ok(categories);
            })
            .RequirePermission(
                ArtyPermissions.Document.View);

        registry.MapPost(
            "/categories",
            async (
                Guid organizationId,
                CreateManagedDocumentCategoryRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentRegistryTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service
                            .CreateCategoryAsync(
                                db,
                                organizationId,
                                request,
                                cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.ManageTemplates);

        registry.MapGet(
            "/stacks",
            async (
                Guid organizationId,
                TenantDbContextResolver resolver,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var stacks =
                    await db.DocumentationStackTemplates
                        .AsNoTracking()
                        .Where(x => !x.IsArchived)
                        .OrderBy(x => x.StableKey)
                        .Select(
                            x => new
                            {
                                x.Id,
                                x.StableKey,
                                x.Scope,
                                x.OwnerOrganizationId,
                                x.CurrentPublishedVersionId,
                                x.NextVersionNumber,
                                x.ConcurrencyToken
                            })
                        .ToListAsync(
                            cancellationToken);

                return Results.Ok(stacks);
            })
            .RequirePermission(
                ArtyPermissions.Document.View);

        registry.MapPost(
            "/stacks",
            async (
                Guid organizationId,
                CreateDocumentationStackTemplateRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentRegistryTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service
                            .CreateStackTemplateAsync(
                                db,
                                organizationId,
                                request,
                                cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.ManageTemplates);

        registry.MapPost(
            "/stacks/{templateId:guid}/versions",
            async (
                Guid organizationId,
                Guid templateId,
                CreateDocumentationStackTemplateVersionRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentRegistryTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service
                            .CreateStackTemplateVersionAsync(
                                db,
                                organizationId,
                                templateId,
                                request,
                                cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.ManageTemplates);

        registry.MapPost(
            "/stacks/{templateId:guid}/versions/{versionId:guid}/publish",
            async (
                Guid organizationId,
                Guid templateId,
                Guid versionId,
                PublishDocumentationStackTemplateVersionRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentRegistryTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service
                            .PublishStackTemplateVersionAsync(
                                db,
                                organizationId,
                                templateId,
                                versionId,
                                request,
                                cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.ManageTemplates);

        registry.MapPost(
            "/framework-sources",
            async (
                Guid organizationId,
                CreateFrameworkSourceDocumentLinkRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentRegistryTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service
                            .CreateFrameworkSourceLinkAsync(
                                db,
                                organizationId,
                                request,
                                cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.ManageTemplates);

        var documents =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/documents");

        documents.MapGet(
            "",
            async (
                Guid organizationId,
                Guid? assessmentId,
                TenantDbContextResolver resolver,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                var query =
                    db.ManagedDocuments
                        .AsNoTracking()
                        .AsQueryable();

                if (assessmentId.HasValue)
                {
                    query =
                        query.Where(
                            x =>
                                x.AssessmentId ==
                                    assessmentId.Value);
                }

                var result =
                    await query
                        .OrderBy(x => x.SortOrder)
                        .ThenBy(x => x.Title)
                        .Select(
                            x => new
                            {
                                x.Id,
                                x.ManagedDocumentDefinitionVersionId,
                                x.AssessmentId,
                                x.CategoryId,
                                x.Title,
                                x.SortOrder,
                                x.BindingMode,
                                x.SourceManagedDocumentId,
                                x.PinnedSourceDocumentVersionId,
                                x.CarryForwardFromDocumentId,
                                x.CurrentVersionId,
                                x.WorkflowState,
                                x.IsFinalized,
                                x.IsArchived,
                                x.CreatedAtUtc,
                                x.UpdatedAtUtc,
                                x.ConcurrencyToken
                            })
                        .ToListAsync(
                            cancellationToken);

                return Results.Ok(result);
            })
            .RequirePermission(
                ArtyPermissions.Document.View);

        documents.MapPost(
            "",
            async (
                Guid organizationId,
                CreateManagedDocumentRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentRegistryTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service
                            .CreateDocumentAsync(
                                db,
                                organizationId,
                                request,
                                cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.Create);

        documents.MapGet(
            "/{documentId:guid}/versions",
            async (
                Guid organizationId,
                Guid documentId,
                TenantDbContextResolver resolver,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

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

                if (isSystemSecurityPlan)
                {
                    return Results.Problem(
                        statusCode:
                            StatusCodes.Status403Forbidden,
                        title:
                            "Dedicated SSP route required.",
                        detail:
                            "System Security Plan versions must be accessed through the Assessment SSP API.");
                }

                var documentExists =
                    await db.ManagedDocuments
                        .AsNoTracking()
                        .AnyAsync(
                            x => x.Id == documentId,
                            cancellationToken);

                if (!documentExists)
                {
                    return Results.NotFound();
                }

                var versions =
                    await db.ManagedDocumentVersions
                        .AsNoTracking()
                        .Where(
                            x =>
                                x.ManagedDocumentId ==
                                    documentId)
                        .OrderByDescending(
                            x => x.VersionNumber)
                        .Select(
                            x => new
                            {
                                x.Id,
                                x.ManagedDocumentId,
                                x.VersionNumber,
                                x.FileName,
                                x.ContentType,
                                x.FileSizeBytes,
                                x.Sha256Hash,
                                x.SecurityState,
                                x.Notes,
                                x.ScanCompletedAtUtc,
                                x.CreatedAtUtc,
                                x.CreatedByUserId
                            })
                        .ToListAsync(
                            cancellationToken);

                return Results.Ok(versions);
            })
            .RequirePermission(
                ArtyPermissions.Document.View);

        documents.MapPost(
            "/{documentId:guid}/versions",
            async (
                Guid organizationId,
                Guid documentId,
                CreateManagedDocumentVersionRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentRegistryTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service.AddVersionAsync(
                            db,
                            organizationId,
                            documentId,
                            request,
                            cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.Upload);

        documents.MapPost(
            "/{documentId:guid}/versions/{versionId:guid}/security",
            async (
                Guid organizationId,
                Guid documentId,
                Guid versionId,
                SetManagedDocumentSecurityStateRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentRegistryTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service
                            .SetSecurityStateAsync(
                                db,
                                organizationId,
                                documentId,
                                versionId,
                                request,
                                cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.Manage);

        documents.MapPost(
            "/{documentId:guid}/submit",
            async (
                Guid organizationId,
                Guid documentId,
                ManagedDocumentWorkflowRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentRegistryTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service.SubmitAsync(
                            db,
                            organizationId,
                            documentId,
                            request,
                            cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.Manage);

        documents.MapPost(
            "/{documentId:guid}/reject",
            async (
                Guid organizationId,
                Guid documentId,
                ManagedDocumentWorkflowRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentRegistryTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service.RejectAsync(
                            db,
                            organizationId,
                            documentId,
                            request,
                            cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.Review);

        documents.MapPost(
            "/{documentId:guid}/approve",
            async (
                Guid organizationId,
                Guid documentId,
                ManagedDocumentWorkflowRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentRegistryTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service.ApproveAsync(
                            db,
                            organizationId,
                            documentId,
                            request,
                            cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.Approve);

        documents.MapPost(
            "/{documentId:guid}/finalize",
            async (
                Guid organizationId,
                Guid documentId,
                ManagedDocumentWorkflowRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentRegistryTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service.FinalizeAsync(
                            db,
                            organizationId,
                            documentId,
                            request,
                            cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.Finalize);

        documents.MapPost(
            "/{documentId:guid}/archive",
            async (
                Guid organizationId,
                Guid documentId,
                ManagedDocumentArchiveRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentRegistryTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service
                            .SetArchiveStateAsync(
                                db,
                                organizationId,
                                documentId,
                                request,
                                true,
                                cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.Manage);

        documents.MapPost(
            "/{documentId:guid}/restore",
            async (
                Guid organizationId,
                Guid documentId,
                ManagedDocumentArchiveRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentRegistryTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service
                            .SetArchiveStateAsync(
                                db,
                                organizationId,
                                documentId,
                                request,
                                false,
                                cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.Manage);

        documents.MapPost(
            "/{documentId:guid}/mappings",
            async (
                Guid organizationId,
                Guid documentId,
                CreateManagedDocumentMappingRequest request,
                TenantDbContextResolver resolver,
                ManagedDocumentRegistryTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service.CreateMappingAsync(
                            db,
                            organizationId,
                            documentId,
                            request,
                            cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.Manage);

        documents.MapGet(
            "/{documentId:guid}/versions/{versionId:guid}/export",
            async (
                Guid organizationId,
                Guid documentId,
                Guid versionId,
                TenantDbContextResolver resolver,
                ManagedDocumentRegistryTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service
                            .GetExportDescriptorAsync(
                                db,
                                organizationId,
                                documentId,
                                versionId,
                                cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.Export);

        app.MapGet(
            "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/framework-source/{sourceRole}",
            async (
                Guid organizationId,
                Guid assessmentId,
                string sourceRole,
                Guid? frameworkNodeId,
                TenantDbContextResolver resolver,
                ManagedDocumentRegistryTenantService service,
                CancellationToken cancellationToken) =>
            {
                await using var db =
                    await resolver.CreateAsync(
                        organizationId,
                        cancellationToken);

                return await ExecuteAsync(
                    async () =>
                        await service
                            .ResolveFrameworkSourceAsync(
                                db,
                                organizationId,
                                assessmentId,
                                sourceRole,
                                frameworkNodeId,
                                cancellationToken));
            })
            .RequirePermission(
                ArtyPermissions.Document.View);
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
                    "Managed document registry request failed.",
                detail:
                    exception.Message);
        }
    }
}