using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
namespace Arty.Api.Endpoints;
public static class ArtimationLiveRecorderRunnerEndpoints
{
    public static void MapArtimationLiveRecorderRunnerEndpoints(this WebApplication app)
    {
        var root=app.MapGroup("/api/artimation/runner/targets/{targetOrganizationId:guid}/recordings")
            .RequireAuthorization(ArtimationRunnerAuthenticationOptions.Policy).WithMetadata(new ArtimationRunnerLeaseRequestBodyLimit(131072));
        root.MapPost("/claim",async(HttpContext request,Guid targetOrganizationId,ArtimationLiveRecordingClaimRequest body,
            ArtimationLiveRecorderRunnerService service,CancellationToken ct)=>await Execute(request,async()=>{
                var lease=await service.ClaimAsync(request,targetOrganizationId,body,ct);return lease is null?Results.NoContent():Results.Ok(lease);
            }));
        root.MapPost("/{sessionId:guid}/current",async(HttpContext request,Guid targetOrganizationId,Guid sessionId,ArtimationLiveRecordingEnvelope body,
            ArtimationLiveRecorderRunnerService service,CancellationToken ct)=>await Execute(request,async()=>Results.Ok(
                await service.CurrentAsync(request,targetOrganizationId,sessionId,body,ct))));
        root.MapPost("/{sessionId:guid}/next",async(HttpContext request,Guid targetOrganizationId,Guid sessionId,ArtimationLiveRecordingEnvelope body,
            ArtimationLiveRecorderRunnerService service,CancellationToken ct)=>await Execute(request,async()=>Results.Ok(
                await service.NextAsync(request,targetOrganizationId,sessionId,body,ct))));
        root.MapPost("/{sessionId:guid}/commands/{commandId:guid}/outcome",async(HttpContext request,Guid targetOrganizationId,Guid sessionId,Guid commandId,
            ArtimationLiveRecordingObservation body,ArtimationLiveRecorderRunnerService service,CancellationToken ct)=>await Execute(request,async()=>Results.Ok(
                await service.ObserveAsync(request,targetOrganizationId,sessionId,commandId,body,ct)))).WithMetadata(new ArtimationRunnerLeaseRequestBodyLimit(8388608));
    }
    private static Task<IResult> Execute(HttpContext request,Func<Task<IResult>> action)=>ArtimationRunnerLeaseOperationEndpoints.ExecuteAsync(request,async()=>{
        try{return await action();}
        catch(ArtimationStoredActorAuthorityException){return Results.Problem(statusCode:403,title:"artimation.recording.live.owner_invalid");}
        catch(ArtimationValidationException){return Results.Problem(statusCode:409,title:"artimation.recording.live.invalid");}
        catch(ArtimationConcurrencyException){return Results.Problem(statusCode:409,title:"artimation.recording.live.changed");}
        catch(System.Text.Json.JsonException){return Results.Problem(statusCode:400,title:"artimation.recording.live.invalid");}
    });
}