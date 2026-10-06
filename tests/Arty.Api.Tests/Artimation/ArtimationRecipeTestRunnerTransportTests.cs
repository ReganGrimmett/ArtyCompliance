using System.Net;
using System.Net.Http.Json;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Endpoints;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Arty.Infrastructure.Artimation.Runner;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using P=Arty.Application.Security.ArtyPermissions.Artimation;
namespace Arty.Api.Tests.Artimation;
[Collection(ArtimationRunnerSignedProgramCollection.Name)]
public sealed class ArtimationRecipeTestRunnerTransportTests
{
    [Fact]
    public async Task Failed_native_action_read_model_identifies_exact_step_without_inputs_or_message()
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed:true);await f.QueueRecipeTestAsync();
        await f.ClaimRecipeAsync();var action=await f.AdmitRecipeAsync();
        var body=new ArtimationRecipeTestRunnerEndpoints.OutcomeRequest(f.RecipeLease!.LeaseToken,f.Body.ProtocolVersion,
            f.Body.ApplicationVersion,f.Body.BuildSha256,action.InvocationConcurrencyToken,false,"{}","browser.selector.not_found");
        using(var response=await f.PostRecipeAsync(f.RecipeAttempt($"invocations/{action.InvocationId:D}/outcome"),body))
            Assert.Equal(HttpStatusCode.OK,response.StatusCode);
        await using var db=f.OpenTenant();
        var state=await new ArtimationRecipeTestRunTenantService(db,ArtimationConnectionExecutionAuthorityUnavailable.Instance)
            .GetAsync(f.Target,f.RecipeId,f.RecipeTestId,ArtimationRecipeTestRunTests.Context(f.Actor.UserId!.Value,f.Target));
        Assert.Equal("root",state.FailedNodeId);Assert.Equal("windows.system-info",state.FailedActionType);
        Assert.Equal(1,state.FailedActionVersion);Assert.Equal("browser.selector.not_found",state.FailedActionCode);
        var json=System.Text.Json.JsonSerializer.Serialize(state);
        Assert.DoesNotContain("InputsJson",json);Assert.DoesNotContain("private",json,StringComparison.OrdinalIgnoreCase);
    }
    [Fact]
    public async Task Exact_authenticated_claim_scheduler_journal_and_completion_are_isolated_and_idempotent()
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed:true);await f.QueueRecipeTestAsync();
        var lease=await f.ClaimRecipeAsync();Assert.False(lease.WasReplay);Assert.False(lease.CancellationRequested);
        using(var retry=await f.PostRecipeAsync("claim",f.RecipeClaim)) {
            Assert.Equal(HttpStatusCode.OK,retry.StatusCode);var same=(await retry.Content.ReadFromJsonAsync<ArtimationRecipeTestLease>())!;
            Assert.True(same.WasReplay);Assert.Equal(lease,same with{WasReplay=false});
        }
        var action=await f.AdmitRecipeAsync();Assert.NotNull(action.AuthoringTest);Assert.Equal(Guid.Empty,action.ArtimationVersionId);
        Assert.Equal(f.RecipeTestId,action.AuthoringTest!.TestRunId);Assert.Equal(lease.SnapshotId,action.AuthoringTest.SnapshotId);
        using(var next=await f.PostRecipeAsync(f.RecipeAttempt("invocations/next"))) {
            Assert.Equal(HttpStatusCode.OK,next.StatusCode);Assert.Empty((await next.Content.ReadFromJsonAsync<ArtimationRecipeTestAdmission>())!.Actions);
        }
        using(var premature=await f.PostRecipeAsync(f.RecipeAttempt("complete")))Assert.Equal(HttpStatusCode.Conflict,premature.StatusCode);
        foreach(var replay in new[]{false,true}) {
            using var result=await f.PostRecipeAsync(f.RecipeAttempt($"invocations/{action.InvocationId:D}/outcome"),f.RecipeOutcome(action));
            Assert.Equal(HttpStatusCode.OK,result.StatusCode);Assert.Equal("Succeeded",(await result.Content.ReadFromJsonAsync<ArtimationScheduleDecision>())!.State);
        }
        ArtimationRecipeTestCompletion terminal;
        using(var complete=await f.PostRecipeAsync(f.RecipeAttempt("complete"))) {
            Assert.Equal(HttpStatusCode.OK,complete.StatusCode);terminal=(await complete.Content.ReadFromJsonAsync<ArtimationRecipeTestCompletion>())!;
            Assert.Equal("Succeeded",terminal.State);Assert.NotNull(terminal.CompletionFingerprint);
        }
        using(var replay=await f.PostRecipeAsync(f.RecipeAttempt("complete"))) {
            Assert.Equal(HttpStatusCode.OK,replay.StatusCode);Assert.Equal(terminal,await replay.Content.ReadFromJsonAsync<ArtimationRecipeTestCompletion>());
        }
        await using var db=f.OpenTenant();Assert.Single(await db.Set<ArtimationRecipeTestClaim>().ToArrayAsync());Assert.Single(await db.Set<ArtimationRecipeTestInvocation>().ToArrayAsync());
        Assert.Empty(await db.ArtimationVersions.Where(x=>x.ArtimationDefinitionId==f.RecipeId).ToArrayAsync());
        Assert.Single(await db.ArtimationExecutionBindings.ToArrayAsync());Assert.Single(await db.ArtimationJobs.ToArrayAsync()); // Original fixture history only.
        Assert.Empty(await db.ArtimationActionInvocations.ToArrayAsync());Assert.Empty(await db.ArtimationInvocationOutputStages.ToArrayAsync());
    }
    [Theory]
    [InlineData("human")][InlineData("target")][InlineData("protocol")][InlineData("build")][InlineData("machine")]
    public async Task Foreign_or_changed_claim_authority_cannot_allocate_test_work(string change)
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed:true);await f.QueueRecipeTestAsync();
        var body=change switch{"protocol"=>f.RecipeClaim with{ProtocolVersion=99},"build"=>f.RecipeClaim with{BuildSha256=new('a',64)},"machine"=>f.RecipeClaim with{TargetMachineId=Guid.Empty},_=>f.RecipeClaim};
        using var result=await f.PostRecipeAsync("claim",body,change=="human"?f.HumanToken:null,change=="target"?Guid.NewGuid():null);
        Assert.Contains(result.StatusCode,new[]{HttpStatusCode.Unauthorized,HttpStatusCode.Forbidden});
        if(change is "human" or "target")Assert.Empty(f.Tenants.RequestedTargets);
        await using var db=f.OpenTenant();Assert.Empty(await db.Set<ArtimationRecipeTestClaim>().ToArrayAsync());Assert.Equal("Queued",(await db.Set<ArtimationRecipeTestRun>().SingleAsync()).State);
    }
    [Theory]
    [InlineData("permission")][InlineData("draft")][InlineData("source")][InlineData("workload")]
    public async Task Original_human_source_and_workload_authority_are_rechecked_after_claim(string change)
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed:true);await f.QueueRecipeTestAsync();await f.ClaimRecipeAsync();
        if(change=="source")await f.RevokeSourceAsync();else if(change=="workload")await f.DisableWorkloadAsync();
        else if(change=="permission") {
            await using var scope=f.App.Services.CreateAsyncScope();var central=scope.ServiceProvider.GetRequiredService<ArtyDbContext>();
            var p=await central.Permissions.SingleAsync(x=>x.Name==P.Validation.Test);central.RolePermissions.RemoveRange(await central.RolePermissions.Where(x=>x.PermissionId==p.Id).ToArrayAsync());await central.SaveChangesAsync();
        } else {
            await using var db=f.OpenTenant();var root=await db.ArtimationDefinitions.SingleAsync(x=>x.Id==f.RecipeId);
            root.ConcurrencyToken=Guid.NewGuid();await db.SaveChangesAsync();
        }
        using var result=await f.PostRecipeAsync(f.RecipeAttempt("invocations/next"));Assert.Contains(result.StatusCode,new[]{HttpStatusCode.Forbidden,HttpStatusCode.Conflict});
        await using var final=f.OpenTenant();Assert.Empty(await final.Set<ArtimationRecipeTestInvocation>().ToArrayAsync());
    }
    [Fact]
    public async Task Cancellation_acknowledgment_marks_unknown_native_outcomes_and_never_reports_success()
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed:true);await f.QueueRecipeTestAsync();await f.ClaimRecipeAsync();await f.AdmitRecipeAsync();
        await using(var db=f.OpenTenant()) {
            var run=await db.Set<ArtimationRecipeTestRun>().SingleAsync();run.CancellationRequested=true;run.ConcurrencyToken=Guid.NewGuid();await db.SaveChangesAsync();
        }
        using(var heartbeat=await f.PostRecipeAsync(f.RecipeAttempt("heartbeat"))) {
            Assert.Equal(HttpStatusCode.OK,heartbeat.StatusCode);Assert.True((await heartbeat.Content.ReadFromJsonAsync<ArtimationRecipeTestLease>())!.CancellationRequested);
        }
        using(var complete=await f.PostRecipeAsync(f.RecipeAttempt("complete"))) {
            Assert.Equal(HttpStatusCode.OK,complete.StatusCode);Assert.Equal("Cancelled",(await complete.Content.ReadFromJsonAsync<ArtimationRecipeTestCompletion>())!.State);
        }
        await using var final=f.OpenTenant();Assert.Equal("InDoubt",(await final.Set<ArtimationRecipeTestInvocation>().SingleAsync()).State);
    }
    [Fact]
    public async Task Expired_original_request_settles_unknown_without_replaying_work_even_after_source_revocation()
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed:true);await f.QueueRecipeTestAsync();await f.ClaimRecipeAsync();await f.AdmitRecipeAsync();
        await using(var db=f.OpenTenant()) {
            var run=await db.Set<ArtimationRecipeTestRun>().SingleAsync();run.LeaseExpiresAtUtc=DateTime.UtcNow.AddSeconds(-1);run.ConcurrencyToken=Guid.NewGuid();await db.SaveChangesAsync();
        }
        await f.RevokeSourceAsync();ArtimationRecipeTestCompletion? receipt=null;
        foreach(var retry in new[]{false,true}) {
            using var settled=await f.PostRecipeAsync("settlement",f.RecipeClaim);Assert.Equal(HttpStatusCode.OK,settled.StatusCode);
            var current=(await settled.Content.ReadFromJsonAsync<ArtimationRecipeTestCompletion>())!;Assert.Equal("InDoubt",current.State);
            if(retry)Assert.Equal(receipt,current);receipt=current;
        }
        using(var next=await f.PostRecipeAsync(f.RecipeAttempt("invocations/next")))Assert.Contains(next.StatusCode,new[]{HttpStatusCode.Forbidden,HttpStatusCode.Conflict});
        await using var final=f.OpenTenant();Assert.Single(await final.Set<ArtimationRecipeTestClaim>().ToArrayAsync());
        Assert.Equal("InDoubt",(await final.Set<ArtimationRecipeTestInvocation>().SingleAsync()).State);
    }
    [Theory]
    [InlineData("token")][InlineData("outputs")][InlineData("secret")]
    public async Task Invalid_observations_do_not_create_success_or_new_actions(string change)
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed:true);await f.QueueRecipeTestAsync();await f.ClaimRecipeAsync();var action=await f.AdmitRecipeAsync();
        var outputs=change=="outputs"?"{}":change=="secret"?"{\"password\":\"private-sentinel\"}":"{\"result\":{}}";
        using var response=await f.PostRecipeAsync(f.RecipeAttempt($"invocations/{action.InvocationId:D}/outcome"),f.RecipeOutcome(action,outputs,change=="token"?Guid.NewGuid():null));
        Assert.Equal(HttpStatusCode.Conflict,response.StatusCode);Assert.DoesNotContain("private-sentinel",await response.Content.ReadAsStringAsync());
        await using var db=f.OpenTenant();Assert.Equal("Running",(await db.Set<ArtimationRecipeTestInvocation>().SingleAsync()).State);Assert.Equal("Running",(await db.Set<ArtimationRecipeTestRun>().SingleAsync()).State);
    }
    [Fact]
    public async Task Same_request_cannot_change_the_original_machine_and_unknown_request_is_not_a_settlement()
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed:true);await f.QueueRecipeTestAsync();await f.ClaimRecipeAsync();
        using(var changed=await f.PostRecipeAsync("claim",f.RecipeClaim with{TargetMachineId=Guid.NewGuid()}))Assert.Equal(HttpStatusCode.Forbidden,changed.StatusCode);
        using(var foreign=await f.PostRecipeAsync("settlement",f.RecipeClaim with{TargetMachineId=Guid.NewGuid()}))Assert.Equal(HttpStatusCode.Forbidden,foreign.StatusCode);
        using(var unknown=await f.PostRecipeAsync("settlement",f.RecipeClaim with{RequestId=Guid.NewGuid()}))Assert.Equal(HttpStatusCode.NoContent,unknown.StatusCode);
    }
    [Fact]
    public async Task Published_script_is_delivered_privately_with_real_version_and_no_persisted_source_or_credentials()
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(script:true,unclaimed:true);await f.QueueRecipeTestAsync(true);await f.ClaimRecipeAsync();
        var action=await f.AdmitRecipeAsync();Assert.NotNull(action.PowerShell);Assert.NotNull(action.AuthoringTest);
        Assert.Equal(f.Script!.ScriptVersionId,action.PowerShell!.ScriptVersionId);Assert.Equal(Guid.Empty,action.ArtimationVersionId);
        Assert.Equal(ArtimationRunnerLeaseOperationSignedFixture.ScriptText,System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(action.PowerShell.ScriptContentBase64)));
        await using var db=f.OpenTenant();
        var snapshot=await db.Set<ArtimationRecipeTestSnapshot>().SingleAsync();var invocation=await db.Set<ArtimationRecipeTestInvocation>().SingleAsync();
        Assert.DoesNotContain(ArtimationRunnerLeaseOperationSignedFixture.ScriptText,snapshot.PayloadJson);
        Assert.DoesNotContain(ArtimationRunnerLeaseOperationSignedFixture.SyntheticSecrets.Credential,snapshot.PayloadJson+invocation.InputsJson);
    }
    [Theory]
    [InlineData("workload")][InlineData("script")]
    public async Task Authority_changes_during_credential_preparation_prevent_private_native_delivery(string change)
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(script:true,unclaimed:true);await f.QueueRecipeTestAsync(true);await f.ClaimRecipeAsync();
        f.Secrets.CredentialHook=change=="workload"?f.DisableWorkloadAsync:f.RetireScriptAsync;
        using var response=await f.PostRecipeAsync(f.RecipeAttempt("invocations/next"));
        Assert.Contains(response.StatusCode,new[]{HttpStatusCode.Forbidden,HttpStatusCode.Conflict});
        var body=await response.Content.ReadAsStringAsync();Assert.DoesNotContain(ArtimationRunnerLeaseOperationSignedFixture.ScriptText,body);
        Assert.DoesNotContain(ArtimationRunnerLeaseOperationSignedFixture.SyntheticSecrets.Credential,body);
        await using var db=f.OpenTenant();Assert.DoesNotContain(await db.Set<ArtimationRecipeTestInvocation>().ToArrayAsync(),x=>x.State=="Succeeded");
    }    [Fact]
    public async Task Claim_history_and_running_machine_attempt_and_build_pins_cannot_be_rewritten()
    {
        await using var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed:true);await f.QueueRecipeTestAsync();await f.ClaimRecipeAsync();
        foreach(var change in new[]{"claim","claim-delete","attempt","machine","build"}) {
            await using var db=f.OpenTenant();
            if(change.StartsWith("claim")) {
                var claim=await db.Set<ArtimationRecipeTestClaim>().SingleAsync();if(change=="claim-delete")db.Remove(claim);else claim.RequestId=Guid.NewGuid();
            } else {
                var run=await db.Set<ArtimationRecipeTestRun>().SingleAsync();
                if(change=="attempt")run.AttemptId=Guid.NewGuid();else if(change=="machine")run.TargetMachineId=Guid.NewGuid();else run.RunnerBuildSha256=new('b',64);
            }
            await Assert.ThrowsAsync<InvalidOperationException>(()=>db.SaveChangesAsync());
        }
    }}
