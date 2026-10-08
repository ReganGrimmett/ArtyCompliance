using Arty.Api.Data.Tenant.RichText;
using Arty.Api.Authorization;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Services;
using Arty.Application.Security;

using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class OrganizationArtifactLibraryEndpoints
{
    public static void MapOrganizationArtifactLibraryEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/artifacts/library")
                .EnforceTargetOrganizationBoundary();

        group.MapGet(
                "",
                ListAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        group.MapPost(
                "",
                CreateAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        group.MapGet(
                "/{artifactId:guid}",
                GetAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);

        group.MapPut(
                "/{artifactId:guid}",
                UpdateAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        group.MapPost(
                "/{artifactId:guid}/archive",
                ArchiveAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        group.MapPost(
                "/{artifactId:guid}/restore",
                RestoreAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        group.MapPost(
                "/{artifactId:guid}/delete",
                DeleteAsync)
            .RequirePermission(
                ArtyPermissions.Artifact
                    .GovernanceManage);

        group.MapPost(
                "/{artifactId:guid}/restore-deleted",
                RestoreDeletedAsync)
            .RequirePermission(
                ArtyPermissions.Artifact
                    .GovernanceManage);

        group.MapPost(
                "/{artifactId:guid}/duplicate",
                DuplicateAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        group.MapPut(
                "/{artifactId:guid}/applicability",
                ReplaceApplicabilityAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

                group.MapPost(
                "/{artifactId:guid}/objective-mappings",
                AddObjectiveMappingsAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        group.MapPut(
                "/{artifactId:guid}/objective-mappings/{mappingId:guid}/rationale",
                UpdateObjectiveMappingRationaleAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);

        group.MapPost(
                "/{artifactId:guid}/objective-mappings/{mappingId:guid}/remove",
                RemoveObjectiveMappingAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);
group.MapPost(
                "/{artifactId:guid}/assessments/{assessmentId:guid}/link",
                LinkToAssessmentAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.Upload);
    }

    private static async Task<IResult> ListAsync(
        Guid organizationId,
        string? search,
        bool? includeArchived,
        bool? includeDeleted,
        bool? deletedOnly,
        int? page,
        int? pageSize,
        string? status,
        string? artifactType,
        string? framework,
        string? collectionMethod,
        string? assessmentUsage,
        int? updatedWithinDays,
        string? sourceType,
        string? sortField,
        string? sortDirection,
        string[]? applicability,
        Guid? applicableAssessmentId,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
                applicableAssessmentId,
                allowAssessmentScope:
                    applicableAssessmentId.HasValue,
                securityContext,
                cancellationToken);

        if (actor.Actor is null)
        {
            return actor.Failure!;
        }

        /*
         * Tombstones are a governance-only filtered view of
         * the same Artifact domain. They are never exposed by
         * ordinary artifact.view access.
         */
        if (
            includeDeleted == true ||
            deletedOnly == true
        )
        {
            var current =
                await securityContext.GetCurrentAsync(
                    cancellationToken);

            if (current is null)
            {
                return Results.Unauthorized();
            }

            if (
                !current.HasPermission(
                    ArtyPermissions.Artifact
                        .GovernanceManage)
            )
            {
                return Results.Forbid();
            }
        }

        if (applicableAssessmentId.HasValue)
        {
            var current = await securityContext.GetCurrentAsync(cancellationToken);
            if (current is null || !current.HasPermission(ArtyPermissions.Assessment.View)) return Results.Forbid();
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.ListAsync(
                        new OrganizationArtifactLibraryQuery(
                            organizationId,
                            search,
                            includeArchived ??
                                false,
                            page ?? 1,
                            pageSize ?? 50,
                            status,
                            artifactType,
                            framework,
                            collectionMethod,
                            assessmentUsage,
                            updatedWithinDays,
                            sourceType,
                            sortField,
                            sortDirection,
                            applicability,
                            includeDeleted ??
                                false,
                            deletedOnly ??
                                false, applicableAssessmentId),
                        cancellationToken)));
    }

    private static async Task<IResult> GetAsync(
        Guid organizationId,
        Guid artifactId,
        ArtyDbContext controlDb,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
                null,
                allowAssessmentScope:
                    false,
                securityContext,
                cancellationToken);

        if (actor.Actor is null)
        {
            return actor.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactTenantService(
                db);

        return await ExecuteAsync(
            async () =>
            {
                var result =
                    await service.GetAsync(
                        organizationId,
                        artifactId,
                        cancellationToken);

                if (result is null)
                {
                    return Results.NotFound();
                }

                var enriched =
                    await EnrichAssessmentUsageDisplayNamesAsync(
                        result,
                        controlDb,
                        cancellationToken);

                return Results.Ok(
                    enriched);
            });
    }

    private static async Task<OrganizationArtifactDetailResult>
        EnrichAssessmentUsageDisplayNamesAsync(
            OrganizationArtifactDetailResult detail,
            ArtyDbContext controlDb,
            CancellationToken cancellationToken)
    {
        var assignedUserIds =
            detail.AssessmentUses
                .SelectMany(
                    usage =>
                        usage.PrimaryResources ??
                        Array.Empty<
                            OrganizationArtifactAssessmentPrimaryResourceResult>())
                .Select(
                    resource =>
                        resource
                            .AssignedUserId
                            .ToString())
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

        if (assignedUserIds.Length == 0)
        {
            return detail;
        }

        var userRows =
            await controlDb.Users
                .AsNoTracking()
                .Where(
                    user =>
                        user.IsActive &&
                        assignedUserIds.Contains(
                            user.Id))
                .Select(
                    user =>
                        new
                        {
                            user.Id,
                            user.DisplayName
                        })
                .ToArrayAsync(
                    cancellationToken);

        var displayNames =
            userRows.ToDictionary(
                user =>
                    user.Id,
                user =>
                    user.DisplayName,
                StringComparer.OrdinalIgnoreCase);

        return detail with
        {
            AssessmentUses =
                detail.AssessmentUses
                    .Select(
                        usage =>
                            usage with
                            {
                                PrimaryResources =
                                    (
                                        usage.PrimaryResources ??
                                        Array.Empty<
                                            OrganizationArtifactAssessmentPrimaryResourceResult>()
                                    )
                                    .Select(
                                        resource =>
                                            resource with
                                            {
                                                DisplayName =
                                                    displayNames.TryGetValue(
                                                        resource
                                                            .AssignedUserId
                                                            .ToString(),
                                                        out var displayName)
                                                        ? displayName
                                                        : null
                                            })
                                    .ToArray()
                            })
                    .ToArray()
        };
    }
    private static async Task<IResult> CreateAsync(
        Guid organizationId,
        CreateOrganizationArtifactRequest request,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
                null,
                allowAssessmentScope:
                    false,
                securityContext,
                cancellationToken);

        if (actor.Actor is null)
        {
            return actor.Failure!;
        }

        if (request.AuthenticationSourceId.HasValue)
        {
            var current =
                await securityContext.GetCurrentAsync(
                    cancellationToken);

            if (
                current is null ||
                current.TargetOrganizationId != organizationId ||
                !current.Permissions.Contains(
                    ArtyPermissions.Artimation.Connection.View)
            )
            {
                return Results.Forbid();
            }
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactTenantService(
                db);

        return await ExecuteAsync(
            async () =>
            {
                var result =
                    await service.CreateAsync(
                        new CreateOrganizationArtifactCommand(
                            organizationId,
                            request.Name,
                            request.Description,
                            request.ArtifactType,
                            request.CollectionMethod,
                            request.SourceType,
                            request.SourceSystem,
                            request.ArtifactDefinitionId,
                            request.ArtifactDefinitionVersionId,
                            request.OriginOperationId,
                            request.MetadataJson,
                            request.ProvenanceJson,
                            actor.Actor,
                            request.ApplicabilitySelections,
                            request.ObjectiveMappings,
                            request.Configuration,
                            request.AuthenticationSourceId),

                        cancellationToken);

                return Results.Created(
                    $"/api/organizations/{organizationId}/artifacts/library/{result.ArtifactId}",
                    result);
            });
    }

    private static async Task<IResult>
        UpdateAsync(
            Guid organizationId,
            Guid artifactId,
            UpdateOrganizationArtifactRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            GovernedRichTextReferencePersistenceValidator
                referenceValidator,
            GovernedRichTextEditLeaseTenantService
                editLeaseService,
            CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
                null,
                allowAssessmentScope:
                    false,
                securityContext,
                cancellationToken);

        if (actor.Actor is null)
        {
            return actor.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactTenantService(
                db);
        try
        {
            if (request.RichText is not null)
            {
                await editLeaseService
                    .RequireOwnedActiveAsync(
                        db,
                        organizationId,
                        GovernedRichTextEditLeaseResourceTypes
                            .ArtifactNarrative,
                        artifactId,
                        assessmentId:
                            null,
                        request.EditLeaseToken ??
                            Guid.Empty,
                        request.EditLeaseClientInstanceId,
                        cancellationToken);
            }

            await referenceValidator
                .ValidateAsync(
                    db,
                    organizationId,
                    request.RichText?
                        .Description?
                        .SchemaVersion,
                    request.RichText?
                        .Description?
                        .ContentJson,
                    currentAssessmentId:
                        null,
                    cancellationToken);

            await referenceValidator
                .ValidateAsync(
                    db,
                    organizationId,
                    request.RichText?
                        .CollectionInstructions?
                        .SchemaVersion,
                    request.RichText?
                        .CollectionInstructions?
                        .ContentJson,
                    currentAssessmentId:
                        null,
                    cancellationToken);

            await referenceValidator
                .ValidateAsync(
                    db,
                    organizationId,
                    request.RichText?
                        .ReviewerGuidance?
                        .SchemaVersion,
                    request.RichText?
                        .ReviewerGuidance?
                        .ContentJson,
                    currentAssessmentId:
                        null,
                    cancellationToken);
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
        catch (
            GovernedRichTextReferenceTenantException
                exception)
        {
            return Results.Json(
                new
                {
                    error =
                        exception.Message,
                    code =
                        exception.Code
                },
                statusCode:
                    exception.StatusCode);
        }

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.UpdateAsync(
                        new UpdateOrganizationArtifactCommand(
                            organizationId,
                            artifactId,
                            request.ExpectedConcurrencyToken,
                            request.Name,
                            request.Description,
                            request.ArtifactType,
                            request.CollectionMethod,
                            request.SourceType,
                            request.SourceSystem,
                            request.Configuration,
                            actor.Actor,
                            request.RichText),
                        cancellationToken)));
    }
    private static async Task<IResult>
        ArchiveAsync(
            Guid organizationId,
            Guid artifactId,
            OrganizationArtifactArchiveRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
                null,
                allowAssessmentScope:
                    false,
                securityContext,
                cancellationToken);

        if (actor.Actor is null)
        {
            return actor.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.ArchiveAsync(
                        new ArchiveOrganizationArtifactCommand(
                            organizationId,
                            artifactId,
                            request
                                .ExpectedConcurrencyToken,
                            request.Reason,
                            actor.Actor),
                        cancellationToken)));
    }

    private static async Task<IResult>
        RestoreAsync(
            Guid organizationId,
            Guid artifactId,
            OrganizationArtifactConcurrencyRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
                null,
                allowAssessmentScope:
                    false,
                securityContext,
                cancellationToken);

        if (actor.Actor is null)
        {
            return actor.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.RestoreAsync(
                        new RestoreOrganizationArtifactCommand(
                            organizationId,
                            artifactId,
                            request
                                .ExpectedConcurrencyToken,
                            actor.Actor),
                        cancellationToken)));
    }

    private static async Task<IResult>
        DeleteAsync(
            Guid organizationId,
            Guid artifactId,
            DeleteOrganizationArtifactRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
                null,
                allowAssessmentScope:
                    false,
                securityContext,
                cancellationToken);

        if (actor.Actor is null)
        {
            return actor.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.DeleteAsync(
                        new DeleteOrganizationArtifactCommand(
                            organizationId,
                            artifactId,
                            request
                                .ExpectedConcurrencyToken,
                            request.Reason,
                            actor.Actor),
                        cancellationToken)));
    }

    private static async Task<IResult>
        RestoreDeletedAsync(
            Guid organizationId,
            Guid artifactId,
            OrganizationArtifactConcurrencyRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
                null,
                allowAssessmentScope:
                    false,
                securityContext,
                cancellationToken);

        if (actor.Actor is null)
        {
            return actor.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service
                        .RestoreDeletedAsync(
                            new RestoreDeletedOrganizationArtifactCommand(
                                organizationId,
                                artifactId,
                                request
                                    .ExpectedConcurrencyToken,
                                actor.Actor),
                            cancellationToken)));
    }

    private static async Task<IResult>
        DuplicateAsync(
            Guid organizationId,
            Guid artifactId,
            DuplicateOrganizationArtifactRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
                null,
                allowAssessmentScope:
                    false,
                securityContext,
                cancellationToken);

        if (actor.Actor is null)
        {
            return actor.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactTenantService(
                db);

        return await ExecuteAsync(
            async () =>
            {
                var result =
                    await service.DuplicateAsync(
                        new DuplicateOrganizationArtifactCommand(
                            organizationId,
                            artifactId,
                            request.ExpectedConcurrencyToken,
                            request.Name,
                            request.OperationId,
                            actor.Actor),
                        cancellationToken);

                return Results.Created(
                    $"/api/organizations/{organizationId}/artifacts/library/{result.ArtifactId}",
                    result);
            });
    }

    private static async Task<IResult>
        ReplaceApplicabilityAsync(
            Guid organizationId,
            Guid artifactId,
            ReplaceOrganizationArtifactApplicabilityRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
                null,
                allowAssessmentScope:
                    false,
                securityContext,
                cancellationToken);

        if (actor.Actor is null)
        {
            return actor.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.ReplaceApplicabilityAsync(
                        new ReplaceOrganizationArtifactApplicabilityCommand(
                            organizationId,
                            artifactId,
                            request.ExpectedConcurrencyToken,
                            request.Selections ??
                                Array.Empty<
                                    OrganizationArtifactApplicabilitySelectionInput>(),
                            actor.Actor),
                        cancellationToken)));
    }
        private static async Task<IResult>
        AddObjectiveMappingsAsync(
            Guid organizationId,
            Guid artifactId,
            AddOrganizationArtifactObjectiveMappingsRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
                null,
                allowAssessmentScope:
                    false,
                securityContext,
                cancellationToken);

        if (actor.Actor is null)
        {
            return actor.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.AddObjectiveMappingsAsync(
                        new AddOrganizationArtifactObjectiveMappingsCommand(
                            organizationId,
                            artifactId,
                            request.ExpectedConcurrencyToken,
                            request.Mappings ??
                                Array.Empty<
                                    OrganizationArtifactObjectiveMappingInput>(),
                            actor.Actor),
                        cancellationToken)));
    }

    private static async Task<IResult>
        UpdateObjectiveMappingRationaleAsync(
            Guid organizationId,
            Guid artifactId,
            Guid mappingId,
            UpdateOrganizationArtifactObjectiveMappingRationaleRequest
                request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
                null,
                allowAssessmentScope:
                    false,
                securityContext,
                cancellationToken);

        if (actor.Actor is null)
        {
            return actor.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service
                        .UpdateObjectiveMappingRationaleAsync(
                            new UpdateOrganizationArtifactObjectiveMappingRationaleCommand(
                                organizationId,
                                artifactId,
                                mappingId,
                                request.ExpectedConcurrencyToken,
                                request.MappingRationale,
                                actor.Actor),
                            cancellationToken)));
    }

    private static async Task<IResult>
        RemoveObjectiveMappingAsync(
            Guid organizationId,
            Guid artifactId,
            Guid mappingId,
            RemoveOrganizationArtifactObjectiveMappingRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
                null,
                allowAssessmentScope:
                    false,
                securityContext,
                cancellationToken);

        if (actor.Actor is null)
        {
            return actor.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.RemoveObjectiveMappingAsync(
                        new RemoveOrganizationArtifactObjectiveMappingCommand(
                            organizationId,
                            artifactId,
                            mappingId,
                            request.ExpectedConcurrencyToken,
                            actor.Actor),
                        cancellationToken)));
    }
