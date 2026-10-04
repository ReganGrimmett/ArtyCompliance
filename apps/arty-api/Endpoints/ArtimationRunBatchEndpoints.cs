using System.Text.Json.Serialization;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;

namespace Arty.Api.Endpoints;

public static class ArtimationRunBatchEndpoints
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record ItemRequest(Guid TargetOrganizationId,Guid ArtifactDefinitionId,Guid ArtifactDefinitionVersionId,
        Guid ConnectionId,Guid ConnectionVersionId,Guid? AssessmentId=null,int? MaxAttempts=null,int? RetryBaseDelaySeconds=null,int? TimeoutSeconds=null);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record CreateRequest(string Key,IReadOnlyList<ItemRequest> Items);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record CancelRequest(Guid ExpectedConcurrencyToken);
    public static void MapArtimationRunBatchEndpoints(this WebApplication app)
    {
        var group=app.MapGroup("/api/organizations/{organizationId:guid}/artimation/batches").EnforceTargetOrganizationBoundary();
        group.MapPost("",async(Guid organizationId,CreateRequest request,ICurrentSecurityContext contexts,ArtimationRunBatchService service,CancellationToken token)=>
            await Execute(async()=>Results.Ok(await service.CreateAsync(organizationId,new(request.Key,request.Items?.Select(x=>new ArtimationRunBatchSelection(x.TargetOrganizationId,
                x.ArtifactDefinitionId,x.ArtifactDefinitionVersionId,x.ConnectionId,x.ConnectionVersionId,x.AssessmentId,x.MaxAttempts,x.RetryBaseDelaySeconds,x.TimeoutSeconds)).ToArray()!),
                await Current(contexts,organizationId,token),token)))).RequirePermission(ArtyPermissions.Artimation.Collection.BulkCollect);
        group.MapGet("/{batchId:guid}",async(Guid organizationId,Guid batchId,ICurrentSecurityContext contexts,ArtimationRunBatchService service,HttpResponse response,CancellationToken token)=>
            await Execute(async()=>{response.Headers.CacheControl="no-store";return Results.Ok(await service.GetAsync(organizationId,batchId,await Current(contexts,organizationId,token),token));}))
            .RequirePermission(ArtyPermissions.Artimation.Collection.BulkCollect);
        group.MapPost("/{batchId:guid}/cancel",async(Guid organizationId,Guid batchId,CancelRequest request,ICurrentSecurityContext contexts,ArtimationRunBatchService service,CancellationToken token)=>
            await Execute(async()=>Results.Ok(await service.CancelAsync(organizationId,batchId,request.ExpectedConcurrencyToken,await Current(contexts,organizationId,token),token))))
            .RequirePermission(ArtyPermissions.Artimation.Collection.BulkCollect);
    }
    private static async Task<ActiveSecurityContext> Current(ICurrentSecurityContext contexts,Guid target,CancellationToken token)
    {var current=await contexts.GetCurrentAsync(token);if(current is null || current.TargetOrganizationId!=target)throw new UnauthorizedAccessException();return current;}
    private static async Task<IResult> Execute(Func<Task<IResult>> action)
    {
        try{return await action();}
        catch(ArtimationRunAdmissionException e){return Results.Problem(title:e.Code,statusCode:e.StatusCode,detail:e.Message);}
        catch(ArtimationStoredActorAuthorityException e){return Results.Problem(title:e.StatusCode==503?"artimation.batch.authority_unavailable":"artimation.batch.actor_denied",statusCode:e.StatusCode);}
        catch(ArtimationConnectionAuthorityUnavailableException){return Results.Problem(title:"artimation.batch.authority_unavailable",statusCode:503);}
        catch(UnauthorizedAccessException){return Results.Problem(title:"artimation.batch.actor_denied",statusCode:403);}
        catch(Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException){return Results.Problem(title:"artimation.batch.concurrency_conflict",statusCode:409);}
        catch(System.Data.Common.DbException){return Results.Problem(title:"artimation.batch.persistence_unavailable",statusCode:503);}
    }
}
