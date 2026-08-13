using System.Text.Json;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Services;
using Arty.Application.Definitions;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class DefinitionSchemasEndpoints
{
    private static readonly JsonSerializerOptions
        SchemaJsonOptions =
            new()
            {
                PropertyNameCaseInsensitive =
                    true
            };

    public static void MapDefinitionSchemasEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/definitions/schemas");

        group.MapGet(
            "",
            GetRegistriesAsync)
            .RequirePermission(
                ArtyPermissions.Framework.View);

        group.MapGet(
            "/{registryId:guid}",
            GetRegistryAsync)
            .RequirePermission(
                ArtyPermissions.Framework.View);

        group.MapGet(
            "/{registryId:guid}/draft",
            GetDraftAsync)
            .RequirePermission(
                ArtyPermissions.Framework.Manage);

        group.MapGet(
            "/{registryId:guid}/versions",
            GetVersionsAsync)
            .RequirePermission(
                ArtyPermissions.Framework.View);

        group.MapGet(
            "/{registryId:guid}/versions/{versionNumber:int}",
            GetVersionAsync)
            .RequirePermission(
                ArtyPermissions.Framework.View);

        group.MapPost(
            "",
            CreateRegistryAsync)
            .RequirePermission(
                ArtyPermissions.Framework.Manage);

        group.MapPut(
            "/{registryId:guid}/draft",
            SaveDraftAsync)
            .RequirePermission(
                ArtyPermissions.Framework.Manage);

        group.MapPost(
            "/{registryId:guid}/publish",
            PublishAsync)
            .RequirePermission(
                ArtyPermissions.Framework.Publish);
    }

    private static async Task<IResult>
        GetRegistriesAsync(
            Guid organizationId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var registries =
            await tenantDb
                .DefinitionSchemaRegistries
                .AsNoTracking()
                .OrderBy(x => x.Name)
                .Select(
                    x =>
                        new DefinitionSchemaRegistryResponse(
                            x.Id,
                            x.Key,
                            x.Name,
                            x.TargetType,
                            x.Status,
                            x.Description,
                            x.CurrentPublishedVersionNumber,
                            x.DraftBaseVersionNumber,
                            x.ConcurrencyToken,
                            x.CreatedByUserId,
                            x.UpdatedByUserId,
                            x.CreatedAtUtc,
                            x.UpdatedAtUtc))
                .ToListAsync(
                    cancellationToken);

        return Results.Ok(
            registries);
    }

    private static async Task<IResult>
        GetRegistryAsync(
            Guid organizationId,
            Guid registryId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var registry =
            await tenantDb
                .DefinitionSchemaRegistries
                .AsNoTracking()
                .Where(
                    x =>
                        x.Id ==
                            registryId)
                .Select(
                    x =>
                        new DefinitionSchemaRegistryResponse(
                            x.Id,
                            x.Key,
                            x.Name,
                            x.TargetType,
                            x.Status,
                            x.Description,
                            x.CurrentPublishedVersionNumber,
                            x.DraftBaseVersionNumber,
                            x.ConcurrencyToken,
                            x.CreatedByUserId,
                            x.UpdatedByUserId,
                            x.CreatedAtUtc,
                            x.UpdatedAtUtc))
                .SingleOrDefaultAsync(
                    cancellationToken);

        return
            registry is null
                ? Results.NotFound()
                : Results.Ok(
                    registry);
    }

    private static async Task<IResult>
        GetDraftAsync(
            Guid organizationId,
            Guid registryId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var registry =
            await tenantDb
                .DefinitionSchemaRegistries
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.Id ==
                            registryId,
                    cancellationToken);

        if (registry is null)
        {
            return Results.NotFound();
        }

        if (string.IsNullOrWhiteSpace(
                registry.DraftSchemaJson))
        {
            return Results.NotFound(
                new
                {
                    error =
                        "The definition schema registry does not contain a draft."
                });
        }

        var schema =
            DeserializeStoredSchema(
                registry.DraftSchemaJson);

        return Results.Ok(
            new DefinitionSchemaDraftResponse(
                RegistryId:
                    registry.Id,

                DraftBaseVersionNumber:
                    registry.DraftBaseVersionNumber,

                ConcurrencyToken:
                    registry.ConcurrencyToken,

                Schema:
                    schema));
    }

    private static async Task<IResult>
        GetVersionsAsync(
            Guid organizationId,
            Guid registryId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var registryExists =
            await tenantDb
                .DefinitionSchemaRegistries
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.Id ==
                            registryId,
                    cancellationToken);

        if (!registryExists)
        {
            return Results.NotFound();
        }

        var versions =
            await tenantDb
                .DefinitionSchemaVersions
                .AsNoTracking()
                .Where(
                    x =>
                        x.DefinitionSchemaRegistryId ==
                            registryId)
                .OrderByDescending(
                    x =>
                        x.VersionNumber)
                .Select(
                    x =>
                        new DefinitionSchemaVersionSummaryResponse(
                            x.Id,
                            x.VersionNumber,
                            x.TargetType,
                            x.Fingerprint,
                            x.PublishedByUserId,
                            x.PublishedAtUtc))
                .ToListAsync(
                    cancellationToken);

        return Results.Ok(
            versions);
    }

    private static async Task<IResult>
        GetVersionAsync(
            Guid organizationId,
            Guid registryId,
            int versionNumber,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        if (versionNumber <= 0)
        {
            return Results.BadRequest(
                new
                {
                    error =
                        "Version number must be greater than zero."
                });
        }

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var version =
            await tenantDb
                .DefinitionSchemaVersions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x =>
                        x.DefinitionSchemaRegistryId ==
                            registryId &&
                        x.VersionNumber ==
                            versionNumber,
                    cancellationToken);

        if (version is null)
        {
            return Results.NotFound();
        }

        var schema =
            DeserializeStoredSchema(
                version.SchemaJson);

        return Results.Ok(
            new DefinitionSchemaVersionResponse(
                RegistryId:
                    version.DefinitionSchemaRegistryId,

                VersionId:
                    version.Id,

                VersionNumber:
                    version.VersionNumber,

                TargetType:
                    version.TargetType,

                Fingerprint:
                    version.Fingerprint,

                PublishedByUserId:
                    version.PublishedByUserId,

                PublishedAtUtc:
                    version.PublishedAtUtc,

                Schema:
                    schema));
    }

    private static async Task<IResult>
        CreateRegistryAsync(
            Guid organizationId,
            CreateDefinitionSchemaRegistryRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var actorResult =
            await ResolveActorAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (actorResult.Actor is null)
        {
            return actorResult.Failure!;
        }

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new DefinitionSchemaTenantService(
                tenantDb);

        return await ExecuteMutationAsync(
            async () =>
                await service.CreateRegistryAsync(
                    new CreateDefinitionSchemaRegistryCommand(
                        request.Key,
                        request.Name,
                        request.TargetType,
                        request.Description,
                        actorResult.Actor),
                    cancellationToken),

            result =>
                Results.Created(
                    $"/api/organizations/{organizationId}/definitions/schemas/{result.RegistryId}",
                    result));
    }

    private static async Task<IResult>
        SaveDraftAsync(
            Guid organizationId,
            Guid registryId,
            SaveDefinitionSchemaDraftRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var actorResult =
            await ResolveActorAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (actorResult.Actor is null)
        {
            return actorResult.Failure!;
        }

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new DefinitionSchemaTenantService(
                tenantDb);

        return await ExecuteMutationAsync(
            async () =>
                await service.SaveDraftAsync(
                    new SaveDefinitionSchemaDraftCommand(
                        registryId,
                        request.ExpectedConcurrencyToken,
                        request.Schema,
                        actorResult.Actor),
                    cancellationToken),

            Results.Ok);
    }

    private static async Task<IResult>
        PublishAsync(
            Guid organizationId,
            Guid registryId,
            PublishDefinitionSchemaRequest request,
            TenantDbContextResolver resolver,
            ICurrentSecurityContext securityContext,
            CancellationToken cancellationToken)
    {
        var actorResult =
            await ResolveActorAsync(
                organizationId,
                securityContext,
                cancellationToken);

        if (actorResult.Actor is null)
        {
            return actorResult.Failure!;
        }

        await using var tenantDb =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new DefinitionSchemaTenantService(
                tenantDb);

        return await ExecuteMutationAsync(
            async () =>
                await service.PublishAsync(
                    new PublishDefinitionSchemaCommand(
                        registryId,
                        request.ExpectedConcurrencyToken,
                        actorResult.Actor),
                    cancellationToken),

            Results.Ok);
    }

    private static async Task<
        DefinitionActorResolution>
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
            return new DefinitionActorResolution(
                null,
                Results.Unauthorized());
        }

        if (!DefinitionSchemaActorContextFactory
                .TryCreate(
                    current,
                    organizationId,
                    out var actor))
        {
            /*
             * Do not reveal whether a different tenant
             * contains the requested resource.
             */
            return new DefinitionActorResolution(
                null,
                Results.NotFound());
        }

        return new DefinitionActorResolution(
            actor,
            null);
    }

    private static async Task<IResult>
        ExecuteMutationAsync<T>(
            Func<Task<T>> operation,
            Func<T, IResult> success)
    {
        try
        {
            var result =
                await operation();

            return success(
                result);
        }
        catch (
            DefinitionSchemaNotFoundException)
        {
            return Results.NotFound();
        }
        catch (
            DefinitionSchemaConcurrencyException exception)
        {
            return Results.Conflict(
                new
                {
                    error =
                        exception.Message
                });
        }
        catch (
            DefinitionSchemaValidationException exception)
        {
            return Results.BadRequest(
                new
                {
                    error =
                        exception.Message,

                    errors =
                        exception.Errors
                });
        }
        catch (
            InvalidOperationException exception)
        {
            return Results.Conflict(
                new
                {
                    error =
                        exception.Message
                });
        }
    }

    private static SharedDefinitionSchema
        DeserializeStoredSchema(
            string schemaJson)
    {
        var schema =
            JsonSerializer.Deserialize<
                SharedDefinitionSchema>(
                    schemaJson,
                    SchemaJsonOptions);

        return
            schema ??
            throw new InvalidOperationException(
                "Stored definition schema payload could not be deserialized.");
    }

    private sealed record DefinitionActorResolution(
        DefinitionActorContext? Actor,
        IResult? Failure);
}

