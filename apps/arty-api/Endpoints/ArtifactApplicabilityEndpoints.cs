using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Definitions;
using Arty.Api.Services;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static partial class ArtifactApplicabilityEndpoints
{
    public static void MapArtifactApplicabilityEndpoints(
        this WebApplication app)
    {
        var catalog =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/artifact-applicability");

        catalog.MapGet(
                "/technologies",
                ListTechnologiesAsync)
            .RequirePermission(
                ArtyPermissions.Applicability.View);

        catalog.MapPost(
                "/technologies",
                CreateTechnologyAsync)
            .RequirePermission(
                ArtyPermissions.Applicability.ManageCatalog);

        catalog.MapGet(
                "/service-agreements",
                ListServiceAgreementsAsync)
            .RequirePermission(
                ArtyPermissions.Applicability.View);

        catalog.MapPost(
                "/service-agreements",
                CreateServiceAgreementAsync)
            .RequirePermission(
                ArtyPermissions.Applicability.ManageCatalog);

        catalog.MapGet(
                "/settings",
                GetSettingsAsync)
            .RequirePermission(
                ArtyPermissions.Applicability.View);

        catalog.MapPut(
                "/settings",
                UpdateSettingsAsync)
            .RequirePermission(
                ArtyPermissions.Applicability.ManageSettings);

        app.MapAssessmentArtifactScopeEndpoints();

        var assessment =
            app.MapGroup(
                "/api/organizations/{organizationId:guid}/assessments/{assessmentId:guid}/applicability");

        assessment.MapGet(
                "/technologies",
                ListAssessmentTechnologiesAsync)
            .RequirePermission(
                ArtyPermissions.Applicability.View);

        assessment.MapPut(
                "/technologies",
                ReplaceAssessmentTechnologiesAsync)
            .RequirePermission(
                ArtyPermissions.Applicability.ManageScope);

        assessment.MapGet(
                "/service-agreements",
                ListAssessmentServiceAgreementsAsync)
            .RequirePermission(
                ArtyPermissions.Applicability.View);

        assessment.MapPut(
                "/service-agreements",
                ReplaceAssessmentServiceAgreementsAsync)
            .RequirePermission(
                ArtyPermissions.Applicability.ManageScope);

    }

    private static async Task<IResult>
        ListTechnologiesAsync(
            Guid organizationId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactApplicabilityTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.ListTechnologiesAsync(
                    organizationId,
                    cancellationToken));
    }

    private static async Task<IResult>
        CreateTechnologyAsync(
            Guid organizationId,
            CreateApplicabilityCatalogEntryRequest request,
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
            new ArtifactApplicabilityTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.CreateTechnologyAsync(
                    new CreateApplicabilityCatalogEntryCommand(
                        organizationId,
                        request.SourceType,
                        request.StableKey,
                        request.Name,
                        request.Description,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        ListServiceAgreementsAsync(
            Guid organizationId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactApplicabilityTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.ListServiceAgreementsAsync(
                    organizationId,
                    cancellationToken));
    }

    private static async Task<IResult>
        CreateServiceAgreementAsync(
            Guid organizationId,
            CreateApplicabilityCatalogEntryRequest request,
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
            new ArtifactApplicabilityTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.CreateServiceAgreementAsync(
                    new CreateApplicabilityCatalogEntryCommand(
                        organizationId,
                        request.SourceType,
                        request.StableKey,
                        request.Name,
                        request.Description,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        GetSettingsAsync(
            Guid organizationId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactApplicabilityTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.GetSettingsAsync(
                    organizationId,
                    cancellationToken));
    }

    private static async Task<IResult>
        UpdateSettingsAsync(
            Guid organizationId,
            UpdateArtifactApplicabilitySettingsRequest request,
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
            new ArtifactApplicabilityTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.UpdateSettingsAsync(
                    new UpdateArtifactApplicabilitySettingsCommand(
                        organizationId,
                        request.RequireTechnologyAssociations,
                        request.RequireServiceAgreementAssociations,
                        request.ExpectedConcurrencyToken,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        ListAssessmentTechnologiesAsync(
            Guid organizationId,
            Guid assessmentId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactApplicabilityTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.ListAssessmentTechnologyScopeAsync(
                    assessmentId,
                    cancellationToken));
    }

    private static async Task<IResult>
        ReplaceAssessmentTechnologiesAsync(
            Guid organizationId,
            Guid assessmentId,
            ReplaceAssessmentTechnologyScopeRequest request,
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
            new ArtifactApplicabilityTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.ReplaceAssessmentTechnologyScopeAsync(
                    new ReplaceAssessmentTechnologyScopeCommand(
                        organizationId,
                        assessmentId,
                        request.ExpectedAssessmentConcurrencyToken,
                        request.Technologies,
                        actor.Actor),
                    cancellationToken));
    }

    private static async Task<IResult>
        ListAssessmentServiceAgreementsAsync(
            Guid organizationId,
            Guid assessmentId,
            TenantDbContextResolver resolver,
            CancellationToken cancellationToken)
    {
        await using var db =
            await resolver.CreateAsync(
                organizationId,
                cancellationToken);

        var service =
            new ArtifactApplicabilityTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.ListAssessmentServiceAgreementsAsync(
                    assessmentId,
                    cancellationToken));
    }

    private static async Task<IResult>
        ReplaceAssessmentServiceAgreementsAsync(
            Guid organizationId,
            Guid assessmentId,
            ReplaceAssessmentServiceAgreementsRequest request,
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
            new ArtifactApplicabilityTenantService(
                db);

        return await ExecuteAsync(
            () =>
                service.ReplaceAssessmentServiceAgreementsAsync(
                    new ReplaceAssessmentServiceAgreementsCommand(
                        organizationId,
                        assessmentId,
                        request.ExpectedAssessmentConcurrencyToken,
                        request.ServiceAgreementDefinitionIds,
                        request.ScopeReason,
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
            Func<Task<T>> operation)
    {
        try
        {
            return Results.Ok(
                await operation());
        }
        catch (
            ArtifactApplicabilityConcurrencyException
                exception)
        {
            return Results.Conflict(
                new
                {
                    error =
                        exception.Message
                });
        }
        catch (
            ArtifactApplicabilityValidationException
                exception)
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

public sealed record CreateApplicabilityCatalogEntryRequest(
    string SourceType,
    string StableKey,
    string Name,
    string? Description);

public sealed record UpdateArtifactApplicabilitySettingsRequest(
    bool RequireTechnologyAssociations,
    bool RequireServiceAgreementAssociations,
    Guid? ExpectedConcurrencyToken);

public sealed record ReplaceAssessmentTechnologyScopeRequest(
    Guid ExpectedAssessmentConcurrencyToken,
    IReadOnlyList<AssessmentTechnologyScopeSelection>
        Technologies);

public sealed record ReplaceAssessmentServiceAgreementsRequest(
    Guid ExpectedAssessmentConcurrencyToken,
    IReadOnlyList<Guid>
        ServiceAgreementDefinitionIds,
    string? ScopeReason);
