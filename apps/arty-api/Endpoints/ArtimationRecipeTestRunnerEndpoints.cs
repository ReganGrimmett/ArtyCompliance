using System.Text.Json.Serialization;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Arty.Infrastructure.Artimation.Runner;
namespace Arty.Api.Endpoints;
public static class ArtimationRecipeTestRunnerEndpoints
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record OutcomeRequest(Guid LeaseToken,int ProtocolVersion,string ApplicationVersion,string BuildSha256,
        Guid ExpectedConcurrencyToken,bool Succeeded,string OutputsJson,string? FailureCode=null)
    {
        internal Arty.Api.Services.Artimation.ArtimationRunnerLeaseRequest Envelope()=>new(LeaseToken,ProtocolVersion,ApplicationVersion,BuildSha256);
    }
    public static void MapArtimationRecipeTestRunnerEndpoints(this WebApplication app)
    {
        var root=app.MapGroup("/api/artimation/runner/targets/{targetOrganizationId:guid}/recipe-tests")
            .RequireAuthorization(ArtimationRunnerAuthenticationOptions.Policy).WithMetadata(new ArtimationRunnerLeaseRequestBodyLimit(131072));
        root.MapPost("/claim",async(HttpContext context,Guid targetOrganizationId,ArtimationRecipeTestClaimRequest body,
            ArtimationRecipeTestRunnerService service,CancellationToken ct)=>await Execute(context,async()=>{
                var lease=await service.ClaimAsync(context,targetOrganizationId,body,ct);return lease is null?Results.NoContent():Results.Ok(lease);
            }));
        root.MapPost("/settlement",async(HttpContext context,Guid targetOrganizationId,ArtimationRecipeTestClaimRequest body,
            ArtimationRecipeTestRunnerService service,CancellationToken ct)=>await Execute(context,async()=>{
                var receipt=await service.ReadSettlementAsync(context,targetOrganizationId,body,ct);return receipt is null?Results.NoContent():Results.Ok(receipt);
            }));
        var attempt=root.MapGroup("/{testRunId:guid}/attempts/{attemptId:guid}");
        attempt.MapPost("/heartbeat",async(HttpContext context,Guid targetOrganizationId,Guid testRunId,Guid attemptId,
            ArtimationRunnerLeaseOperationEndpoints.LeaseRequest body,ArtimationRecipeTestRunnerService service,CancellationToken ct)=>
                await Execute(context,async()=>Results.Ok(await service.HeartbeatAsync(context,targetOrganizationId,testRunId,attemptId,body.ToEnvelope(),ct))));
        attempt.MapPost("/invocations/next",async(HttpContext context,Guid targetOrganizationId,Guid testRunId,Guid attemptId,
            ArtimationRunnerLeaseOperationEndpoints.LeaseRequest body,ArtimationRecipeTestRunnerService service,CancellationToken ct)=>
                await Execute(context,async()=>Results.Ok(await service.AdmitNextAsync(context,targetOrganizationId,testRunId,attemptId,body.ToEnvelope(),ct))));
        attempt.MapPost("/invocations/{invocationId:guid}/outcome",async(HttpContext context,Guid targetOrganizationId,Guid testRunId,Guid attemptId,Guid invocationId,
            OutcomeRequest body,ArtimationRecipeTestRunnerService service,CancellationToken ct)=>await Execute(context,async()=>Results.Ok(
                await service.ObserveAsync(context,targetOrganizationId,testRunId,attemptId,body.Envelope(),
                    new ArtimationNativeActionResult(invocationId,body.ExpectedConcurrencyToken,body.Succeeded,body.OutputsJson,body.FailureCode,null),ct)))).WithMetadata(new ArtimationRunnerLeaseRequestBodyLimit(131072,IncludeJournalOutputEnvelope:true));
        var outputs=attempt.MapGroup("/invocations/{invocationId:guid}/outputs");
        outputs.MapPost("/begin",async(HttpContext context,Guid targetOrganizationId,Guid testRunId,Guid attemptId,Guid invocationId,
            ArtimationInvocationOutputEndpoints.BeginOutputRequest body,ArtimationRecipeTestRunnerService service,CancellationToken ct)=>
            await Execute(context,async()=>Results.Ok(await service.BeginOutputAsync(context,targetOrganizationId,testRunId,attemptId,body.Envelope(),invocationId,
                new(body.OutputKey,body.FileSizeBytes,body.Sha256Hex,body.ObservedAtUtc),ct))));
        outputs.MapPost("/{outputId:guid}/state",async(HttpContext context,Guid targetOrganizationId,Guid testRunId,Guid attemptId,Guid invocationId,Guid outputId,
            ArtimationInvocationOutputEndpoints.OutputLeaseRequest body,ArtimationRecipeTestRunnerService service,CancellationToken ct)=>
            await Execute(context,async()=>Results.Ok(await service.ReadOutputAsync(context,targetOrganizationId,testRunId,attemptId,body.Envelope(),invocationId,outputId,ct))));
        outputs.MapPost("/{outputId:guid}/parts/{partNumber:int}/authorize",async(HttpContext context,Guid targetOrganizationId,Guid testRunId,Guid attemptId,Guid invocationId,Guid outputId,int partNumber,
            ArtimationInvocationOutputEndpoints.OutputLeaseRequest body,ArtimationRecipeTestRunnerService service,CancellationToken ct)=>
            await Execute(context,async()=>Results.Ok(await service.AuthorizeOutputPartAsync(context,targetOrganizationId,testRunId,attemptId,body.Envelope(),invocationId,outputId,partNumber,ct))));
        outputs.MapPost("/{outputId:guid}/parts/{partNumber:int}/record",async(HttpContext context,Guid targetOrganizationId,Guid testRunId,Guid attemptId,Guid invocationId,Guid outputId,int partNumber,
            ArtimationInvocationOutputEndpoints.OutputPartRequest body,ArtimationRecipeTestRunnerService service,CancellationToken ct)=>
            await Execute(context,async()=>Results.Ok(await service.RecordOutputPartAsync(context,targetOrganizationId,testRunId,attemptId,body.Envelope(),invocationId,outputId,
                new(partNumber,body.FileSizeBytes,body.Sha256Hex,body.ProviderETag),ct))));
        outputs.MapPost("/{outputId:guid}/complete",async(HttpContext context,Guid targetOrganizationId,Guid testRunId,Guid attemptId,Guid invocationId,Guid outputId,
            ArtimationInvocationOutputEndpoints.OutputTransitionRequest body,ArtimationRecipeTestRunnerService service,CancellationToken ct)=>
            await Execute(context,async()=>Results.Ok(await service.CompleteOutputAsync(context,targetOrganizationId,testRunId,attemptId,body.Envelope(),invocationId,outputId,body.ExpectedConcurrencyToken,ct))));
        attempt.MapPost("/complete",async(HttpContext context,Guid targetOrganizationId,Guid testRunId,Guid attemptId,
            ArtimationRunnerLeaseOperationEndpoints.LeaseRequest body,ArtimationRecipeTestRunnerService service,CancellationToken ct)=>
                await Execute(context,async()=>Results.Ok(await service.CompleteAsync(context,targetOrganizationId,testRunId,attemptId,body.ToEnvelope(),ct))));
    }
    private static Task<IResult> Execute(HttpContext context,Func<Task<IResult>> operation)=>ArtimationRunnerLeaseOperationEndpoints.ExecuteAsync(context,async()=>{
        context.Response.Headers.CacheControl="no-store";
        try{return await operation();}
        catch(Arty.Api.Data.Tenant.Artifacts.ArtifactObjectStorageUnavailableException){return Results.Problem(statusCode:503,title:"artimation.recipe.test.storage_unavailable");}
        catch(Arty.Api.Data.Tenant.Artifacts.ArtifactUploadValidationException){return Results.Problem(statusCode:409,title:"artimation.recipe.test.output_invalid");}
        catch(Arty.Application.Artimation.Evidence.ArtimationInvocationOutputValidationException){return Results.Problem(statusCode:409,title:"artimation.recipe.test.output_invalid");}
        catch(ArtimationStoredActorAuthorityException){return Results.Problem(statusCode:403,title:"artimation.recipe.test.owner_authority_invalid",detail:"Original authoring-test authority is unavailable.");}
        catch(ArtimationValidationException){return Results.Problem(statusCode:409,title:"artimation.recipe.test.contract_invalid",detail:"Recipe test contract is unavailable.");}
        catch(ArtimationConcurrencyException){return Results.Problem(statusCode:409,title:"artimation.recipe.test.changed",detail:"Recipe test changed.");}
    });
}
