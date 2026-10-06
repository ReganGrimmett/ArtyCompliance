using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Endpoints;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Arty.Infrastructure.Artimation.Runner;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using P=Arty.Application.Security.ArtyPermissions.Artimation;
namespace Arty.Api.Tests.Artimation;
internal sealed partial class ArtimationRunnerLeaseOperationSignedFixture
{
    internal Guid RecipeTestId {get;private set;}
    internal Guid RecipeId {get;private set;}
    internal ArtimationRecipeTestClaimRequest RecipeClaim {get;private set;}=null!;
    internal ArtimationRecipeTestLease? RecipeLease {get;private set;}
    internal async Task QueueRecipeTestAsync(bool script=false, bool browser=false)
    {
        await using var scope=App.Services.CreateAsyncScope();var services=scope.ServiceProvider;
        var central=services.GetRequiredService<ArtyDbContext>();var member=await central.OrganizationMemberships.SingleAsync();
        var permission=new Permission{Name=P.Validation.Test,Module="Artimation",Description="Synthetic Recipe test permission."};
        central.AddRange(permission,new RolePermission{RoleId=member.RoleId,PermissionId=permission.Id});
        if(browser) { var runner=await central.ArtimationRunnerRegistrations.SingleAsync();runner.RunnerType="Web";runner.ConcurrencyToken=Guid.NewGuid(); }
        await central.SaveChangesAsync();
        await using var db=OpenTenant();var binding=await db.ArtimationExecutionBindings.SingleAsync();
        var connectionVersion=await db.ArtimationConnectionVersions.AsNoTracking().SingleAsync(x=>x.Id==binding.ConnectionVersionId);
        var destinationHosts=JsonSerializer.Deserialize<string[]>(connectionVersion.ApprovedHostsJson)!;
        var recipes=new ArtimationRecipeTenantService(db,services.GetRequiredService<IArtimationScriptContentProtector>());
        var created=await recipes.CreateAsync(new("authoring.runner.test","Organization",Target,Target,Actor));RecipeId=created.Id;
        var graph=script?JsonSerializer.Serialize(new{graphVersion=2,entryNodeId="root",nodes=new[]{new{id="root",type="action",actionType="script.powershell",actionVersion=1,
            scriptOwnerOrganizationId=Target,scriptDefinitionId=Script!.ScriptDefinitionId,scriptVersionId=Script.ScriptVersionId,parameters=new{TenantId=Target.ToString("D")}}}}):
            """{"graphVersion":2,"entryNodeId":"root","nodes":[{"id":"root","type":"action","actionType":"windows.system-info","actionVersion":1}]}""";
        if(browser) graph="""{"graphVersion":2,"entryNodeId":"root","nodes":[{"id":"root","type":"action","actionType":"browser.screenshot","actionVersion":1}]}""";
        var saved=await recipes.SaveAuthoringCheckpointAsync(Target,created.Id,created.ConcurrencyToken,new("Authoring test",null,2,browser?"Web":"Windows","microsoft.graph",graph,["Commercial"],destinationHosts),Actor);
        var current=ArtimationRecipeTestRunTests.Context(Actor.UserId!.Value,Target) with{Permissions=new HashSet<string>([P.Validation.Test,P.Automation.View,P.Collection.Collect,P.Script.View,P.Script.Execute])};
        var state=await new ArtimationRecipeTestRunTenantService(db,services.GetRequiredService<IArtimationConnectionExecutionAuthority>(),services.GetRequiredService<IArtimationScriptContentProtector>())
            .QueueAsync(Target,created.Id,new(Guid.NewGuid(),saved.ConcurrencyToken,"Run",null,binding.ConnectionId,binding.ConnectionVersionId,"{}",120),current);
        RecipeTestId=state.Id;RecipeClaim=new(Guid.NewGuid(),Body.ProtocolVersion,Body.ApplicationVersion,Body.BuildSha256,Guid.NewGuid());Tenants.RequestedTargets.Clear();
    }
    internal async Task<HttpResponseMessage> PostRecipeAsync(string suffix,object? body=null,string? token=null,Guid? target=null)
    {
        using var request=new HttpRequestMessage(HttpMethod.Post,$"/api/artimation/runner/targets/{target??Target:D}/recipe-tests/{suffix}")
            {Content=JsonContent.Create(body??new ArtimationRunnerLeaseOperationEndpoints.LeaseRequest(RecipeLease!.LeaseToken,Body.ProtocolVersion,Body.ApplicationVersion,Body.BuildSha256))};
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token??Authentication.Token());return await Client.SendAsync(request);
    }
    internal string RecipeAttempt(string suffix)=>$"{RecipeTestId:D}/attempts/{RecipeLease!.AttemptId:D}/{suffix}";
    internal async Task<ArtimationRecipeTestLease> ClaimRecipeAsync()
    {
        using var response=await PostRecipeAsync("claim",RecipeClaim);Assert.Equal(System.Net.HttpStatusCode.OK,response.StatusCode);
        RecipeLease=(await response.Content.ReadFromJsonAsync<ArtimationRecipeTestLease>())!;return RecipeLease;
    }
    internal async Task<Arty.Application.Artimation.Workflow.ArtimationNativeActionRequest> AdmitRecipeAsync()
    {
        using var response=await PostRecipeAsync(RecipeAttempt("invocations/next"));Assert.Equal(System.Net.HttpStatusCode.OK,response.StatusCode);
        return Assert.Single((await response.Content.ReadFromJsonAsync<ArtimationRecipeTestAdmission>())!.Actions);
    }
    internal async Task<Arty.Application.Artimation.Evidence.ArtimationInvocationOutputTransferState> StageRecipeOutputAsync(
        Arty.Application.Artimation.Workflow.ArtimationNativeActionRequest action,string key,long bytes,string hash,DateTime observed,bool complete=true)
    {
        var prefix=RecipeAttempt($"invocations/{action.InvocationId:D}/outputs");
        using var began=await PostRecipeAsync(prefix+"/begin",new ArtimationInvocationOutputEndpoints.BeginOutputRequest(
            RecipeLease!.LeaseToken,Body.ProtocolVersion,Body.ApplicationVersion,Body.BuildSha256,key,bytes,hash,observed));
        Assert.Equal(System.Net.HttpStatusCode.OK,began.StatusCode);
        var state=(await began.Content.ReadFromJsonAsync<Arty.Application.Artimation.Evidence.ArtimationInvocationOutputTransferState>())!;
        var output=state.StageId;
        using var recorded=await PostRecipeAsync(prefix+$"/{output:D}/parts/1/record",new ArtimationInvocationOutputEndpoints.OutputPartRequest(
            RecipeLease.LeaseToken,Body.ProtocolVersion,Body.ApplicationVersion,Body.BuildSha256,bytes,hash,"synthetic-etag"));
        Assert.Equal(System.Net.HttpStatusCode.OK,recorded.StatusCode);
        state=(await recorded.Content.ReadFromJsonAsync<Arty.Application.Artimation.Evidence.ArtimationInvocationOutputTransferState>())!;
        if(!complete)return state;
        using var completed=await PostRecipeAsync(prefix+$"/{output:D}/complete",new ArtimationInvocationOutputEndpoints.OutputTransitionRequest(
            RecipeLease.LeaseToken,Body.ProtocolVersion,Body.ApplicationVersion,Body.BuildSha256,state.ConcurrencyToken));
        Assert.Equal(System.Net.HttpStatusCode.OK,completed.StatusCode);
        return (await completed.Content.ReadFromJsonAsync<Arty.Application.Artimation.Evidence.ArtimationInvocationOutputTransferState>())!;
    }    internal object RecipeOutcome(Arty.Application.Artimation.Workflow.ArtimationNativeActionRequest action,string outputs="{\"result\":{\"os\":\"synthetic\"}}",Guid? token=null)=>
        new ArtimationRecipeTestRunnerEndpoints.OutcomeRequest(RecipeLease!.LeaseToken,Body.ProtocolVersion,Body.ApplicationVersion,Body.BuildSha256,token??action.InvocationConcurrencyToken,true,outputs);
}