private static async Task<IResult>
        LinkToAssessmentAsync(
            Guid organizationId,
            Guid artifactId,
            Guid assessmentId,
            LinkOrganizationArtifactRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
                assessmentId,
                allowAssessmentScope:
                    true,
                securityContext,
                cancellationToken);

        if (actor.Actor is null)
        {
            return actor.Failure!;
        }

        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new OrganizationArtifactTenantService(
                db);

        return await ExecuteAsync(
            async () =>
                Results.Ok(
                    await service.LinkToAssessmentAsync(
                        new LinkOrganizationArtifactToAssessmentCommand(
                            organizationId,
                            assessmentId,
                            artifactId,
                            request.ArtifactVersionId,
                            request.AssessmentFrameworkNodeIds ??
                                Array.Empty<Guid>(),
                            request.LinkReason,
                            actor.Actor),
                        cancellationToken)));
    }

    private static async Task<ActorResolution>
        ResolveActorAsync(
            Guid organizationId,
            Guid? assessmentId,
            bool allowAssessmentScope,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var current =
            await securityContext.GetCurrentAsync(
                cancellationToken);

        if (current is null)
        {
            return new ActorResolution(
                null,
                Results.Unauthorized());
        }

        if (
            current.TargetOrganizationId !=
                organizationId
        )
        {
            return new ActorResolution(
                null,
                Results.NotFound());
        }

        /*
         * External reviewers may only receive explicitly
         * granted Assessment-scoped Artifact access.
         * They never receive Organization Library access.
         */
        if (
            current.AccessPath ==
                AccessPath.ExternalGrant
        )
        {
            return new ActorResolution(
                null,
                Results.Forbid());
        }

        if (
            !allowAssessmentScope &&
            current.AssessmentId.HasValue
        )
        {
            return new ActorResolution(
                null,
                Results.Forbid());
        }

        if (
            assessmentId.HasValue &&
            current.AssessmentId.HasValue &&
            current.AssessmentId.Value !=
                assessmentId.Value
        )
        {
            return new ActorResolution(
                null,
                Results.NotFound());
        }

        if (
            !DefinitionSchemaActorContextFactory
                .TryCreate(
                    current,
                    organizationId,
                    out var actor)
        )
        {
            return new ActorResolution(
                null,
                Results.NotFound());
        }

        return new ActorResolution(
            actor,
            null);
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
            OrganizationArtifactTenantException
                exception)
        {
            return Results.Json(
                new
                {
                    error =
                        exception.Message,
                    code =
                        exception.Code
                },
                statusCode:
                    exception.StatusCode);
        }
    }

    private sealed record ActorResolution(
        DefinitionActorContext? Actor,
        IResult? Failure);
}

