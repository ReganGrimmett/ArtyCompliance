using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Services;
using Arty.Application.Security;


namespace Arty.Api.Endpoints;


public static class ArtifactTypeEndpoints
{
    public static void MapArtifactTypeEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/artifacts/settings/types")
                .EnforceTargetOrganizationBoundary();


        group.MapGet(
                "",
                ListAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);


        group.MapGet(
                "/audit",
                ListAuditAsync)
            .RequirePermission(
                ArtyPermissions.Artifact
                    .GovernanceManage);


        group.MapGet(
                "/{artifactTypeDefinitionId:guid}",
                GetAsync)
            .RequirePermission(
                ArtyPermissions.Artifact.View);


        group.MapPost(
                "",
                CreateAsync)
            .RequirePermission(
                ArtyPermissions.Artifact
                    .GovernanceManage);


        group.MapPut(
                "/{artifactTypeDefinitionId:guid}",
                UpdateAsync)
            .RequirePermission(
                ArtyPermissions.Artifact
                    .GovernanceManage);


        group.MapPut(
                "/{artifactTypeDefinitionId:guid}/active",
                SetActiveAsync)
            .RequirePermission(
                ArtyPermissions.Artifact
                    .GovernanceManage);
    }


    private static async Task<IResult> ListAsync(
        Guid organizationId,
        bool includeInactive,
        TenantDbContextResolver resolver,
        CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);


        var service =
            new ArtifactTypeTenantService(
                db);


        return await ExecuteAsync(
            () =>
                service.ListAsync(
                    organizationId,
                    includeInactive,
                    cancellationToken));
    }


    private static async Task<IResult> GetAsync(
        Guid organizationId,
        Guid artifactTypeDefinitionId,
        TenantDbContextResolver resolver,
        CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);


        var service =
            new ArtifactTypeTenantService(
                db);


        return await ExecuteAsync(
            () =>
                service.GetAsync(
                    organizationId,
                    artifactTypeDefinitionId,
                    cancellationToken));
    }


    private static async Task<IResult> CreateAsync(
        Guid organizationId,
        CreateArtifactTypeRequest request,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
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
            new ArtifactTypeTenantService(
                db);


        return await ExecuteCreatedAsync(
            organizationId,
            () =>
                service.CreateAsync(
                    new CreateArtifactTypeCommand(
                        organizationId,
                        request.Name,
                        request.Description,
                        actor.Actor),
                    cancellationToken));
    }


    private static async Task<IResult> UpdateAsync(
        Guid organizationId,
        Guid artifactTypeDefinitionId,
        UpdateArtifactTypeRequest request,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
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
            new ArtifactTypeTenantService(
                db);


        return await ExecuteAsync(
            () =>
                service.UpdateAsync(
                    new UpdateArtifactTypeCommand(
                        organizationId,
                        artifactTypeDefinitionId,
                        request.ExpectedConcurrencyToken,
                        request.Name,
                        request.Description,
                        actor.Actor),
                    cancellationToken));
    }


    private static async Task<IResult> SetActiveAsync(
        Guid organizationId,
        Guid artifactTypeDefinitionId,
        SetArtifactTypeActiveRequest request,
        TenantDbContextResolver resolver,
        ICurrentSecurityContext securityContext,
        CancellationToken cancellationToken)
    {
        var actor =
            await ResolveActorAsync(
                organizationId,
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
            new ArtifactTypeTenantService(
                db);


        return await ExecuteAsync(
            () =>
                service.SetActiveAsync(
                    new SetArtifactTypeActiveCommand(
                        organizationId,
                        artifactTypeDefinitionId,
                        request.ExpectedConcurrencyToken,
                        request.IsActive,
                        actor.Actor),
                    cancellationToken));
    }


    private static async Task<IResult> ListAuditAsync(
        Guid organizationId,
        Guid? artifactTypeDefinitionId,
        TenantDbContextResolver resolver,
        CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);


        var service =
            new ArtifactTypeTenantService(
                db);


        return await ExecuteAsync(
            () =>
                service.ListAuditAsync(
                    organizationId,
                    artifactTypeDefinitionId,
                    cancellationToken));
    }


    private static async Task<ActorResolution>
        ResolveActorAsync(
            Guid organizationId,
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
            !DefinitionSchemaActorContextFactory.TryCreate(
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
        ExecuteCreatedAsync(
            Guid organizationId,
            Func<Task<ArtifactTypeDefinitionResult>>
                operation)
    {
        try
        {
            var result =
                await operation();


            return Results.Created(
                $"/api/organizations/{organizationId}/artifacts/settings/types/{result.Id}",
                result);
        }
        catch (
            ArtifactTypeValidationException
                exception)
        {
            return MapValidation(
                exception);
        }
        catch (
            ArtifactTypeNotFoundException
                exception)
        {
            return Results.NotFound(
                new
                {
                    error =
                        exception.Message
                });
        }
        catch (
            ArtifactTypeConcurrencyException
                exception)
        {
            return Results.Conflict(
                new
                {
                    code =
                        "artifact_type.concurrency",

                    error =
                        exception.Message
                });
        }
    }


    private static async Task<IResult>
        ExecuteAsync<T>(
            Func<Task<T>> operation)
    {
        try
        {
            return Results.Ok(
                await operation());
        }
        catch (
            ArtifactTypeValidationException
                exception)
        {
            return MapValidation(
                exception);
        }
        catch (
            ArtifactTypeNotFoundException
                exception)
        {
            return Results.NotFound(
                new
                {
                    error =
                        exception.Message
                });
        }
        catch (
            ArtifactTypeConcurrencyException
                exception)
        {
            return Results.Conflict(
                new
                {
                    code =
                        "artifact_type.concurrency",

                    error =
                        exception.Message
                });
        }
    }


    private static IResult MapValidation(
        ArtifactTypeValidationException exception)
    {
        if (
            string.Equals(
                exception.Code,
                "artifact_type.provider_context_required",
                StringComparison.Ordinal) ||
            string.Equals(
                exception.Code,
                "artifact_type.provider_owner_mismatch",
                StringComparison.Ordinal) ||
            string.Equals(
                exception.Code,
                "artifact_type.external_grant_denied",
                StringComparison.Ordinal)
        )
        {
            return Results.Json(
                new
                {
                    code =
                        exception.Code,

                    error =
                        exception.Message
                },
                statusCode:
                    StatusCodes.Status403Forbidden);
        }


        return Results.BadRequest(
            new
            {
                code =
                    exception.Code,

                error =
                    exception.Message
            });
    }


    private sealed record ActorResolution(
        DefinitionActorContext? Actor,
        IResult? Failure);
}


public sealed record CreateArtifactTypeRequest(
    string Name,
    string? Description);


public sealed record UpdateArtifactTypeRequest(
    string Name,
    string? Description,
    Guid ExpectedConcurrencyToken);


public sealed record SetArtifactTypeActiveRequest(
    bool IsActive,
    Guid ExpectedConcurrencyToken);
