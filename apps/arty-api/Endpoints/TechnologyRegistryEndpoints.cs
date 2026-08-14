using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Data.Tenant.Technologies;
using Arty.Api.Services;
using Arty.Application.Security;
using Arty.Application.Technologies;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class TechnologyRegistryEndpoints
{
    public static void MapTechnologyRegistryEndpoints(
        this WebApplication app)
    {
        var group =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/technologies");

        group.MapGet(
            "",
            GetCatalogAsync)
            .RequirePermission(
                "technology.view");

        group.MapPost(
            "/baseline/synchronize",
            SynchronizeBaselineAsync)
            .RequirePermission(
                "technology.manage");

        group.MapPost(
            "/taxonomy",
            CreateTaxonomyAsync)
            .RequirePermission(
                "technology.manage");

        group.MapPost(
            "",
            CreateAsync)
            .RequirePermission(
                "technology.manage");

        group.MapPost(
            "/{technologyId:guid}/versions",
            CreateVersionAsync)
            .RequirePermission(
                "technology.manage");

        group.MapPost(
            "/{technologyId:guid}/versions/{versionId:guid}/publish",
            PublishAsync)
            .RequirePermission(
                "technology.manage");

        group.MapPost(
            "/{technologyId:guid}/versions/{versionId:guid}/offerings",
            AddOfferingAsync)
            .RequirePermission(
                "technology.manage");

        group.MapPost(
            "/{technologyId:guid}/versions/{versionId:guid}/connector-capabilities",
            AddConnectorCapabilityAsync)
            .RequirePermission(
                "technology.manage");

        group.MapPost(
            "/{technologyId:guid}/versions/{versionId:guid}/mappings",
            AddMappingAsync)
            .RequirePermission(
                "technology.manage");

        group.MapPost(
            "/{technologyId:guid}/archive",
            ArchiveAsync)
            .RequirePermission(
                "technology.manage");

        group.MapPost(
            "/{technologyId:guid}/restore",
            RestoreAsync)
            .RequirePermission(
                "technology.manage");

        group.MapGet(
            "/assessments/{assessmentId:guid}",
            GetAssessmentTechnologiesAsync)
            .RequirePermission(
                "assessment.view");

        group.MapPost(
            "/assessments/{assessmentId:guid}",
            AddAssessmentTechnologyAsync)
            .RequirePermission(
                "assessment.manage");
    }

    private static async Task<IResult> GetCatalogAsync(
        Guid organizationId,
        TenantDbContextResolver resolver,
        CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var catalog =
            await db.TechnologyDefinitions
                .AsNoTracking()
                .Where(
                    x =>
                        x.TargetOrganizationId ==
                            organizationId &&
                        !x.IsArchived)
                .OrderBy(x => x.StableKey)
                .ToListAsync(cancellationToken);

        return Results.Ok(catalog);
    }

    private static async Task<IResult> SynchronizeBaselineAsync(
        Guid organizationId,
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
            new TechnologyRegistryTenantService(db);

        return await ExecuteAsync(
            async () =>
                new
                {
                    Created =
                        await service.SynchronizeBaselineAsync(
                            organizationId,
                            actor.Actor,
                            cancellationToken)
                });
    }

    private static async Task<IResult> CreateTaxonomyAsync(
        Guid organizationId,
        CreateTechnologyTaxonomyRequest request,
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
            new TechnologyRegistryTenantService(db);

        return await ExecuteAsync(
            () =>
                service.CreateTaxonomyAsync(
                    new CreateTechnologyTaxonomyCommand(
                        organizationId,
                        request.Scope,
                        request.Kind,
                        request.Key,
                        request.Name,
                        request.Description,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult> CreateAsync(
        Guid organizationId,
        CreateTechnologyRequest request,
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
            new TechnologyRegistryTenantService(db);

        return await ExecuteAsync(
            () =>
                service.CreateAsync(
                    new CreateTechnologyCommand(
                        organizationId,
                        request.Scope,
                        request.StableKey,
                        request.Draft,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult> CreateVersionAsync(
        Guid organizationId,
        Guid technologyId,
        CreateTechnologyVersionRequest request,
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
            new TechnologyRegistryTenantService(db);

        return await ExecuteAsync(
            () =>
                service.CreateDraftVersionAsync(
                    new CreateTechnologyVersionCommand(
                        organizationId,
                        technologyId,
                        request.ExpectedConcurrencyToken,
                        request.Draft,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult> PublishAsync(
        Guid organizationId,
        Guid technologyId,
        Guid versionId,
        TechnologyConcurrencyRequest request,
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
            new TechnologyRegistryTenantService(db);

        return await ExecuteAsync(
            () =>
                service.PublishAsync(
                    new PublishTechnologyVersionCommand(
                        organizationId,
                        technologyId,
                        versionId,
                        request.ExpectedConcurrencyToken,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult> AddOfferingAsync(
        Guid organizationId,
        Guid technologyId,
        Guid versionId,
        AddTechnologyOfferingRequest request,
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
            new TechnologyRegistryTenantService(db);

        return await ExecuteAsync(
            () =>
                service.AddOfferingAsync(
                    new AddTechnologyOfferingCommand(
                        organizationId,
                        technologyId,
                        versionId,
                        request.CloudEnvironment,
                        request.ServiceModel,
                        request.OfferingName,
                        request.Availability,
                        request.MetadataJson,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult> AddConnectorCapabilityAsync(
        Guid organizationId,
        Guid technologyId,
        Guid versionId,
        AddTechnologyConnectorCapabilityRequest request,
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
            new TechnologyRegistryTenantService(db);

        return await ExecuteAsync(
            () =>
                service.AddConnectorCapabilityAsync(
                    new AddTechnologyConnectorCapabilityCommand(
                        organizationId,
                        technologyId,
                        versionId,
                        request.ConnectorKey,
                        request.CapabilityKey,
                        request.CapabilityType,
                        request.Direction,
                        request.MinimumEdition,
                        request.MetadataJson,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult> AddMappingAsync(
        Guid organizationId,
        Guid technologyId,
        Guid versionId,
        AddTechnologyMappingRequest request,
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
            new TechnologyRegistryTenantService(db);

        return await ExecuteAsync(
            () =>
                service.AddMappingAsync(
                    new AddTechnologyMappingCommand(
                        organizationId,
                        technologyId,
                        versionId,
                        request.MappingType,
                        request.TargetId,
                        request.TargetVersionId,
                        request.LogicalNodeId,
                        request.ReferenceMode,
                        request.Notes,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult> ArchiveAsync(
        Guid organizationId,
        Guid technologyId,
        TechnologyArchiveRequest request,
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
            new TechnologyRegistryTenantService(db);

        return await ExecuteAsync(
            () =>
                service.ArchiveAsync(
                    organizationId,
                    technologyId,
                    request.ExpectedConcurrencyToken,
                    request.Reason,
                    actor.Actor,
                    cancellationToken));
    }

    private static async Task<IResult> RestoreAsync(
        Guid organizationId,
        Guid technologyId,
        TechnologyArchiveRequest request,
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
            new TechnologyRegistryTenantService(db);

        return await ExecuteAsync(
            () =>
                service.RestoreAsync(
                    organizationId,
                    technologyId,
                    request.ExpectedConcurrencyToken,
                    request.Reason,
                    actor.Actor,
                    cancellationToken));
    }

    private static async Task<IResult>
        GetAssessmentTechnologiesAsync(
            Guid organizationId,
            Guid assessmentId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var values =
            await db.AssessmentTechnologies
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId &&
                        !x.IsArchived)
                .OrderBy(
                    x => x.DisplayNameSnapshot)
                .ToListAsync(cancellationToken);

        return Results.Ok(values);
    }

    private static async Task<IResult>
        AddAssessmentTechnologyAsync(
            Guid organizationId,
            Guid assessmentId,
            AddAssessmentTechnologyRequest request,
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
            new TechnologyRegistryTenantService(db);

        return await ExecuteAsync(
            () =>
                service.AddToAssessmentAsync(
                    new AddAssessmentTechnologyCommand(
                        organizationId,
                        assessmentId,
                        request.TechnologyDefinitionId,
                        request.TechnologyDefinitionVersionId,
                        request.TechnologyServiceOfferingId,
                        request.ScopeReason,
                        request.Notes,
                        actor.Actor),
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

        if (!DefinitionSchemaActorContextFactory.TryCreate(
                current,
                organizationId,
                out var actor))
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
        ExecuteAsync<T>(
            Func<Task<T>> operation)
    {
        try
        {
            return Results.Ok(
                await operation());
        }
        catch (
            TechnologyRegistryConcurrencyException exception)
        {
            return Results.Conflict(
                new
                {
                    error =
                        exception.Message
                });
        }
        catch (
            TechnologyRegistryValidationException exception)
        {
            return Results.BadRequest(
                new
                {
                    error =
                        exception.Message,
                    code =
                        exception.Code
                });
        }
    }

    private sealed record ActorResolution(
        DefinitionActorContext? Actor,
        IResult? Failure);
}

public sealed record CreateTechnologyTaxonomyRequest(
    string Scope,
    string Kind,
    string Key,
    string Name,
    string? Description);

public sealed record CreateTechnologyRequest(
    string Scope,
    string StableKey,
    TechnologyDefinitionDraft Draft);

public sealed record CreateTechnologyVersionRequest(
    Guid ExpectedConcurrencyToken,
    TechnologyDefinitionDraft Draft);

public sealed record TechnologyConcurrencyRequest(
    Guid ExpectedConcurrencyToken);

public sealed record TechnologyArchiveRequest(
    Guid ExpectedConcurrencyToken,
    string? Reason);

public sealed record AddTechnologyOfferingRequest(
    string CloudEnvironment,
    string ServiceModel,
    string OfferingName,
    string Availability,
    string? MetadataJson);

public sealed record AddTechnologyConnectorCapabilityRequest(
    string ConnectorKey,
    string CapabilityKey,
    string CapabilityType,
    string Direction,
    string? MinimumEdition,
    string? MetadataJson);

public sealed record AddTechnologyMappingRequest(
    string MappingType,
    Guid TargetId,
    Guid? TargetVersionId,
    Guid? LogicalNodeId,
    string ReferenceMode,
    string? Notes);

public sealed record AddAssessmentTechnologyRequest(
    Guid TechnologyDefinitionId,
    Guid TechnologyDefinitionVersionId,
    Guid? TechnologyServiceOfferingId,
    string? ScopeReason,
    string? Notes);