public sealed record
    CreateDefinitionSchemaRegistryRequest(
        string Key,
        string Name,
        string TargetType,
        string? Description);

public sealed record
    SaveDefinitionSchemaDraftRequest(
        Guid ExpectedConcurrencyToken,
        SharedDefinitionSchema Schema);

public sealed record
    PublishDefinitionSchemaRequest(
        Guid ExpectedConcurrencyToken);

public sealed record
    DefinitionSchemaRegistryResponse(
        Guid Id,
        string Key,
        string Name,
        string TargetType,
        string Status,
        string? Description,
        int? CurrentPublishedVersionNumber,
        int? DraftBaseVersionNumber,
        Guid ConcurrencyToken,
        Guid? CreatedByUserId,
        Guid? UpdatedByUserId,
        DateTime CreatedAtUtc,
        DateTime? UpdatedAtUtc);

public sealed record
    DefinitionSchemaDraftResponse(
        Guid RegistryId,
        int? DraftBaseVersionNumber,
        Guid ConcurrencyToken,
        SharedDefinitionSchema Schema);

public sealed record
    DefinitionSchemaVersionSummaryResponse(
        Guid Id,
        int VersionNumber,
        string TargetType,
        string Fingerprint,
        Guid? PublishedByUserId,
        DateTime PublishedAtUtc);

public sealed record
    DefinitionSchemaVersionResponse(
        Guid RegistryId,
        Guid VersionId,
        int VersionNumber,
        string TargetType,
        string Fingerprint,
        Guid? PublishedByUserId,
        DateTime PublishedAtUtc,
        SharedDefinitionSchema Schema);