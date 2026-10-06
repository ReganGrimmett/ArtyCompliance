using System.Text.Json;
using System.Text.Json.Serialization;
using Arty.Api.Authorization;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Security;
using P=Arty.Application.Security.ArtyPermissions.Artimation;
namespace Arty.Api.Endpoints;
public static class ArtimationRecipeTestRunEndpoints
{
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record QueueRequest(Guid RequestId,Guid ExpectedConcurrencyToken,string Mode,string? NodeId,
        Guid ConnectionId,Guid ConnectionVersionId,JsonElement InitialVariables,int? TimeoutSeconds);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record ArtifactQueueRequest(Guid RequestId, Guid? ExpectedConcurrencyToken = null, string Mode = "Run",
        string? NodeId = null, JsonElement? InitialVariables = null, int TimeoutSeconds = 600);
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    public sealed record CancelRequest(Guid ExpectedConcurrencyToken);
    public static void MapArtimationRecipeTestRunEndpoints(this WebApplication app)
    {
        var artifact = app.MapGroup("/api/organizations/{organizationId:guid}/artifacts/library/{artifactId:guid}/automation-ui/test-runs").EnforceTargetOrganizationBoundary();
        artifact.MapPost("", async (Guid organizationId, Guid artifactId, ArtifactQueueRequest request,
            TenantDbContextResolver resolver, ICurrentSecurityContext security, IArtimationConnectionExecutionAuthority connections,
            IArtimationScriptContentProtector protector, CancellationToken ct) =>
            await ExecuteAsync(organizationId, P.Validation.Test, resolver, security, connections, protector, ct,
                (service, current) => service.QueueConfiguredArtifactAsync(organizationId, artifactId,
                    new(request.RequestId, request.ExpectedConcurrencyToken, request.Mode, request.NodeId,
                        request.InitialVariables?.GetRawText() ?? "{}", request.TimeoutSeconds), current, ct), true))
            .RequirePermission(P.Validation.Test).RequirePermission(P.Automation.View).RequirePermission(ArtyPermissions.Artifact.View);        var group=app.MapGroup("/api/organizations/{organizationId:guid}/artimation/recipes/{recipeId:guid}/test-runs").EnforceTargetOrganizationBoundary();
        group.MapGet("",async(Guid organizationId,Guid recipeId,int? take,TenantDbContextResolver resolver,ICurrentSecurityContext security,IArtimationConnectionExecutionAuthority connections,IArtimationScriptContentProtector protector,CancellationToken ct)=>
            await ExecuteAsync(organizationId,P.Automation.View,resolver,security,connections,protector,ct,(service,current)=>service.ListAsync(organizationId,recipeId,current,take??25,ct))).RequirePermission(P.Automation.View);
        group.MapGet("/{testRunId:guid}",async(Guid organizationId,Guid recipeId,Guid testRunId,TenantDbContextResolver resolver,ICurrentSecurityContext security,IArtimationConnectionExecutionAuthority connections,IArtimationScriptContentProtector protector,CancellationToken ct)=>
            await ExecuteAsync(organizationId,P.Automation.View,resolver,security,connections,protector,ct,(service,current)=>service.GetAsync(organizationId,recipeId,testRunId,current,ct))).RequirePermission(P.Automation.View);
        group.MapPost("/{testRunId:guid}/outputs/{outputId:guid}/download",async(Guid organizationId,Guid recipeId,Guid testRunId,Guid outputId,
            TenantDbContextResolver resolver,ICurrentSecurityContext security,IArtimationConnectionExecutionAuthority connections,
            IArtimationScriptContentProtector protector,Arty.Api.Services.Storage.IArtifactObjectStorageBindingSessionFactory storage,CancellationToken ct)=>
            await ExecuteAsync(organizationId,P.Automation.View,resolver,security,connections,protector,ct,
                (service,current)=>service.DownloadTestOutputAsync(organizationId,recipeId,testRunId,outputId,current,storage,ct))).RequirePermission(P.Automation.View);
        group.MapPost("",async(Guid organizationId,Guid recipeId,QueueRequest request,TenantDbContextResolver resolver,ICurrentSecurityContext security,IArtimationConnectionExecutionAuthority connections,IArtimationScriptContentProtector protector,CancellationToken ct)=>
            await ExecuteAsync(organizationId,P.Validation.Test,resolver,security,connections,protector,ct,(service,current)=>service.QueueAsync(organizationId,recipeId,
                new(request.RequestId,request.ExpectedConcurrencyToken,request.Mode,request.NodeId,request.ConnectionId,request.ConnectionVersionId,request.InitialVariables.GetRawText(),request.TimeoutSeconds??120),current,ct),true)).RequirePermission(P.Validation.Test);
        group.MapPost("/{testRunId:guid}/cancel",async(Guid organizationId,Guid recipeId,Guid testRunId,CancelRequest request,TenantDbContextResolver resolver,ICurrentSecurityContext security,IArtimationConnectionExecutionAuthority connections,IArtimationScriptContentProtector protector,CancellationToken ct)=>
            await ExecuteAsync(organizationId,P.Validation.Test,resolver,security,connections,protector,ct,(service,current)=>service.CancelAsync(organizationId,recipeId,testRunId,request.ExpectedConcurrencyToken,current,ct))).RequirePermission(P.Validation.Test);
    }
    private static async Task<IResult> ExecuteAsync<T>(Guid owner,string permission,TenantDbContextResolver resolver,ICurrentSecurityContext security,
        IArtimationConnectionExecutionAuthority connections,IArtimationScriptContentProtector protector,CancellationToken ct,
        Func<ArtimationRecipeTestRunTenantService,ActiveSecurityContext,Task<T>> operation,bool accepted=false)
    {
        try {
            var current=await security.GetCurrentAsync(ct);_=ArtimationRecipeWorkspaceAuthority.RequireOwner(current,owner,permission);
            await using var db=await resolver.CreateAsync(owner,ct);var result=await operation(new(db,connections,protector),current!);
            return accepted?Results.Accepted(value:result):Results.Ok(result);
        }
        catch(Arty.Api.Data.Tenant.Artifacts.ArtifactObjectStorageUnavailableException){return Results.Problem(statusCode:503,title:"artimation.recipe.test.storage_unavailable");}
        catch(UnauthorizedAccessException){return Results.Problem(statusCode:403,title:"artimation.recipe.test.forbidden");}
        catch(ArtimationNotFoundException){return Results.Problem(statusCode:404,title:"artimation.recipe.test.not_found");}
        catch(ArtimationConcurrencyException){return Results.Problem(statusCode:409,title:"artimation.recipe.test.concurrency");}
        catch(ArtimationConnectionAuthorityUnavailableException){return Results.Problem(statusCode:503,title:"artimation.recipe.test.connection_authority_unavailable");}
        catch(ArtimationValidationException){return Results.Problem(statusCode:400,title:"artimation.recipe.test.invalid");}
        catch(ArtimationPolicyException e){return Results.Problem(statusCode:409,title:e.Code,detail:e.Message);}
        catch(JsonException){return Results.Problem(statusCode:400,title:"artimation.recipe.test.json_invalid");}
        catch(InvalidOperationException){return Results.Problem(statusCode:409,title:"artimation.recipe.test.state_invalid");}
    }
}
