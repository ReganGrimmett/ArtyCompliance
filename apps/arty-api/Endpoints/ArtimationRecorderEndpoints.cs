using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class ArtimationRecorderEndpoints
{
    public sealed record StartRequest(Guid RequestId, Guid ExpectedRecipeConcurrencyToken,
        Guid ConnectionId, Guid ConnectionVersionId);
    public sealed record AppendRequest(Guid ExpectedConcurrencyToken, ArtimationRecordedAction Action);
    public sealed record ConcurrencyRequest(Guid ExpectedConcurrencyToken);

    public static void MapArtimationRecorderEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/organizations/{organizationId:guid}/artimation/recipes/{recipeDefinitionId:guid}/recordings")
            .EnforceTargetOrganizationBoundary();
        group.MapPost("/{sessionId:guid}/live", EnableLiveAsync).RequirePermission(ArtyPermissions.Artimation.Automation.Edit)
            .RequirePermission(ArtyPermissions.Artimation.Validation.Test);
        group.MapPost("/{sessionId:guid}/live/commands", QueueLiveAsync).RequirePermission(ArtyPermissions.Artimation.Automation.Edit)
            .RequirePermission(ArtyPermissions.Artimation.Validation.Test);
        group.MapGet("/{sessionId:guid}/live", GetLiveAsync).RequirePermission(ArtyPermissions.Artimation.Automation.View);
        group.MapPost("", StartAsync).RequirePermission(ArtyPermissions.Artimation.Automation.Edit)
            .RequirePermission(ArtyPermissions.Artimation.Validation.Test);
        group.MapGet("/{sessionId:guid}", GetAsync).RequirePermission(ArtyPermissions.Artimation.Automation.View);
        group.MapPost("/{sessionId:guid}/actions", AppendAsync).RequirePermission(ArtyPermissions.Artimation.Automation.Edit)
            .RequirePermission(ArtyPermissions.Artimation.Validation.Test);
        group.MapPost("/{sessionId:guid}/complete", CompleteAsync).RequirePermission(ArtyPermissions.Artimation.Automation.Edit)
            .RequirePermission(ArtyPermissions.Artimation.Validation.Test);
        group.MapPost("/{sessionId:guid}/cancel", CancelAsync).RequirePermission(ArtyPermissions.Artimation.Automation.Edit);
    }

    private static Task<IResult> EnableLiveAsync(Guid organizationId,Guid recipeDefinitionId,Guid sessionId,ConcurrencyRequest request,
        TenantDbContextResolver resolver,ICurrentSecurityContext security,CancellationToken ct)=>
        WithServiceAsync(organizationId,recipeDefinitionId,sessionId,ArtyPermissions.Artimation.Automation.Edit,true,resolver,security,ct,
            (service,actor)=>service.EnableLiveAsync(sessionId,request.ExpectedConcurrencyToken,actor,ct));
    private static Task<IResult> QueueLiveAsync(Guid organizationId,Guid recipeDefinitionId,Guid sessionId,ArtimationLiveRecordingQueueRequest request,
        TenantDbContextResolver resolver,ICurrentSecurityContext security,IArtimationScriptContentProtector protector,CancellationToken ct)=>
        WithServiceAsync(organizationId,recipeDefinitionId,sessionId,ArtyPermissions.Artimation.Automation.Edit,true,resolver,security,ct,
            (service,actor)=>service.QueueLiveAsync(sessionId,request,actor,protector,ct));
    private static Task<IResult> GetLiveAsync(HttpContext http,Guid organizationId,Guid recipeDefinitionId,Guid sessionId,
        TenantDbContextResolver resolver,ICurrentSecurityContext security,IArtimationScriptContentProtector protector,CancellationToken ct)
    {
        http.Response.Headers.CacheControl="no-store";
        return WithServiceAsync(organizationId,recipeDefinitionId,sessionId,ArtyPermissions.Artimation.Automation.View,true,resolver,security,ct,
            (service,actor)=>service.GetLiveAsync(sessionId,actor,protector,ct));
    }
    private static Task<IResult> StartAsync(Guid organizationId, Guid recipeDefinitionId, StartRequest request,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, recipeDefinitionId, null, ArtyPermissions.Artimation.Automation.Edit, true,
            resolver, security, cancellationToken, (service, actor) => service.StartAsync(new(
                request.RequestId, recipeDefinitionId, request.ExpectedRecipeConcurrencyToken,
                request.ConnectionId, request.ConnectionVersionId, actor), cancellationToken));

    private static Task<IResult> GetAsync(Guid organizationId, Guid recipeDefinitionId, Guid sessionId,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, recipeDefinitionId, sessionId, ArtyPermissions.Artimation.Automation.View, false,
            resolver, security, cancellationToken, (service, actor) => service.GetAsync(sessionId, actor, cancellationToken));

    private static Task<IResult> AppendAsync(Guid organizationId, Guid recipeDefinitionId, Guid sessionId, AppendRequest request,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, recipeDefinitionId, sessionId, ArtyPermissions.Artimation.Automation.Edit, true,
            resolver, security, cancellationToken, (service, actor) => service.AppendAsync(
                sessionId, request.ExpectedConcurrencyToken, request.Action, actor, cancellationToken));

    private static Task<IResult> CompleteAsync(Guid organizationId, Guid recipeDefinitionId, Guid sessionId, ConcurrencyRequest request,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, recipeDefinitionId, sessionId, ArtyPermissions.Artimation.Automation.Edit, true,
            resolver, security, cancellationToken, (service, actor) => service.CompleteAsync(
                sessionId, request.ExpectedConcurrencyToken, actor, cancellationToken));

    private static Task<IResult> CancelAsync(Guid organizationId, Guid recipeDefinitionId, Guid sessionId, ConcurrencyRequest request,
        TenantDbContextResolver resolver, ICurrentSecurityContext security, CancellationToken cancellationToken) =>
        WithServiceAsync(organizationId, recipeDefinitionId, sessionId, ArtyPermissions.Artimation.Automation.Edit, false,
            resolver, security, cancellationToken, (service, actor) => service.CancelAsync(
                sessionId, request.ExpectedConcurrencyToken, actor, cancellationToken));

    private static async Task<IResult> WithServiceAsync<T>(Guid organizationId, Guid recipeDefinitionId, Guid? sessionId,
        string permission, bool runtime, TenantDbContextResolver resolver, ICurrentSecurityContext security,
        CancellationToken cancellationToken, Func<ArtimationRecorderTenantService, ArtimationActorContext,
            Task<T>> operation)
    {
        try
        {
            var actor = ArtimationRecorderAuthority.RequireOwner(await security.GetCurrentAsync(cancellationToken),
                organizationId, permission, runtime);
            await using var db = await resolver.CreateAsync(organizationId, cancellationToken);
            var service = new ArtimationRecorderTenantService(db);
            if (sessionId.HasValue)
            {
                var state = await service.GetAsync(sessionId.Value, actor, cancellationToken);
                if (state.Context.RecipeDefinitionId != recipeDefinitionId)
                    throw new ArtimationNotFoundException("Recording is unavailable for this Recipe.");
            }
            return Results.Ok(await operation(service, actor));
        }
        catch (UnauthorizedAccessException)
        {
            return Results.Problem(statusCode: StatusCodes.Status403Forbidden,
                title: "artimation.recording.forbidden", detail: "Recording is unavailable in this owner/permission context.");
        }
        catch (ArtimationNotFoundException)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound,
                title: "artimation.recording.not_found", detail: "Recording or Recipe is unavailable in this context.");
        }
        catch (ArtimationConcurrencyException)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict,
                title: "artimation.recording.concurrency", detail: "Recording, Recipe or Connection changed; reload before continuing.");
        }
        catch (ArtimationValidationException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest,
                title: exception.Code, detail: "Recording context or action is invalid or unavailable.");
        }
        catch (System.Text.Json.JsonException)
        {
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest,
                title: "artimation.recording.invalid", detail: "Recording input is invalid.");
        }
        catch (ArtimationPolicyException exception)
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict,
                title: exception.Code, detail: "Recording is unavailable under the current authoring policy.");
        }
    }
}