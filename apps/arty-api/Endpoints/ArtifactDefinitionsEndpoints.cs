using System.Text.Json;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Services;
using Arty.Application.Artifacts;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Endpoints;

public static class ArtifactDefinitionsEndpoints
{
    private static readonly JsonSerializerOptions
        JsonOptions =
            new()
            {
                PropertyNameCaseInsensitive =
                    true
            };

    public static void MapArtifactDefinitionsEndpoints(
        this WebApplication app)
    {
        var definitions =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/artifact-definitions");

        definitions.MapGet(
            "",
            GetDefinitionsAsync)
            .RequirePermission(
                ArtifactDefinitionPermissions.View);

        definitions.MapGet(
            "/{definitionId:guid}",
            GetDefinitionAsync)
            .RequirePermission(
                ArtifactDefinitionPermissions.View);

        definitions.MapGet(
            "/{definitionId:guid}/draft",
            GetDraftAsync)
            .RequirePermission(
                ArtifactDefinitionPermissions.Manage);

        definitions.MapGet(
            "/{definitionId:guid}/versions",
            GetVersionsAsync)
            .RequirePermission(
                ArtifactDefinitionPermissions.View);

        definitions.MapGet(
            "/{definitionId:guid}/versions/{versionId:guid}",
            GetVersionAsync)
            .RequirePermission(
                ArtifactDefinitionPermissions.View);
        definitions.MapGet(
            "/{definitionId:guid}/audit",
            GetAuditAsync)
            .RequirePermission(
                ArtifactDefinitionPermissions.View);

        definitions.MapPost(
            "",
            CreateAsync)
            .RequirePermission(
                ArtifactDefinitionPermissions.Manage);

        definitions.MapPut(
            "/{definitionId:guid}/draft",
            SaveDraftAsync)
            .RequirePermission(
                ArtifactDefinitionPermissions.Manage);

        definitions.MapPost(
            "/{definitionId:guid}/publish",
            PublishAsync)
            .RequirePermission(
                ArtifactDefinitionPermissions.Publish);
        definitions.MapGet(
            "/{definitionId:guid}/removal-plan",
            GetRemovalPlanAsync)
            .RequirePermission(
                ArtifactDefinitionPermissions.Manage);

        definitions.MapDelete(
            "/{definitionId:guid}",
            DeleteAsync)
            .RequirePermission(
                ArtifactDefinitionPermissions.Manage);

        definitions.MapPost(
            "/{definitionId:guid}/retire",
            RetireAsync)
            .RequirePermission(
                ArtifactDefinitionPermissions.Manage);

        var requirements =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/artifact-requirements");

        requirements.MapGet(
            "",
            GetRequirementsAsync)
            .RequirePermission(
                ArtifactDefinitionPermissions.View);

        requirements.MapGet(
            "/relationships",
            GetRelationshipsAsync)
            .RequirePermission(
                ArtifactDefinitionPermissions.View);

        requirements.MapPost(
            "/materialize",
            MaterializeAsync)
            .RequirePermission(
                ArtifactDefinitionPermissions.Manage);
    }

    private static async Task<IResult>
        GetDefinitionsAsync(
            Guid organizationId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var items =
            await db.ArtifactDefinitions
                .AsNoTracking()
                .OrderBy(x => x.Key)
                .Select(
                    x =>
                        new
                        {
                            x.Id,
                            x.Key,
                            x.SourceType,
                            x.SourceOrganizationId,
                            x.Status,
                            x.CurrentPublishedVersionNumber,
                            x.DraftBaseVersionNumber,
                            x.ConcurrencyToken,
                            x.CreatedAtUtc,
                            x.UpdatedAtUtc
                        })
                .ToListAsync(
                    cancellationToken);

        return Results.Ok(
            items);
    }

    private static async Task<IResult>
        GetDefinitionAsync(
            Guid organizationId,
            Guid definitionId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var definition =
            await db.ArtifactDefinitions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == definitionId,
                    cancellationToken);