public sealed record UpdateOrganizationArtifactRequest(
    string Name,
    string? Description,
    string? ArtifactType,
    string? CollectionMethod,
    string? SourceType,
    string? SourceSystem,
    OrganizationArtifactConfigurationInput?
        Configuration,
    Guid ExpectedConcurrencyToken,
    OrganizationArtifactRichTextInput?
        RichText = null,
    Guid? EditLeaseToken = null,
    string? EditLeaseClientInstanceId = null);

public sealed record
    OrganizationArtifactArchiveRequest(
        Guid ExpectedConcurrencyToken,
        string? Reason);

public sealed record
    OrganizationArtifactConcurrencyRequest(
        Guid ExpectedConcurrencyToken);

public sealed record DeleteOrganizationArtifactRequest(
    Guid ExpectedConcurrencyToken,
    string Reason);

public sealed record DuplicateOrganizationArtifactRequest(
    string Name,
    Guid ExpectedConcurrencyToken,
    Guid OperationId);

public sealed record CreateOrganizationArtifactRequest(
    string Name,
    string? Description,
    string? ArtifactType,
    string? CollectionMethod,
    string? SourceType,
    string? SourceSystem,
    Guid? ArtifactDefinitionId,
    Guid? ArtifactDefinitionVersionId,
    Guid? OriginOperationId,
    string? MetadataJson,
    string? ProvenanceJson,
    IReadOnlyList<
        OrganizationArtifactApplicabilitySelectionInput>?
        ApplicabilitySelections = null,
    IReadOnlyList<
        OrganizationArtifactObjectiveMappingInput>?
        ObjectiveMappings = null,
    OrganizationArtifactConfigurationInput?
        Configuration = null,
    Guid? AuthenticationSourceId = null);
public sealed record
    AddOrganizationArtifactObjectiveMappingsRequest(
        Guid ExpectedConcurrencyToken,
        IReadOnlyList<
            OrganizationArtifactObjectiveMappingInput>?
            Mappings);

public sealed record
    UpdateOrganizationArtifactObjectiveMappingRationaleRequest(
        Guid ExpectedConcurrencyToken,
        string? MappingRationale);

public sealed record
    RemoveOrganizationArtifactObjectiveMappingRequest(
        Guid ExpectedConcurrencyToken);
public sealed record LinkOrganizationArtifactRequest(
    Guid? ArtifactVersionId,
    IReadOnlyList<Guid>? AssessmentFrameworkNodeIds,
    string? LinkReason);


public sealed record
    ReplaceOrganizationArtifactApplicabilityRequest(
        Guid ExpectedConcurrencyToken,
        IReadOnlyList<
            OrganizationArtifactApplicabilitySelectionInput>?
            Selections);
