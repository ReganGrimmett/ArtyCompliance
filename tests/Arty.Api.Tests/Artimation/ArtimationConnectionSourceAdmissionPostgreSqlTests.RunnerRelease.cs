using Arty.Application.Artimation.Orchestration;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationConnectionSourceAdmissionPostgreSqlTests
{
    [Theory][InlineData(false)][InlineData(true)]
    public Task PostgreSql_runner_release_fence_blocks_capacity_claim_until_commit_or_rollback(bool commit)=>RunAsync(async(f,ct)=> {
        await using var owner=f.OpenReleaseControl();
        var runner=new ArtimationRunnerRegistration{RunnerInstanceId=Guid.NewGuid(),RunnerType="Web",ScopeType="Organization",ScopeOrganizationId=f.Target,
            AllowedCloudEnvironmentsJson="[\"Commercial\"]",ApplicationVersion="1.0.0",BuildSha256=new string('a',64),ProtocolVersion=ArtimationProtocol.CurrentVersion};
        owner.Add(runner);await owner.SaveChangesAsync(ct);owner.ChangeTracker.Clear();
        await using var transaction=await owner.Database.BeginTransactionAsync(ct);
        var pinned=await ArtimationRunnerIdleReleaseFence.RequireAsync(owner,runner.RunnerInstanceId,ct);
        await using var claimant=f.OpenReleaseControl();await claimant.Database.OpenConnectionAsync(ct);
        var pid=((Npgsql.NpgsqlConnection)claimant.Database.GetDbConnection()).ProcessID;
        var acquire=new ArtimationRunnerCapacityLeaseService(claimant).TryAcquireAsync(runner.RunnerInstanceId,runner.ConcurrencyToken,
            f.Target,Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),DateTime.UtcNow.AddMinutes(2),ct);
        await f.WaitForBlockingAsync(pid,ct);Assert.False(acquire.IsCompleted);
        if(commit) {pinned.BuildSha256=new string('b',64);pinned.ConcurrencyToken=Guid.NewGuid();await owner.SaveChangesAsync(ct);await transaction.CommitAsync(ct);}
        else await transaction.RollbackAsync(ct);
        var result=await acquire.WaitAsync(TimeSpan.FromSeconds(15),ct);
        if(commit)Assert.Null(result);else Assert.NotNull(result);
        await using var outside=f.OpenReleaseControl();
        Assert.Equal(commit?new string('b',64):new string('a',64),(await outside.ArtimationRunnerRegistrations.SingleAsync(ct)).BuildSha256);
        Assert.Equal(commit?0:1,await outside.ArtimationRunnerCapacityLeases.CountAsync(ct));
    });
    [Theory][InlineData(false)][InlineData(true)]
    public Task PostgreSql_runner_release_denies_expired_unreleased_capacity_and_preserves_settled_history(bool released)=>RunAsync(async(f,ct)=> {
        await using var db=f.OpenReleaseControl();var runner=new ArtimationRunnerRegistration{RunnerInstanceId=Guid.NewGuid(),RunnerType="Web"};db.Add(runner);
        var lease=new ArtimationRunnerCapacityLease{RunnerRegistrationId=runner.Id,RunnerInstanceId=runner.RunnerInstanceId,TargetOrganizationId=f.Target,
            JobId=Guid.NewGuid(),AttemptId=Guid.NewGuid(),LeaseToken=Guid.NewGuid(),ExpiresAtUtc=DateTime.UtcNow.AddHours(-1),ReleasedAtUtc=released?DateTime.UtcNow:null};
        db.Add(lease);await db.SaveChangesAsync(ct);db.ChangeTracker.Clear();await using var transaction=await db.Database.BeginTransactionAsync(ct);
        if(released)Assert.Equal(runner.Id,(await ArtimationRunnerIdleReleaseFence.RequireAsync(db,runner.RunnerInstanceId,ct)).Id);
        else Assert.Equal("artimation.deployment.release_capacity_pending",(await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>ArtimationRunnerIdleReleaseFence.RequireAsync(db,runner.RunnerInstanceId,ct))).Code);
        await transaction.RollbackAsync(ct);Assert.Equal(lease.Id,(await db.ArtimationRunnerCapacityLeases.SingleAsync(ct)).Id);
    });
    private sealed partial class Fixture
    {
        public ArtyDbContext OpenReleaseControl()=>new(_central.Options<ArtyDbContext>());
    }
}