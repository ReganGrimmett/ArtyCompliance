using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Services;
using Arty.Application.Security;

using Arty.Domain.Security;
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
                "/{artifactId:guid}/applicability",
                ReplaceApplicabilityAsync)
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
                            applicability),
                        cancellationToken)));
    }

    private static async Task<IResult> GetAsync(
        Guid organizationId,
        Guid artifactId,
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

                return result is null
                    ? Results.NotFound()
                    : Results.Ok(result);
            });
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
                            request.AssessmentAssociations),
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
    IReadOnlyList<
        OrganizationArtifactAssessmentAssociationInput>?
        AssessmentAssociations = null);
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