        return definition is null
            ? Results.NotFound()
            : Results.Ok(definition);
    }

    private static async Task<IResult>
        GetDraftAsync(
            Guid organizationId,
            Guid definitionId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var definition =
            await db.ArtifactDefinitions
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == definitionId,
                    cancellationToken);

        if (definition is null)
        {
            return Results.NotFound();
        }

        if (string.IsNullOrWhiteSpace(
                definition.DraftDefinitionJson))
        {
            return Results.NotFound();
        }

        var draft =
            JsonSerializer.Deserialize<
                ArtifactDefinitionDraft>(
                    definition.DraftDefinitionJson,
                    JsonOptions);

        return draft is null
            ? Results.Problem(
                "Stored Artifact Definition draft is invalid.")
            : Results.Ok(
                new
                {
                    definition.Id,
                    definition.DraftBaseVersionNumber,
                    definition.ConcurrencyToken,
                    Draft =
                        draft
                });
    }

    private static async Task<IResult>
        GetVersionsAsync(
            Guid organizationId,
            Guid definitionId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var versions =
            await db.ArtifactDefinitionVersions
                .AsNoTracking()
                .Where(
                    x =>
                        x.ArtifactDefinitionId ==
                            definitionId)
                .OrderByDescending(
                    x => x.VersionNumber)
                .Select(
                    x =>
                        new
                        {
                            x.Id,
                            x.VersionNumber,
                            x.Name,
                            x.ArtifactType,
                            x.RequirementLevel,
                            x.CollectionMethod,
                            x.Fingerprint,
                            x.EffectiveFromUtc,
                            x.EffectiveToUtc,
                            x.PublishedByUserId,
                            x.PublishedAtUtc
                        })
                .ToListAsync(
                    cancellationToken);

        return Results.Ok(
            versions);
    }

    private static async Task<IResult>
        GetVersionAsync(
            Guid organizationId,
            Guid definitionId,
            Guid versionId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var version =
            await db.ArtifactDefinitionVersions
                .AsNoTracking()
                .Include(
                    x => x.FrameworkMappings)
                .Include(
                    x => x.Relationships)
                .SingleOrDefaultAsync(
                    x =>
                        x.Id == versionId &&
                        x.ArtifactDefinitionId ==
                            definitionId,
                    cancellationToken);

        if (version is null)
        {
            return Results.NotFound();
        }

        var draft =
            new ArtifactDefinitionDraft(
                version.Name,
                version.Description,
                version.ArtifactType,
                version.RequirementLevel,
                version.CollectionMethod,
                version.CollectionInstructions,
                version.ExpectedEvidenceMetadataJson,
                version.CustomFieldSchemaRegistryId,
                version.CustomFieldSchemaVersionNumber,
                version.ArtimationDefinitionId,
                version.ArtimationVersionId,
                version.EffectiveFromUtc,
                version.EffectiveToUtc,
                version.FrameworkMappings
                    .OrderBy(
                        x => x.FrameworkId)
                    .ThenBy(
                        x => x.FrameworkVersionId)
                    .ThenBy(
                        x => x.LogicalNodeId)
                    .Select(
                        x =>
                            new ArtifactDefinitionFrameworkMappingInput(
                                x.FrameworkId,
                                x.FrameworkVersionId,
                                x.LogicalNodeId,
                                x.MappingScope))
                    .ToList(),
                version.Relationships
                    .OrderBy(
                        x => x.RelationshipType)
                    .ThenBy(
                        x => x.TargetId)
                    .Select(
                        x =>
                            new ArtifactDefinitionRelationshipInput(
                                x.RelationshipType,
                                x.TargetId,
                                x.ReferenceMode,
                                x.TargetVersionId,
                                x.LogicalNodeId))
                    .ToList());

        return Results.Ok(
            new
            {
                version.Id,
                version.ArtifactDefinitionId,
                version.VersionNumber,
                version.Fingerprint,
                version.PublishedByUserId,
                version.PublishedAtUtc,
                Draft = draft
            });
    }
    private static async Task<IResult>
        GetAuditAsync(
            Guid organizationId,
            Guid definitionId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var events =
            await db.ArtifactDefinitionAuditEvents
                .AsNoTracking()
                .Where(
                    x =>
                        x.ArtifactDefinitionId ==
                            definitionId)
                .OrderByDescending(
                    x => x.OccurredAtUtc)
                .ToListAsync(
                    cancellationToken);

        return Results.Ok(
            events);
    }

    private static async Task<IResult>
        GetRequirementsAsync(
            Guid organizationId,
            Guid assessmentId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var items =
            await db.AssessmentArtifactRequirements
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId)
                .OrderBy(x => x.Name)
                .ToListAsync(
                    cancellationToken);

        return Results.Ok(
            items);
    }

    private static async Task<IResult>
        GetRelationshipsAsync(
            Guid organizationId,
            Guid assessmentId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var items =
            await db.AssessmentArtifactRelationships
                .AsNoTracking()
                .Where(
                    x =>
                        x.AssessmentId ==
                            assessmentId)
                .OrderBy(
                    x => x.RelationshipType)
                .ThenBy(
                    x => x.ResolvedTargetId)
                .Select(
                    x =>
                        new
                        {
                            x.Id,
                            x.AssessmentArtifactRequirementId,
                            x.ArtifactDefinitionVersionId,
                            x.SourceDefinitionRelationshipId,
                            x.RelationshipType,
                            x.ReferenceMode,
                            x.TargetId,
                            x.TargetVersionId,
                            x.LogicalNodeId,
                            x.ResolvedTargetId,
                            x.ResolvedTargetVersionId,
                            x.WasReplacementResolved,
                            x.ResolvedAtUtc,
                            x.CreatedAtUtc
                        })
                .ToListAsync(
                    cancellationToken);

        return Results.Ok(
            items);
    }
    private static async Task<IResult>
        CreateAsync(
            Guid organizationId,
            CreateArtifactDefinitionRequest request,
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
            new ArtifactDefinitionTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.CreateAsync(
                    new CreateArtifactDefinitionCommand(
                        organizationId,
                        request.Key,
                        request.SourceType,
                        request.SourceOrganizationId,
                        actor.Actor),
                    cancellationToken),

            result =>
                Results.Created(
                    $"/api/organizations/{organizationId}/artifact-definitions/{result.Id}",
                    result));
    }

    private static async Task<IResult>
        SaveDraftAsync(
            Guid organizationId,
            Guid definitionId,
            SaveArtifactDefinitionDraftRequest request,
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
            new ArtifactDefinitionTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.SaveDraftAsync(
                    new SaveArtifactDefinitionDraftCommand(
                        definitionId,
                        request.ExpectedConcurrencyToken,
                        request.Draft,
                        actor.Actor),
                    cancellationToken),

            Results.Ok);
    }

    private static async Task<IResult>
        PublishAsync(
            Guid organizationId,
            Guid definitionId,
            ArtifactDefinitionConcurrencyRequest request,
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
            new ArtifactDefinitionTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.PublishAsync(
                    new PublishArtifactDefinitionCommand(
                        definitionId,
                        request.ExpectedConcurrencyToken,
                        actor.Actor,
                        organizationId),
                    cancellationToken),

            Results.Ok);
    }
    private static async Task<IResult>
        GetRemovalPlanAsync(
            Guid organizationId,
            Guid definitionId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactDefinitionTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.GetRemovalPlanAsync(
                    definitionId,
                    cancellationToken),
            Results.Ok);
    }

    private static async Task<IResult>
        DeleteAsync(
            Guid organizationId,
            Guid definitionId,
            Guid expectedConcurrencyToken,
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
            new ArtifactDefinitionTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.DeleteUnusedDraftAsync(
                    new DeleteArtifactDefinitionCommand(
                        definitionId,
                        expectedConcurrencyToken,
                        actor.Actor),
                    cancellationToken),
            Results.Ok);
    }

    private static async Task<IResult>
        RetireAsync(
            Guid organizationId,
            Guid definitionId,
            ArtifactDefinitionConcurrencyRequest request,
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
            new ArtifactDefinitionTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.RetireAsync(
                    new RetireArtifactDefinitionCommand(
                        definitionId,
                        request.ExpectedConcurrencyToken,
                        actor.Actor),
                    cancellationToken),

            Results.Ok);
    }

    private static async Task<IResult>
        MaterializeAsync(
            Guid organizationId,
            Guid assessmentId,
            MaterializeArtifactRequirementsRequest request,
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
            new ArtifactDefinitionTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.MaterializeAssessmentRequirementsAsync(
                    new MaterializeArtifactRequirementsCommand(
                        assessmentId,
                        request.FrameworkVersionId,
                        request.EffectiveAtUtc ??
                            DateTime.UtcNow,
                        actor.Actor,
                        organizationId),
                    cancellationToken),

            Results.Ok);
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

        if (!DefinitionSchemaActorContextFactory
            .TryCreate(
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
            Func<Task<T>> operation,
            Func<T, IResult> success)
    {
        try
        {
            return success(
                await operation());
        }
        catch (ArtifactDefinitionNotFoundException)
        {
            return Results.NotFound();
        }
        catch (
            ArtifactDefinitionConcurrencyException exception)
        {
            return Results.Conflict(
                new
                {
                    error =
                        exception.Message
                });
        }
        catch (
            ArtifactDefinitionOperationValidationException exception)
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

    private sealed record ActorResolution(
        DefinitionActorContext? Actor,
        IResult? Failure);
}

public sealed record CreateArtifactDefinitionRequest(
    string Key,
    string SourceType,
    Guid? SourceOrganizationId);

public sealed record SaveArtifactDefinitionDraftRequest(
    Guid ExpectedConcurrencyToken,
    ArtifactDefinitionDraft Draft);

public sealed record ArtifactDefinitionConcurrencyRequest(
    Guid ExpectedConcurrencyToken);

public sealed record MaterializeArtifactRequirementsRequest(
    Guid FrameworkVersionId,
    DateTime? EffectiveAtUtc);