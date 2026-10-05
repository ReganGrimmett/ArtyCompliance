using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Authorization;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Security;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Endpoints;

public static class ArtimationOperationalWorkspaceEndpoints
{
    public static void MapArtimationOperationalWorkspaceEndpoints(this WebApplication app)
    {
        var group=app.MapGroup("/api/organizations/{organizationId:guid}/artimation").EnforceTargetOrganizationBoundary();
        group.MapGet("/scripts/inventory",ScriptsAsync).RequirePermission(P.Script.View);
        group.MapGet("/runs",RunsAsync).RequirePermission(P.Runs.View);
        group.MapGet("/runs/{jobId:guid}/operational-state",RunStateAsync).RequirePermission(P.Runs.View);
        group.MapGet("/audit",AuditAsync).RequirePermission(P.Audit.View);
        group.MapGet("/settings",SettingsAsync).RequirePermission(P.Automation.Edit).RequirePermission(ArtifactDefinitionPermissions.Manage);
        group.MapGet("/runners",async(Guid organizationId,int? skip,int? take,string? runnerType,bool? enabled,
            ArtyDbContext control,ICurrentSecurityContext security,CancellationToken ct)=>
            await ArtimationRunnerOperationEndpoints.ExecuteAsync(async()=>
            {
                var current=await security.GetCurrentAsync(ct);if(current is null)return Results.Unauthorized();
                return Results.Ok(await new ArtimationRunnerWorkspaceService(control).ListAsync(organizationId,current,skip??0,take??25,runnerType,enabled,ct));
            })).RequirePermission(P.Runner.Admin);
    }
    private static Task<IResult> ScriptsAsync(Guid organizationId,int? skip,int? take,string? query,string? status,string? sort,
        TenantDbContextResolver resolver,ICurrentSecurityContext security,CancellationToken ct)=>
        WithAsync(organizationId,P.Script.View,resolver,security,ct,(service,current)=>service.ScriptsAsync(organizationId,current,skip??0,take??25,query,status,sort??"key",ct),owner:true);
    private static Task<IResult> RunsAsync(Guid organizationId,int? skip,int? take,string? state,string? runnerType,string? sort,
        TenantDbContextResolver resolver,ICurrentSecurityContext security,CancellationToken ct)=>
        WithAsync(organizationId,P.Runs.View,resolver,security,ct,(service,current)=>service.RunsAsync(organizationId,current,skip??0,take??25,state,runnerType,sort??"newest",ct));
    private static Task<IResult> RunStateAsync(Guid organizationId,Guid jobId,int? nodeSkip,int? attemptSkip,int? transitionSkip,
        TenantDbContextResolver resolver,ICurrentSecurityContext security,CancellationToken ct)=>
        WithAsync(organizationId,P.Runs.View,resolver,security,ct,(service,current)=>service.RunStateAsync(organizationId,jobId,current,nodeSkip??0,attemptSkip??0,transitionSkip??0,ct));
    private static Task<IResult> AuditAsync(Guid organizationId,int? skip,int? take,string? eventType,string? kind,
        TenantDbContextResolver resolver,ICurrentSecurityContext security,CancellationToken ct)=>
        WithAsync(organizationId,P.Audit.View,resolver,security,ct,(service,current)=>service.AuditAsync(organizationId,current,skip??0,take??25,eventType,kind,ct));
    private static Task<IResult> SettingsAsync(Guid organizationId,TenantDbContextResolver resolver,ICurrentSecurityContext security,
        ArtimationRunScheduleWorkerOptions worker,CancellationToken ct)=>
        WithAsync(organizationId,P.Automation.Edit,resolver,security,ct,(service,current)=>service.SettingsAsync(organizationId,current,worker,ct),settings:true);
    private static async Task<IResult> WithAsync<T>(Guid target,string permission,TenantDbContextResolver resolver,ICurrentSecurityContext security,
        CancellationToken ct,Func<ArtimationOperationalWorkspaceService,ActiveSecurityContext,Task<T>> operation,bool owner=false,bool settings=false)
    {
        try
        {
            var current=await security.GetCurrentAsync(ct);if(current is null)return Results.Unauthorized();
            if(owner)ArtimationRecipeWorkspaceAuthority.RequireOwner(current,target,permission);
            else if(settings)ArtimationAutomationWorkspaceService.RequireMutation(current,target,permission);
            else ArtimationWorkspaceAuthority.Require(current,target,permission);
            await using var db=await resolver.CreateAsync(target,ct);return Results.Ok(await operation(new(db),current));
        }
        catch(UnauthorizedAccessException){return Results.Problem(statusCode:403,title:"artimation.workspace.forbidden");}
        catch(ArtimationPolicyException error){return Results.Problem(statusCode:400,title:error.Code);}
        catch(ArtimationNotFoundException){return Results.Problem(statusCode:404,title:"artimation.run.not_found");}
    }
}