using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Endpoints;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Tests.Artimation;
[Collection(ArtimationRunnerSignedProgramCollection.Name)]
public sealed class ArtimationRecipeTestOutputTests
{
    [Fact]
    public async Task Stored_test_output_is_downloadable_only_after_exact_observation_and_never_creates_Artifact_evidence()
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(script:true,unclaimed:true);
        await f.QueueRecipeTestAsync(true);await f.ClaimRecipeAsync();var action=await f.AdmitRecipeAsync();
        var time=DateTime.UtcNow;var hash=new string('a',64);
        var state=await f.StageRecipeOutputAsync(action,"users",12,hash,time);
        await using var db=f.OpenTenant();
        var service=new ArtimationRecipeTestRunTenantService(db,ArtimationConnectionExecutionAuthorityUnavailable.Instance);
        var current=ArtimationRecipeTestRunTests.Context(f.Actor.UserId!.Value,f.Target);
        var active=await service.GetAsync(f.Target,f.RecipeId,f.RecipeTestId,current);
        Assert.Empty(active.Outputs!);Assert.Equal(1,active.Progress!.AdmittedActions);Assert.Equal(0,active.Progress.CompletedActions);
        Assert.Equal("root",Assert.Single(active.Progress.ActiveSteps).NodeId);
        var outputs=Payload(action,state.StageId,state.Receipt!.ReceiptFingerprint,time,hash);
        using var observed=await f.PostRecipeAsync(f.RecipeAttempt($"invocations/{action.InvocationId:D}/outcome"),f.RecipeOutcome(action,outputs));
        Assert.Equal(HttpStatusCode.OK,observed.StatusCode);
        var run=await service.GetAsync(f.Target,f.RecipeId,f.RecipeTestId,current);
        Assert.Equal(1,run.Progress!.CompletedActions);Assert.Empty(run.Progress.ActiveSteps);
        var output=Assert.Single(run.Outputs!);Assert.Equal("Users.csv",output.FileName);Assert.Equal("root",output.NodeId);
        Assert.Equal(state.StageId,output.Id);
        var download=await service.DownloadTestOutputAsync(f.Target,f.RecipeId,run.Id,output.Id,current,f.TestOutputStorage);
        Assert.StartsWith("https://test-objects",download.DownloadUri);
        Assert.Equal(1,f.TestOutputStorage.Downloads);
        Assert.Empty(await db.ArtifactFiles.ToArrayAsync());Assert.Empty(await db.ArtifactVersions.ToArrayAsync());
        Assert.Empty(await db.ArtimationInvocationOutputStages.ToArrayAsync());
        var json=JsonSerializer.Serialize(run);
        Assert.DoesNotContain("StorageObjectKey",json);Assert.DoesNotContain("StorageBinding",json);Assert.DoesNotContain("DownloadUri",json);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>service.DownloadTestOutputAsync(Guid.NewGuid(),f.RecipeId,run.Id,output.Id,current,f.TestOutputStorage));
        await Assert.ThrowsAsync<ArtimationNotFoundException>(()=>service.DownloadTestOutputAsync(f.Target,Guid.NewGuid(),run.Id,output.Id,current,f.TestOutputStorage));
    }
    [Theory]
    [InlineData("hash")][InlineData("size")][InlineData("key")][InlineData("time")][InlineData("target")][InlineData("human")][InlineData("lease")]
    public async Task Invalid_capture_admission_cannot_stage_output(string mutation)
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(script:true,unclaimed:true);
        await f.QueueRecipeTestAsync(true);await f.ClaimRecipeAsync();var action=await f.AdmitRecipeAsync();
        var body=new ArtimationInvocationOutputEndpoints.BeginOutputRequest(mutation=="lease"?Guid.NewGuid():f.RecipeLease!.LeaseToken,
            f.Body.ProtocolVersion,f.Body.ApplicationVersion,f.Body.BuildSha256,mutation=="key"?"foreign":"users",mutation=="size"?104857601:12,
            mutation=="hash"?"bad":new('a',64),mutation=="time"?DateTime.UtcNow.AddMinutes(5):DateTime.UtcNow);
        using var response=await f.PostRecipeAsync(f.RecipeAttempt($"invocations/{action.InvocationId:D}/outputs/begin"),body,
            mutation=="human"?f.HumanToken:null,mutation=="target"?Guid.NewGuid():null);
        Assert.Contains(response.StatusCode,new[]{HttpStatusCode.Forbidden,HttpStatusCode.Unauthorized,HttpStatusCode.Conflict});
        Assert.Equal(0,f.TestOutputStorage.Begins);
        await using var db=f.OpenTenant();Assert.Empty(await db.Set<ArtimationRecipeTestOutput>().ToArrayAsync());
    }
    [Fact]
    public async Task Stored_output_identity_is_immutable_and_cannot_cross_test_invocations()
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(script:true,unclaimed:true);
        await f.QueueRecipeTestAsync(true);await f.ClaimRecipeAsync();var action=await f.AdmitRecipeAsync();
        var state=await f.StageRecipeOutputAsync(action,"users",12,new('a',64),DateTime.UtcNow);
        await using var db=f.OpenTenant();var row=await db.Set<ArtimationRecipeTestOutput>().SingleAsync();
        row.StorageObjectKey="foreign/object";
        await Assert.ThrowsAsync<InvalidOperationException>(()=>db.SaveChangesAsync());
        using var foreign=await f.PostRecipeAsync(f.RecipeAttempt($"invocations/{Guid.NewGuid():D}/outputs/{state.StageId:D}/state"));
        Assert.Equal(HttpStatusCode.Forbidden,foreign.StatusCode);
    }
    [Theory]
    [InlineData("receipt")][InlineData("workload")]
    public async Task Corrupt_provider_receipt_or_revocation_during_completion_cannot_release_test_output(string change)
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(script:true,unclaimed:true);
        await f.QueueRecipeTestAsync(true);await f.ClaimRecipeAsync();var action=await f.AdmitRecipeAsync();
        var staged=await f.StageRecipeOutputAsync(action,"users",12,new('a',64),DateTime.UtcNow,complete:false);
        f.TestOutputStorage.CorruptCompletion=change=="receipt";
        if(change=="workload")f.TestOutputStorage.OnComplete=()=>f.DisableWorkloadAsync().GetAwaiter().GetResult();
        using var response=await f.PostRecipeAsync(f.RecipeAttempt($"invocations/{action.InvocationId:D}/outputs/{staged.StageId:D}/complete"),
            new ArtimationInvocationOutputEndpoints.OutputTransitionRequest(f.RecipeLease!.LeaseToken,f.Body.ProtocolVersion,f.Body.ApplicationVersion,f.Body.BuildSha256,staged.ConcurrencyToken));
        Assert.Contains(response.StatusCode,new[]{HttpStatusCode.Forbidden,HttpStatusCode.Conflict});
        await using var db=f.OpenTenant();
        Assert.NotEqual("Quarantined",(await db.Set<ArtimationRecipeTestOutput>().SingleAsync()).State);
        Assert.Empty(await db.ArtifactFiles.ToArrayAsync());Assert.Empty(await db.ArtifactVersions.ToArrayAsync());
    }
    [Fact]
    public async Task Browser_screenshot_private_receipt_is_observed_and_downloadable()
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed:true);
        await f.QueueRecipeTestAsync(browser:true);await f.ClaimRecipeAsync();var action=await f.AdmitRecipeAsync();
        var time=DateTime.UtcNow;var hash=new string('a',64);
        var state=await f.StageRecipeOutputAsync(action,"file",12,hash,time);
        var file=new JsonObject{["fileName"]="screenshot.png",["contentType"]="image/png",["bytes"]=12,["sha256"]=hash};
        ArtimationRecipeTestCaptureRules.Attach(file,action.AuthoringTest!,action.InvocationId,"file",12,hash,time,state.StageId,state.Receipt!.ReceiptFingerprint);
        using var observed=await f.PostRecipeAsync(f.RecipeAttempt($"invocations/{action.InvocationId:D}/outcome"),f.RecipeOutcome(action,new JsonObject{["file"]=file}.ToJsonString()));
        Assert.True(observed.IsSuccessStatusCode,await observed.Content.ReadAsStringAsync());
        await using var db=f.OpenTenant();
        var service=new ArtimationRecipeTestRunTenantService(db,ArtimationConnectionExecutionAuthorityUnavailable.Instance);
        var run=await service.GetAsync(f.Target,f.RecipeId,f.RecipeTestId,ArtimationRecipeTestRunTests.Context(f.Actor.UserId!.Value,f.Target));
        Assert.Single(run.Outputs!);Assert.Empty(await db.ArtifactVersions.ToArrayAsync());
    }
    private static string Payload(ArtimationNativeActionRequest action,Guid outputId,string receipt,DateTime time,string hash)
    {
        var file=new JsonObject{["key"]="users",["kind"]="file",["fileName"]="Users.csv",["contentType"]="text/csv",["bytes"]=12,["sha256"]=hash};
        ArtimationRecipeTestCaptureRules.Attach(file,action.AuthoringTest!,action.InvocationId,"users",12,hash,time,outputId,receipt);
        return new JsonObject{["manifest"]=new JsonObject(),["script"]=new JsonObject(),["connection"]=new JsonObject(),["runner"]=new JsonObject(),["outputs"]=new JsonArray(file)}.ToJsonString();
    }
}