using System.Text.Json.Serialization;
using Arty.Api.Authorization;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
namespace Arty.Api.Endpoints;
public static class ArtimationInfrastructureEndpoints
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record DeploymentIntent(bool Browser,bool PowerShell,bool EvidenceStorage)
    { public ArtimationInfrastructureIntent Command=>new(Browser,PowerShell,EvidenceStorage); }
    public static void MapArtimationInfrastructureEndpoints(this WebApplication app)
    {
        var group=app.MapGroup("/api/organizations/{organizationId:guid}/artimation/infrastructure").EnforceTargetOrganizationBoundary();
        group.MapPost("/plan",async(Guid organizationId,DeploymentIntent request,ArtimationInfrastructureDeploymentService service,CancellationToken ct)=>
            await ArtimationRunnerOperationEndpoints.ExecuteAsync(async()=>Results.Ok(await service.PlanAsync(organizationId,request.Command,ct))))
            .RequirePermission(ArtyPermissions.Deployment.View).RequirePermission(ArtyPermissions.Artimation.Runner.Admin);
        group.MapPost("/deployments",async(Guid organizationId,DeploymentIntent request,ArtimationInfrastructureDeploymentService service,CancellationToken ct)=>
            await ArtimationRunnerOperationEndpoints.ExecuteAsync(async()=>Results.Ok(await service.DeployAsync(organizationId,request.Command,ct))))
            .RequirePermission(ArtyPermissions.Deployment.Manage).RequirePermission(ArtyPermissions.Artimation.Runner.Admin);
        group.MapGet("/deployments/latest",async(Guid organizationId,ArtimationInfrastructureDeploymentService service,CancellationToken ct)=>
            await ArtimationRunnerOperationEndpoints.ExecuteAsync(async()=>{var result=await service.LatestAsync(organizationId,ct);return result is null?Results.NoContent():(IResult)Results.Ok(result);}))
            .RequirePermission(ArtyPermissions.Deployment.View).RequirePermission(ArtyPermissions.Artimation.Runner.Admin);
        group.MapGet("/deployments/{id:guid}",async(Guid organizationId,Guid id,ArtimationInfrastructureDeploymentService service,CancellationToken ct)=>
            await ArtimationRunnerOperationEndpoints.ExecuteAsync(async()=>Results.Ok(await service.ReadAsync(organizationId,id,ct))))
            .RequirePermission(ArtyPermissions.Deployment.View).RequirePermission(ArtyPermissions.Artimation.Runner.Admin);
        group.MapPost("/deployments/{id:guid}/test",async(Guid organizationId,Guid id,ArtimationInfrastructureDeploymentService service,CancellationToken ct)=>
            await ArtimationRunnerOperationEndpoints.ExecuteAsync(async()=>Results.Ok(await service.TestAsync(organizationId,id,ct))))
            .RequirePermission(ArtyPermissions.Deployment.Manage).RequirePermission(ArtyPermissions.Artimation.Runner.Admin);
    }
}