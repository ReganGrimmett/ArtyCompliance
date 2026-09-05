using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Services;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class
    ArtifactApplicabilityConfigurationEndpoints
{
    public static void
        MapArtifactApplicabilityConfigurationEndpoints(
            this WebApplication app)
    {
        var group =
            app.MapGroup(
                    "/api/organizations/{organizationId:guid}/artifacts/settings/applicability")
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

        group.MapPost(
                "",
                CreateDefinitionAsync)
            .RequirePermission(
                ArtyPermissions.Artifact
                    .GovernanceManage);

        group.MapPut(
                "/{definitionId:guid}",
                UpdateDefinitionAsync)
            .RequirePermission(
                ArtyPermissions.Artifact
                    .GovernanceManage);

        group.MapPost(
                "/{definitionId:guid}/values",
                CreateValueAsync)
            .RequirePermission(
                ArtyPermissions.Artifact
                    .GovernanceManage);

        group.MapPut(
                "/{definitionId:guid}/values/{valueId:guid}",
                UpdateValueAsync)
            .RequirePermission(
                ArtyPermissions.Artifact
                    .GovernanceManage);
    }

    private static async Task<IResult> ListAsync(
        Guid organizationId,
        bool includeInactive,
        bool includeArchived,
        TenantDbContextResolver resolver,
        CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.ListAsync(
                    organizationId,
                    includeInactive,
                    includeArchived,
                    cancellationToken));
    }

    private static async Task<IResult>
        CreateDefinitionAsync(
            Guid organizationId,
            CreateArtifactApplicabilityDefinitionRequest request,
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
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        return await ExecuteCreatedAsync(
            organizationId,
            () =>
                service.CreateDefinitionAsync(
                    new CreateArtifactApplicabilityDefinitionCommand(
                        organizationId,
                        request.Name,
                        request.Description,
                        request.SelectionMode,
                        request.DisplayOrder,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        UpdateDefinitionAsync(
            Guid organizationId,
            Guid definitionId,
            UpdateArtifactApplicabilityDefinitionRequest request,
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
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.UpdateDefinitionAsync(
                    new UpdateArtifactApplicabilityDefinitionCommand(
                        organizationId,
                        definitionId,
                        request.ExpectedConcurrencyToken,
                        request.Name,
                        request.Description,
                        request.SelectionMode,
                        request.DisplayOrder,
                        request.IsActive,
                        request.IsArchived,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        CreateValueAsync(
            Guid organizationId,
            Guid definitionId,
            CreateArtifactApplicabilityValueRequest request,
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
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        return await ExecuteCreatedValueAsync(
            organizationId,
            definitionId,
            () =>
                service.CreateValueAsync(
                    new CreateArtifactApplicabilityValueCommand(
                        organizationId,
                        definitionId,
                        request.Name,
                        request.Description,
                        request.DisplayOrder,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        UpdateValueAsync(
            Guid organizationId,
            Guid definitionId,
            Guid valueId,
            UpdateArtifactApplicabilityValueRequest request,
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
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.UpdateValueAsync(
                    new UpdateArtifactApplicabilityValueCommand(
                        organizationId,
                        definitionId,
                        valueId,
                        request.ExpectedConcurrencyToken,
                        request.Name,
                        request.Description,
                        request.DisplayOrder,
                        request.IsActive,
                        request.IsArchived,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        ListAuditAsync(
            Guid organizationId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactApplicabilityConfigurationTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.ListAuditAsync(
                    organizationId,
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
            return new(
                null,
                Results.Unauthorized());
        }

        if (
            !DefinitionSchemaActorContextFactory
                .TryCreate(
                    current,
                    organizationId,
                    out var actor))
        {
            return new(
                null,
                Results.NotFound());
        }

        return new(
            actor,
            null);
    }

    private static async Task<IResult>
        ExecuteCreatedAsync(
            Guid organizationId,
            Func<Task<ArtifactApplicabilityDefinitionResult>>
                operation)
    {
        try
        {
            var result =
                await operation();

            return Results.Created(
                $"/api/organizations/{organizationId}/artifacts/settings/applicability/{result.Id}",
                result);
        }
        catch (
            ArtifactApplicabilityConfigurationValidationException
                exception)
        {
            return MapValidation(
                exception);
        }
        catch (
            ArtifactApplicabilityConfigurationNotFoundException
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
            ArtifactApplicabilityConfigurationConcurrencyException
                exception)
        {
            return Results.Conflict(
                new
                {
                    code =
                        "artifact_applicability_configuration.concurrency",

                    error =
                        exception.Message
                });
        }
    }

    private static async Task<IResult>
        ExecuteCreatedValueAsync(
            Guid organizationId,
            Guid definitionId,
            Func<Task<ArtifactApplicabilityValueResult>>
                operation)
    {
        try
        {
            var result =
                await operation();

            return Results.Created(
                $"/api/organizations/{organizationId}/artifacts/settings/applicability/{definitionId}/values/{result.Id}",
                result);
        }
        catch (
            ArtifactApplicabilityConfigurationValidationException
                exception)
        {
            return MapValidation(
                exception);
        }
        catch (
            ArtifactApplicabilityConfigurationNotFoundException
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
            ArtifactApplicabilityConfigurationConcurrencyException
                exception)
        {
            return Results.Conflict(
                new
                {
                    code =
                        "artifact_applicability_configuration.concurrency",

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
            ArtifactApplicabilityConfigurationValidationException
                exception)
        {
            return MapValidation(
                exception);
        }
        catch (
            ArtifactApplicabilityConfigurationNotFoundException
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
            ArtifactApplicabilityConfigurationConcurrencyException
                exception)
        {
            return Results.Conflict(
                new
                {
                    code =
                        "artifact_applicability_configuration.concurrency",

                    error =
                        exception.Message
                });
        }
    }

    private static IResult MapValidation(
        ArtifactApplicabilityConfigurationValidationException
            exception)
    {
        if (
            string.Equals(
                exception.Code,
                "artifact_applicability_configuration.external_grant_denied",
                StringComparison.Ordinal))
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

public sealed record
    CreateArtifactApplicabilityDefinitionRequest(
        string Name,
        string? Description,
        string SelectionMode,
        int DisplayOrder);

public sealed record
    UpdateArtifactApplicabilityDefinitionRequest(
        string Name,
        string? Description,
        string SelectionMode,
        int DisplayOrder,
        bool IsActive,
        bool IsArchived,
        Guid ExpectedConcurrencyToken);

public sealed record
    CreateArtifactApplicabilityValueRequest(
        string Name,
        string? Description,
        int DisplayOrder);

public sealed record
    UpdateArtifactApplicabilityValueRequest(
        string Name,
        string? Description,
        int DisplayOrder,
        bool IsActive,
        bool IsArchived,
        Guid ExpectedConcurrencyToken);