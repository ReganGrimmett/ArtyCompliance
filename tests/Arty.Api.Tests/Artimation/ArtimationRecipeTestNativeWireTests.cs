using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Workflow;
using Arty.Infrastructure.Artimation.Runner;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Tests.Artimation;
[Collection(ArtimationRunnerSignedProgramCollection.Name)]
public sealed class ArtimationRecipeTestNativeWireTests
{
    [Theory][InlineData("valid")][InlineData("wrong_snapshot")][InlineData("wrong_invocation")][InlineData("tamper")][InlineData("malformed")][InlineData("production_stage")]
    public async Task Authenticated_script_observation_requires_exact_private_capture_and_never_production_evidence(string variant)
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(script:true,unclaimed:true);await f.QueueRecipeTestAsync(true);var lease=await f.ClaimRecipeAsync();var action=await f.AdmitRecipeAsync();
        var hash=new string('a',64);var file=new JsonObject{["key"]="users",["kind"]="file",["fileName"]="Users.csv",["contentType"]="text/csv",["bytes"]=12,["sha256"]=hash};
        var purpose=variant=="wrong_snapshot"?action.AuthoringTest! with{SnapshotId=Guid.NewGuid()}:action.AuthoringTest!;
        var observed=DateTime.UtcNow;
        var stored=await f.StageRecipeOutputAsync(action,"users",12,hash,observed);
        ArtimationRecipeTestCaptureRules.Attach(file,purpose,variant=="wrong_invocation"?Guid.NewGuid():action.InvocationId,"users",12,hash,observed,stored.StageId,stored.Receipt!.ReceiptFingerprint);
        if(variant=="tamper")file["bytes"]=13;if(variant=="malformed")file["testCapture"]="invalid";if(variant=="production_stage")file["stageId"]=Guid.NewGuid();
        var outputs=new JsonObject{["manifest"]=new JsonObject(),["script"]=new JsonObject(),["connection"]=new JsonObject(),["runner"]=new JsonObject(),["outputs"]=new JsonArray(file)}.ToJsonString();
        using var response=await f.PostRecipeAsync(f.RecipeAttempt($"invocations/{action.InvocationId:D}/outcome"),f.RecipeOutcome(action,outputs));
        Assert.Equal(variant=="valid"?HttpStatusCode.OK:HttpStatusCode.Conflict,response.StatusCode);
        if(variant=="valid"){
            Assert.Equal("Succeeded",(await response.Content.ReadFromJsonAsync<ArtimationScheduleDecision>())!.State);
            using var complete=await f.PostRecipeAsync(f.RecipeAttempt("complete"));Assert.Equal(HttpStatusCode.OK,complete.StatusCode);
            var receipt=(await complete.Content.ReadFromJsonAsync<ArtimationRecipeTestCompletion>())!;
            var selector=new ArtimationRunnerTargetSelector(lease.TargetOrganizationId,ArtimationRunnerSelectorRules.NativeMayHaveBegun,lease.RequestId,null,lease.AttemptId,lease.ExecutionId,
                ArtimationRecipeTestLeaseRules.Fingerprint(lease),"RecipeAuthoringTest",lease.TestRunId,lease.SnapshotId);
            ArtimationRunnerAtomicSelectorStore.RequireTestSettlement(selector,receipt,lease.RunnerInstanceId,lease.TargetMachineId,DateTime.UtcNow);
        }
        await using var db=f.OpenTenant();Assert.Empty(await db.ArtimationInvocationOutputStages.ToArrayAsync());Assert.Empty(await db.ArtimationActionInvocations.ToArrayAsync());
        Assert.Equal(variant=="valid"?"Succeeded":"Running",(await db.Set<ArtimationRecipeTestInvocation>().SingleAsync()).State);
    }
    [Fact]
    public async Task Test_http_claim_preserves_original_machine_request_and_has_no_production_authority_fields()
    {
        var host=ArtimationNativeRunnerTransportTests.Options();var request=Guid.NewGuid();var lease=ArtimationRecipeTestNativeHostTests.Lease(host,request);
        using var handler=new Handler(async message=>{
            Assert.EndsWith($"/targets/{lease.TargetOrganizationId:D}/recipe-tests/claim",message.RequestUri!.AbsoluteUri);Assert.Equal("synthetic-test-token",message.Headers.Authorization!.Parameter);
            using var body=JsonDocument.Parse(await message.Content!.ReadAsStringAsync());Assert.Equal(request,body.RootElement.GetProperty("requestId").GetGuid());
            Assert.Equal(lease.TargetMachineId,body.RootElement.GetProperty("targetMachineId").GetGuid());Assert.False(body.RootElement.TryGetProperty("jobId",out _));Assert.False(body.RootElement.TryGetProperty("success",out _));
            return Response(lease);
        });
        using var transport=new ArtimationRunnerHttpTransport(host,new Tokens(),new HttpClient(handler),TimeProvider.System);
        Assert.Equal(lease,await transport.ClaimTestAsync(lease.TargetOrganizationId,request));Assert.Equal(1,handler.Calls);
    }
    [Theory][InlineData("request")][InlineData("target")][InlineData("snapshot")]
    public async Task Test_http_claim_rejects_foreign_or_invalid_lease(string variant)
    {
        var host=ArtimationNativeRunnerTransportTests.Options();var request=Guid.NewGuid();var lease=ArtimationRecipeTestNativeHostTests.Lease(host,request);
        lease=variant switch{"request"=>lease with{RequestId=Guid.NewGuid()},"target"=>lease with{TargetOrganizationId=Guid.NewGuid()},_=>lease with{SnapshotId=Guid.Empty}};
        using var handler=new Handler(_=>Task.FromResult(Response(lease)));using var transport=new ArtimationRunnerHttpTransport(host,new Tokens(),new HttpClient(handler),TimeProvider.System);
        await Assert.ThrowsAsync<ArtimationRunnerHostException>(()=>transport.ClaimTestAsync(host.TargetOrganizationIds[0],request));Assert.Equal(1,handler.Calls);
    }
    [Fact]
    public async Task Test_http_failure_never_serializes_native_diagnostic_or_private_capture_bytes()
    {
        var host=ArtimationNativeRunnerTransportTests.Options();var lease=ArtimationRecipeTestNativeHostTests.Lease(host);
        using var handler=new Handler(async message=>{
            var text=await message.Content!.ReadAsStringAsync();Assert.DoesNotContain("private-sentinel",text);Assert.DoesNotContain("failureMessage",text);Assert.Contains("leaseToken",text);
            return Response(new ArtimationScheduleDecision("Failed",[],[],"{}",null,null,new('a',64)));
        });
        using var transport=new ArtimationRunnerHttpTransport(host,new Tokens(),new HttpClient(handler),TimeProvider.System);
        await transport.ObserveTestAsync(lease,new(Guid.NewGuid(),Guid.NewGuid(),false,"{}","action.failed","private-sentinel"));Assert.Equal(1,handler.Calls);
    }
    [Fact]
    public async Task Real_signed_http_and_fresh_Windows_executor_complete_separate_test_journal()
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed:true);await f.QueueRecipeTestAsync();
        var host=new ArtimationRunnerHostOptions("https://arty-native-acceptance.test/",f.Authentication.RunnerId,"Windows",f.Body.ApplicationVersion,f.Body.BuildSha256,[f.Target],f.RecipeClaim.TargetMachineId);
        using var transport=new ArtimationRunnerHttpTransport(host,new SignedTokens(f),new HttpClient(f.App.Server.CreateHandler()),TimeProvider.System);
        var lease=await transport.ClaimTestAsync(f.Target,f.RecipeClaim.RequestId);Assert.NotNull(lease);
        var receipt=await new ArtimationRecipeTestLeaseLifecycle(transport,transport,new Arty.Artimation.WindowsRunner.WindowsNativeAttemptExecutorFactory(host.TargetMachineId!.Value),host).RunAsync(lease);
        Assert.NotNull(receipt);Assert.Equal("Succeeded",receipt.State);Assert.Equal(receipt,await transport.ReadTestSettlementAsync(f.Target,lease.RequestId));
        await using var db=f.OpenTenant();Assert.Equal("Succeeded",(await db.Set<ArtimationRecipeTestInvocation>().SingleAsync()).State);
        Assert.Empty(await db.ArtimationActionInvocations.ToArrayAsync());Assert.Empty(await db.ArtimationInvocationOutputStages.ToArrayAsync());
    }
    private sealed class SignedTokens(ArtimationRunnerLeaseOperationSignedFixture fixture):IArtimationRunnerAccessTokenProvider
    {public Task<ArtimationRunnerAccessToken> GetAsync(CancellationToken ct=default)=>Task.FromResult(new ArtimationRunnerAccessToken(fixture.Authentication.Token(),DateTime.UtcNow.AddMinutes(5)));}
    private static HttpResponseMessage Response(object value)=>new(HttpStatusCode.OK){Content=JsonContent.Create(value)};
    private sealed class Tokens:IArtimationRunnerAccessTokenProvider{public Task<ArtimationRunnerAccessToken> GetAsync(CancellationToken ct=default)=>Task.FromResult(new ArtimationRunnerAccessToken("synthetic-test-token",DateTime.UtcNow.AddMinutes(10)));}
    private sealed class Handler(Func<HttpRequestMessage,Task<HttpResponseMessage>> handle):HttpMessageHandler{internal int Calls;protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct){Calls++;return handle(request);}}
}