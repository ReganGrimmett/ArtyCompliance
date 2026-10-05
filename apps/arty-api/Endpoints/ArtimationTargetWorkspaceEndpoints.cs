using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services;
using Arty.Application.Security;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Endpoints;

public static class ArtimationTargetWorkspaceEndpoints
{
    public static void MapArtimationTargetWorkspaceEndpoints(this WebApplication app)
    {
        var group=app.MapGroup("/api/organizations/{organizationId:guid}/artimation").EnforceTargetOrganizationBoundary();
        group.MapGet("/automations",AutomationsAsync).RequirePermission(P.Automation.View).RequirePermission(ArtyPermissions.Artifact.View);
        group.MapGet("/automations/{definitionId:guid}/versions/{versionId:guid}",AutomationAsync)
            .RequirePermission(P.Automation.View).RequirePermission(ArtyPermissions.Artifact.View);
        group.MapGet("/overview",OverviewAsync).RequirePermission(P.Automation.View).RequirePermission(ArtyPermissions.Artifact.View);
        group.MapGet("/evidence-freshness",FreshnessAsync).RequirePermission(P.Evidence.View).RequirePermission(ArtyPermissions.Artifact.View);
        group.MapGet("/target-coverage",CoverageAsync).RequirePermission(P.Automation.View).RequirePermission(P.Evidence.View)
            .RequirePermission(ArtyPermissions.Artifact.View).RequirePermission(ArtyPermissions.Assessment.View);
        // The legacy Name/Trigger/Runner POST never persisted an automation.
        // Existing governed Artifact Definition mutations are the canonical path.
        group.MapPost("/automations",()=>Results.Problem(statusCode:410,title:"artimation.automation.legacy_creation_removed",
            detail:"Configure an exact Recipe binding through the governed Artifact Definition draft and publication APIs."))
            .RequirePermission(P.Automation.Edit);
    }
    private static Task<IResult> AutomationsAsync(Guid organizationId,int? skip,int? take,string? query,string? status,string? sort,
        TenantDbContextResolver resolver,ICurrentSecurityContext security,CancellationToken ct)=>
        WithAsync(organizationId,P.Automation.View,resolver,security,ct,(service,current)=>service.AutomationsAsync(organizationId,current,
            skip??0,take??25,query,status,sort??"key",ct));
    private static Task<IResult> AutomationAsync(Guid organizationId,Guid definitionId,Guid versionId,
        TenantDbContextResolver resolver,ICurrentSecurityContext security,CancellationToken ct)=>
        WithAsync(organizationId,P.Automation.View,resolver,security,ct,(service,current)=>service.AutomationAsync(organizationId,definitionId,versionId,current,ct));
    private static Task<IResult> OverviewAsync(Guid organizationId,TenantDbContextResolver resolver,ICurrentSecurityContext security,CancellationToken ct)=>
        WithAsync(organizationId,P.Automation.View,resolver,security,ct,(service,current)=>service.OverviewAsync(organizationId,current,ct));
    private static Task<IResult> FreshnessAsync(Guid organizationId,int? skip,int? take,string? query,
        TenantDbContextResolver resolver,ICurrentSecurityContext security,CancellationToken ct)=>
        WithAsync(organizationId,P.Evidence.View,resolver,security,ct,(service,current)=>service.FreshnessAsync(organizationId,current,skip??0,take??25,query,ct));
    private static Task<IResult> CoverageAsync(Guid organizationId,int? skip,int? take,string? query,
        TenantDbContextResolver resolver,ICurrentSecurityContext security,CancellationToken ct)=>
        WithAsync(organizationId,P.Evidence.View,resolver,security,ct,(service,current)=>service.CoverageAsync(organizationId,current,skip??0,take??25,query,ct));
    private static async Task<IResult> WithAsync<T>(Guid target,string permission,TenantDbContextResolver resolver,ICurrentSecurityContext security,
        CancellationToken ct,Func<ArtimationTargetWorkspaceService,ActiveSecurityContext,Task<T>> operation)
    {
        try
        {
            var current=await security.GetCurrentAsync(ct);
            if(current is null)return Results.Unauthorized();
            ArtimationWorkspaceAuthority.Require(current,target,permission);
            if(!current.HasPermission(ArtyPermissions.Artifact.View))throw new UnauthorizedAccessException();
            await using var db=await resolver.CreateAsync(target,ct);
            return Results.Ok(await operation(new(db),current));
        }
        catch(UnauthorizedAccessException){return Results.Problem(statusCode:403,title:"artimation.workspace.forbidden");}
        catch(ArtimationNotFoundException){return Results.Problem(statusCode:404,title:"artimation.workspace.not_found");}
        catch(ArtimationPolicyException error){return Results.Problem(statusCode:409,title:error.Code);}
        catch(ArtimationValidationException error){return Results.Problem(statusCode:409,title:error.Code);}
        catch(ArgumentException){return Results.Problem(statusCode:409,title:"artimation.workspace.invalid");}
    }
}
