using System.Text.Json.Serialization;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Security;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Endpoints;

public static class ArtimationRecipeEndpoints
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record CreateRecipeRequest(string Key, string SourceType);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record DraftRequest(Guid ExpectedConcurrencyToken, ArtimationRecipeDraft Draft);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record ConcurrencyRequest(Guid ExpectedConcurrencyToken);

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record TestPlanRequest(Guid ExpectedConcurrencyToken, string Mode, string? NodeId);
    public static void MapArtimationRecipeEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/organizations/{organizationId:guid}/artimation/recipes")
            .EnforceTargetOrganizationBoundary();
        group.MapGet("/capabilities", async (Guid organizationId, ICurrentSecurityContext security, CancellationToken ct) =>
        {
            try { return (IResult)Results.Ok(ArtimationRecipeAuthoringCatalog.Read(await security.GetCurrentAsync(ct), organizationId)); }
            catch (UnauthorizedAccessException) { return Results.Problem(statusCode:403,title:"artimation.recipe.authoring_forbidden"); }
        }).RequirePermission(P.Automation.View);
        group.MapGet("", ListAsync).RequirePermission(P.Automation.View);
        group.MapGet("/{recipeId:guid}", GetAsync).RequirePermission(P.Automation.View);
        group.MapGet("/{recipeId:guid}/draft", DraftAsync).RequirePermission(P.Automation.View);
        group.MapGet("/{recipeId:guid}/versions", VersionsAsync).RequirePermission(P.Automation.View);
        group.MapGet("/{recipeId:guid}/versions/{versionId:guid}", VersionAsync).RequirePermission(P.Automation.View);
        group.MapPost("", CreateAsync).RequirePermission(P.Automation.Edit);
        group.MapPut("/{recipeId:guid}/draft", SaveAsync).RequirePermission(P.Automation.Edit);
        group.MapPut("/{recipeId:guid}/draft/checkpoint", CheckpointAsync).RequirePermission(P.Automation.Edit);
        group.MapPost("/{recipeId:guid}/validate", ValidateAsync).RequirePermission(P.Validation.Manage);
        group.MapPost("/{recipeId:guid}/test-plans", TestPlanAsync).RequirePermission(P.Validation.Test);
        group.MapPost("/{recipeId:guid}/publish", PublishAsync).RequirePermission(P.Automation.Publish);
        group.MapPost("/{recipeId:guid}/retire", RetireAsync).RequirePermission(P.Automation.Deactivate);
    }
    private static Task<IResult> ListAsync(Guid organizationId, int? skip, int? take, string? query, string? status, string? sort,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, IArtimationScriptContentProtector protector, CancellationToken ct) =>
        WithServiceAsync(organizationId, P.Automation.View, resolver, security, protector, ct,
            (service, actor) => service.ListWorkspaceAsync(organizationId, actor, skip ?? 0, take ?? 25, query, status, sort ?? "key", ct));
    private static Task<IResult> GetAsync(Guid organizationId, Guid recipeId, TenantDbContextResolver resolver,
        ICurrentSecurityContext security, IArtimationScriptContentProtector protector, CancellationToken ct) =>
        WithServiceAsync(organizationId, P.Automation.View, resolver, security, protector, ct,
            (service, actor) => service.GetWorkspaceAsync(organizationId, recipeId, actor, ct));
    private static Task<IResult> DraftAsync(Guid organizationId, Guid recipeId, TenantDbContextResolver resolver,
        ICurrentSecurityContext security, IArtimationScriptContentProtector protector, CancellationToken ct) =>
        WithServiceAsync(organizationId, P.Automation.View, resolver, security, protector, ct,
            async (service, actor) => (await service.GetWorkspaceAsync(organizationId, recipeId, actor, ct)).Draft);
    private static Task<IResult> VersionsAsync(Guid organizationId, Guid recipeId, int? skip, int? take,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, IArtimationScriptContentProtector protector, CancellationToken ct) =>
        WithServiceAsync(organizationId, P.Automation.View, resolver, security, protector, ct,
            (service, actor) => service.ListWorkspaceVersionsAsync(organizationId, recipeId, actor, skip ?? 0, take ?? 25, ct));
    private static Task<IResult> VersionAsync(Guid organizationId, Guid recipeId, Guid versionId, TenantDbContextResolver resolver,
        ICurrentSecurityContext security, IArtimationScriptContentProtector protector, CancellationToken ct) =>
        WithServiceAsync(organizationId, P.Automation.View, resolver, security, protector, ct,
            (service, actor) => service.GetWorkspaceVersionAsync(organizationId, recipeId, versionId, actor, ct));
    private static Task<IResult> CreateAsync(Guid organizationId, CreateRecipeRequest request, TenantDbContextResolver resolver,
        ICurrentSecurityContext security, IArtimationScriptContentProtector protector, CancellationToken ct) =>
        WithServiceAsync(organizationId, P.Automation.Edit, resolver, security, protector, ct,
            (service, actor) => service.CreateAsync(new(request.Key, request.SourceType, organizationId, organizationId, actor), ct));
    private static Task<IResult> SaveAsync(Guid organizationId, Guid recipeId, DraftRequest request, TenantDbContextResolver resolver,
        ICurrentSecurityContext security, IArtimationScriptContentProtector protector, CancellationToken ct) =>
        WithServiceAsync(organizationId, P.Automation.Edit, resolver, security, protector, ct,
            async (service, actor) => { await service.GetWorkspaceAsync(organizationId, recipeId, actor, ct);
                return await service.SaveDraftAsync(new(recipeId, request.ExpectedConcurrencyToken, request.Draft, actor), ct); });
    private static Task<IResult> CheckpointAsync(Guid organizationId, Guid recipeId, DraftRequest request,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, IArtimationScriptContentProtector protector,
        CancellationToken ct) => WithServiceAsync(organizationId, P.Automation.Edit, resolver, security, protector, ct,
            (service, actor) => service.SaveAuthoringCheckpointAsync(organizationId, recipeId,
                request.ExpectedConcurrencyToken, request.Draft, actor, ct));
    private static Task<IResult> TestPlanAsync(Guid organizationId, Guid recipeId, TestPlanRequest request,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, IArtimationScriptContentProtector protector,
        CancellationToken ct) => WithServiceAsync(organizationId, P.Validation.Test, resolver, security, protector, ct,
            (service, actor) => service.PrepareWorkspaceTestPlanAsync(organizationId, recipeId,
                request.ExpectedConcurrencyToken, request.Mode, request.NodeId, actor, ct));
    private static Task<IResult> ValidateAsync(Guid organizationId, Guid recipeId, DraftRequest request, TenantDbContextResolver resolver,
        ICurrentSecurityContext security, IArtimationScriptContentProtector protector, CancellationToken ct) =>
        WithServiceAsync(organizationId, P.Validation.Manage, resolver, security, protector, ct,
            (service, actor) => service.ValidateWorkspaceDraftAsync(organizationId, recipeId, request.ExpectedConcurrencyToken, request.Draft, actor, ct));
    private static Task<IResult> PublishAsync(Guid organizationId, Guid recipeId, ConcurrencyRequest request, TenantDbContextResolver resolver,
        ICurrentSecurityContext security, IArtimationScriptContentProtector protector, CancellationToken ct) =>
        WithServiceAsync(organizationId, P.Automation.Publish, resolver, security, protector, ct,
            async (service, actor) => { await service.GetWorkspaceAsync(organizationId, recipeId, actor, ct);
                return await service.PublishAsync(new(recipeId, request.ExpectedConcurrencyToken, actor), ct); });
    private static Task<IResult> RetireAsync(Guid organizationId, Guid recipeId, ConcurrencyRequest request, TenantDbContextResolver resolver,
        ICurrentSecurityContext security, IArtimationScriptContentProtector protector, CancellationToken ct) =>
        WithServiceAsync(organizationId, P.Automation.Deactivate, resolver, security, protector, ct,
            async (service, actor) => { await service.GetWorkspaceAsync(organizationId, recipeId, actor, ct);
                return await service.RetireAsync(new(recipeId, request.ExpectedConcurrencyToken, actor), ct); });

    private static async Task<IResult> WithServiceAsync<T>(Guid owner, string permission, TenantDbContextResolver resolver,
        ICurrentSecurityContext security, IArtimationScriptContentProtector protector, CancellationToken ct,
        Func<ArtimationRecipeTenantService, ArtimationActorContext, Task<T>> operation)
    {
        try
        {
            var actor = ArtimationRecipeWorkspaceAuthority.RequireOwner(await security.GetCurrentAsync(ct), owner, permission);
            await using var db = await resolver.CreateAsync(owner, ct);
            return Results.Ok(await operation(new(db, protector), actor));
        }
        catch (UnauthorizedAccessException) { return Results.Problem(statusCode:403, title:"artimation.recipe.forbidden"); }
        catch (ArtimationNotFoundException) { return Results.Problem(statusCode:404, title:"artimation.recipe.not_found"); }
        catch (ArtimationConcurrencyException) { return Results.Problem(statusCode:409, title:"artimation.recipe.concurrency"); }
        catch (ArtimationValidationException error) { return Results.Problem(statusCode:400, title:error.Code, detail:error.Message); }
        catch (ArtimationPolicyException error) { return Results.Problem(statusCode:409, title:error.Code, detail:error.Message); }
        catch (ArtimationScriptProtectionException error) { return Results.Problem(statusCode:error.StatusCode, title:error.Code); }
    }
}
