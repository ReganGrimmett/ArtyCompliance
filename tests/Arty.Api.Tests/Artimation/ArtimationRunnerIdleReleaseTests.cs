using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Endpoints;
using Arty.Api.Services.Artimation;
using Arty.Infrastructure.Artimation.Runner;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunnerIdleReleaseTests
{
    [Fact]
    public async Task Idle_release_preserves_revision_and_target_history_and_reopens_only_new_authority()
    {
        await using var f=new ArtimationRunnerSelectorTestDirectory();
        var next=f.Host with{BuildSha256=new string('c',64),ApplicationVersion="2.0.0",AllowInteractiveMicrosoftAuthentication=true};
        await using(var store=await f.OpenAsync()) {
            var request=Guid.NewGuid();await store.PersistPendingAsync(f.Target,request,default);
            await store.AcknowledgeNoWorkAsync(f.Target,request,default);
            await store.RebindIdleReleaseAsync(f.Host,next,f.Certificate);
            Assert.Equal(3,store.Snapshot.Revision);Assert.Equal(f.Target,Assert.Single(store.Snapshot.Targets).TargetOrganizationId);
            await Assert.ThrowsAsync<ArtimationRunnerHostException>(()=>store.PersistPendingAsync(f.Target,Guid.NewGuid(),default));
        }
        await Assert.ThrowsAsync<ArtimationRunnerHostException>(()=>f.OpenAsync());
        await using var reopened=await ArtimationRunnerAtomicSelectorStore.OpenAsync(f.Polling,next,f.Certificate);
        Assert.Equal(3,reopened.Snapshot.Revision);Assert.Equal("Idle",Assert.Single(reopened.Snapshot.Targets).Phase);
        Assert.Equal(ArtimationRunnerSelectorRules.ConfigurationFingerprint(next,f.Certificate),reopened.Snapshot.ConfigurationFingerprint);
    }
    [Theory][InlineData(false)][InlineData(true)]
    public async Task Pending_or_native_work_cannot_migrate_to_another_release(bool native)
    {
        await using var f=new ArtimationRunnerSelectorTestDirectory();await using var store=await f.OpenAsync();
        var claim=f.Claim(Guid.NewGuid());await store.PersistPendingAsync(f.Target,claim.RequestId,default);
        if(native)await store.PersistNativeMayHaveBegunAsync(claim,default);
        var bytes=await File.ReadAllBytesAsync(f.Path);
        var error=await Assert.ThrowsAsync<ArtimationRunnerHostException>(()=>store.RebindIdleReleaseAsync(f.Host,f.Host with{BuildSha256=new string('c',64)},f.Certificate));
        Assert.Equal("artimation.runner.host.release_not_idle",error.Code);Assert.Equal(bytes,await File.ReadAllBytesAsync(f.Path));
    }
    [Theory][InlineData("target")][InlineData("runner")][InlineData("api")][InlineData("timeout")][InlineData("machine")]
    public async Task Release_cannot_change_runtime_authority(string change)
    {
        await using var f=new ArtimationRunnerSelectorTestDirectory();await using var store=await f.OpenAsync();
        var next=change switch {
            "target"=>f.Host with{TargetOrganizationIds=[Guid.NewGuid()]},"runner"=>f.Host with{RunnerInstanceId=Guid.NewGuid()},
            "api"=>f.Host with{ApiBaseUri="https://foreign.example/"},"timeout"=>f.Host with{RequestTimeoutSeconds=1},
            _=>f.Host with{RunnerType="Windows",TargetMachineId=Guid.NewGuid()}};
        var bytes=await File.ReadAllBytesAsync(f.Path);
        await Assert.ThrowsAsync<ArtimationRunnerHostException>(()=>store.RebindIdleReleaseAsync(f.Host,next,f.Certificate));
        Assert.Equal(bytes,await File.ReadAllBytesAsync(f.Path));
    }
    [Theory][InlineData(false)][InlineData(true)]
    public async Task Uncertain_atomic_release_write_reopens_only_the_actually_persisted_release(bool afterMove)
    {
        await using var f=new ArtimationRunnerSelectorTestDirectory();await using(var initial=await f.OpenAsync()) { }
        var next=f.Host with{BuildSha256=new string('c',64)};
        await using(var store=await ArtimationRunnerAtomicSelectorStore.OpenCoreAsync(f.Polling,f.Host,f.Certificate,
            (temporary,destination,_)=>{if(afterMove)File.Move(temporary,destination,true);throw new IOException("private disk details");},default)) {
            var error=await Assert.ThrowsAsync<ArtimationRunnerHostException>(()=>store.RebindIdleReleaseAsync(f.Host,next,f.Certificate));
            Assert.DoesNotContain("private",error.ToString());
            await Assert.ThrowsAsync<ArtimationRunnerHostException>(()=>store.PersistPendingAsync(f.Target,Guid.NewGuid(),default));
        }
        await using var reopened=await ArtimationRunnerAtomicSelectorStore.OpenAsync(f.Polling,afterMove?next:f.Host,f.Certificate);
        Assert.Equal(afterMove?1:0,reopened.Snapshot.Revision);Assert.Equal("Idle",Assert.Single(reopened.Snapshot.Targets).Phase);
    }
    [Fact]
    public async Task Interrupted_uncommitted_release_can_return_to_previous_build_without_resetting_revision()
    {
        await using var f=new ArtimationRunnerSelectorTestDirectory();var next=f.Host with{BuildSha256=new string('c',64)};
        await using(var first=await f.OpenAsync())await first.RebindIdleReleaseAsync(f.Host,next,f.Certificate);
        await using(var recover=await ArtimationRunnerAtomicSelectorStore.OpenAsync(f.Polling,next,f.Certificate))await recover.RebindIdleReleaseAsync(next,f.Host,f.Certificate);
        await using var original=await f.OpenAsync();Assert.Equal(2,original.Snapshot.Revision);
        Assert.Equal("Idle",Assert.Single(original.Snapshot.Targets).Phase);
    }
    [Fact]
    public async Task Controlled_release_can_apply_only_the_server_owned_continuous_low_latency_polling_policy()
    {
        await using var f=new ArtimationRunnerSelectorTestDirectory();
        var previous=new ArtimationRunnerDeploymentOptions(f.Host,f.Certificate,f.Polling);
        var next=previous with{Polling=ArtimationInfrastructureDeploymentService.DeploymentPolling(f.Polling.StateDirectory)};
        ArtimationInfrastructureDeploymentService.ValidateReleaseConfigurations(previous,next,f.Target,"Web");
        Assert.True(next.Polling.RunContinuously);Assert.Equal(1,next.Polling.IdleDelaySeconds);
        Assert.Equal(10000,next.Polling.MaximumCycles);Assert.Equal(3,next.Polling.MaximumClaimAttempts);
        Assert.ThrowsAny<Exception>(()=>ArtimationInfrastructureDeploymentService.ValidateReleaseConfigurations(
            previous,next with{Polling=next.Polling with{IdleDelaySeconds=2}},f.Target,"Web"));
    }
    [Theory][InlineData("certificate")][InlineData("polling")][InlineData("target")]
    public async Task Deployment_release_cannot_replace_identity_state_directory_or_target(string change)
    {
        await using var f=new ArtimationRunnerSelectorTestDirectory();var previous=new ArtimationRunnerDeploymentOptions(f.Host,f.Certificate,f.Polling);
        var next=change switch {
            "certificate"=>previous with{Certificate=f.Certificate with{ClientId=Guid.NewGuid()}},
            "polling"=>previous with{Polling=f.Polling with{StateDirectory=Path.GetTempPath()}},
            _=>previous with{Host=f.Host with{TargetOrganizationIds=[Guid.NewGuid()]}}};
        Assert.ThrowsAny<Exception>(()=>ArtimationInfrastructureDeploymentService.ValidateReleaseConfigurations(previous,next,f.Target,"Web"));
    }
    [Theory][InlineData("TargetOrganizationId")][InlineData("BundleDirectory")][InlineData("Certificate")][InlineData("Script")][InlineData("BuildSha256")]
    public void Release_review_rejects_frontend_infrastructure_authority(string field)
    {
        var json="{\"RunnerType\":\"Web\",\"ReviewFingerprint\":\""+new string('a',64)+"\",\""+field+"\":\"injected\"}";
        Assert.Throws<JsonException>(()=>JsonSerializer.Deserialize<ArtimationInfrastructureEndpoints.RunnerReleaseReview>(json));
    }
    [Theory][InlineData(false,false)][InlineData(true,false)][InlineData(true,true)]
    public async Task Unreleased_capacity_including_expired_work_blocks_update_but_settled_history_remains(bool expired,bool released)
    {
        await using var db=new ArtyDbContext(new DbContextOptionsBuilder<ArtyDbContext>().UseInMemoryDatabase("release-"+Guid.NewGuid()).Options);
        var runner=new ArtimationRunnerRegistration{RunnerInstanceId=Guid.NewGuid(),RunnerType="Web"};db.Add(runner);
        var lease=new ArtimationRunnerCapacityLease{RunnerRegistrationId=runner.Id,RunnerInstanceId=runner.RunnerInstanceId,TargetOrganizationId=Guid.NewGuid(),JobId=Guid.NewGuid(),AttemptId=Guid.NewGuid(),LeaseToken=Guid.NewGuid(),ExpiresAtUtc=expired?DateTime.UtcNow.AddHours(-1):DateTime.UtcNow.AddMinutes(5),ReleasedAtUtc=released?DateTime.UtcNow:null};
        db.Add(lease);await db.SaveChangesAsync();
        if(released)Assert.Equal(runner.Id,(await ArtimationRunnerIdleReleaseFence.RequireAsync(db,runner.RunnerInstanceId,default)).Id);
        else Assert.Equal("artimation.deployment.release_capacity_pending",(await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>ArtimationRunnerIdleReleaseFence.RequireAsync(db,runner.RunnerInstanceId,default))).Code);
        Assert.Equal(lease.Id,(await db.ArtimationRunnerCapacityLeases.SingleAsync()).Id);
    }
    [Theory][InlineData("previous",false)][InlineData("next",true)]
    public async Task Crash_recovery_uses_committed_registration_instead_of_config_file_or_elapsed_time(string state,bool committed)
    {
        await using var f=new ArtimationRunnerSelectorTestDirectory();var next=f.Host with{BuildSha256=new string('c',64),ApplicationVersion="2.0.0"};
        var persisted=state=="previous"?f.Host:next;
        var row=new ArtimationRunnerRegistration{RunnerInstanceId=persisted.RunnerInstanceId,RunnerType=persisted.RunnerType,ApplicationVersion=persisted.ApplicationVersion,BuildSha256=persisted.BuildSha256};
        Assert.Equal(committed,ArtimationInfrastructureDeploymentService.DetermineCommittedRelease(row,f.Host,next));
    }
    [Theory][InlineData("third-build")][InlineData("foreign-runner")][InlineData("wrong-type")][InlineData("same-build")]
    public async Task Crash_recovery_rejects_unrecognized_or_ambiguous_release_history(string state)
    {
        await using var f=new ArtimationRunnerSelectorTestDirectory();var next=f.Host with{BuildSha256=state=="same-build"?f.Host.BuildSha256:new string('c',64)};
        var row=new ArtimationRunnerRegistration{RunnerInstanceId=state=="foreign-runner"?Guid.NewGuid():f.Host.RunnerInstanceId,RunnerType=state=="wrong-type"?"Windows":f.Host.RunnerType,ApplicationVersion=f.Host.ApplicationVersion,BuildSha256=state=="third-build"?new string('d',64):f.Host.BuildSha256};
        Assert.Throws<ArtimationRunnerWorkloadException>(()=>ArtimationInfrastructureDeploymentService.DetermineCommittedRelease(row,f.Host,next));
    }
}