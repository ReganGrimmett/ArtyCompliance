using System.Text.Json;
using System.Text.Json.Serialization;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Services;
using Arty.Api.Services.Artimation;
using Arty.Application.Artifacts;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Endpoints;

public static class ArtimationAutomationWorkspaceEndpoints
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record CreateRequest(string Key,string SourceType,ArtifactDefinitionDraft Draft);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record DraftRequest(Guid ExpectedConcurrencyToken,ArtifactDefinitionDraft Draft);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record TokenRequest(Guid ExpectedConcurrencyToken);
    public static void MapArtimationAutomationWorkspaceEndpoints(this WebApplication app)
    {
        var group=app.MapGroup("/api/organizations/{organizationId:guid}/artimation/automations").EnforceTargetOrganizationBoundary();
        group.MapGet("/drafts",DraftsAsync).RequirePermission(P.Automation.Edit).RequirePermission(ArtifactDefinitionPermissions.Manage);
        group.MapGet("/{definitionId:guid}/draft",GetDraftAsync).RequirePermission(P.Automation.Edit).RequirePermission(ArtifactDefinitionPermissions.Manage);
        // Separate from the retired legacy Name/Trigger/Runner creation contract.
        group.MapPost("/drafts", () => Results.Problem(statusCode:409, title:"artimation.automation.artifact_context_required", detail:"Create an Artifact automation from an existing Artifact Automation tab.")).RequirePermission(P.Automation.Edit).RequirePermission(ArtifactDefinitionPermissions.Manage);
        group.MapPut("/{definitionId:guid}/draft",SaveAsync).RequirePermission(P.Automation.Edit).RequirePermission(ArtifactDefinitionPermissions.Manage);
        group.MapPost("/{definitionId:guid}/publish",PublishAsync).RequirePermission(P.Automation.Publish)
            .RequirePermission(ArtifactDefinitionPermissions.Manage).RequirePermission(ArtifactDefinitionPermissions.Publish);
        group.MapPost("/{definitionId:guid}/retire",RetireAsync).RequirePermission(P.Automation.Deactivate).RequirePermission(ArtifactDefinitionPermissions.Manage);
    }
    private static Task<IResult> DraftsAsync(Guid organizationId,int? skip,int? take,string? query,TenantDbContextResolver resolver,
        ICurrentSecurityContext security,IArtimationConnectionRuntimeTenantScopeFactory sources,CancellationToken ct)=>
        WithAsync(organizationId,P.Automation.Edit,resolver,security,sources,ct,(service,current)=>service.DraftsAsync(organizationId,current,skip??0,take??25,query,ct));
    private static Task<IResult> GetDraftAsync(Guid organizationId,Guid definitionId,TenantDbContextResolver resolver,
        ICurrentSecurityContext security,IArtimationConnectionRuntimeTenantScopeFactory sources,CancellationToken ct)=>
        WithAsync(organizationId,P.Automation.Edit,resolver,security,sources,ct,(service,current)=>service.GetDraftAsync(organizationId,definitionId,current,ct));
    private static Task<IResult> CreateAsync(Guid organizationId,CreateRequest request,TenantDbContextResolver resolver,
        ICurrentSecurityContext security,IArtimationConnectionRuntimeTenantScopeFactory sources,CancellationToken ct)=>
        WithAsync(organizationId,P.Automation.Edit,resolver,security,sources,ct,(service,current)=>service.CreateAsync(organizationId,request.Key,request.SourceType,request.Draft,current,ct));
    private static Task<IResult> SaveAsync(Guid organizationId,Guid definitionId,DraftRequest request,TenantDbContextResolver resolver,
        ICurrentSecurityContext security,IArtimationConnectionRuntimeTenantScopeFactory sources,CancellationToken ct)=>
        WithAsync(organizationId,P.Automation.Edit,resolver,security,sources,ct,(service,current)=>service.SaveAsync(organizationId,definitionId,request.ExpectedConcurrencyToken,request.Draft,current,ct));
    private static Task<IResult> PublishAsync(Guid organizationId,Guid definitionId,TokenRequest request,TenantDbContextResolver resolver,
        ICurrentSecurityContext security,IArtimationConnectionRuntimeTenantScopeFactory sources,CancellationToken ct)=>
        WithAsync(organizationId,P.Automation.Publish,resolver,security,sources,ct,(service,current)=>service.PublishAsync(organizationId,definitionId,request.ExpectedConcurrencyToken,current,ct));
    private static Task<IResult> RetireAsync(Guid organizationId,Guid definitionId,TokenRequest request,TenantDbContextResolver resolver,
        ICurrentSecurityContext security,IArtimationConnectionRuntimeTenantScopeFactory sources,CancellationToken ct)=>
        WithAsync(organizationId,P.Automation.Deactivate,resolver,security,sources,ct,(service,current)=>service.RetireAsync(organizationId,definitionId,request.ExpectedConcurrencyToken,current,ct));
    private static async Task<IResult> WithAsync<T>(Guid target,string permission,TenantDbContextResolver resolver,ICurrentSecurityContext security,
        IArtimationConnectionRuntimeTenantScopeFactory sources,CancellationToken ct,Func<ArtimationAutomationWorkspaceService,ActiveSecurityContext,Task<T>> operation)
    {
        try
        {
            var current=await security.GetCurrentAsync(ct);if(current is null)return Results.Unauthorized();
            ArtimationAutomationWorkspaceService.RequireMutation(current,target,permission);
            await using var db=await resolver.CreateAsync(target,ct);
            // Only the authenticated delegated Actor's owner database may prove Provider bindings.
            // It supplies internal exact-reference validation; no source recipe payload is exposed.
            await using var owner=current.AccessPath==AccessPath.ProviderDelegated?await sources.OpenAsync(current.ActorOrganizationId!.Value,ct):null;
            return Results.Ok(await operation(new(db,owner?.Db),current));
        }
        catch(UnauthorizedAccessException){return Results.Problem(statusCode:403,title:"artimation.automation.forbidden");}
        catch(ArtimationNotFoundException){return Results.Problem(statusCode:404,title:"artimation.automation.not_found");}
        catch(ArtifactDefinitionConcurrencyException){return Results.Problem(statusCode:409,title:"artimation.automation.concurrency");}
        catch(ArtifactDefinitionOperationValidationException){return Results.Problem(statusCode:400,title:"artimation.automation.draft_invalid");}
        catch(ArtimationPolicyException error){return Results.Problem(statusCode:409,title:error.Code);}
        catch(JsonException){return Results.Problem(statusCode:409,title:"artimation.automation.stored_draft_invalid");}
        catch(InvalidOperationException){return Results.Problem(statusCode:409,title:"artimation.automation.operation_invalid");}
    }
}