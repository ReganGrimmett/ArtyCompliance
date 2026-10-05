using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Infrastructure.Artimation.Runner;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Services.Artimation;
public sealed partial class ArtimationRecipeTestRunnerService
{
    private static async Task<bool> SettleUnknownActionsAsync(TenantDbContext db,ArtimationRecipeTestRun run,bool all,CancellationToken ct)
    {
        var now=Now;
        var rows=await db.Set<ArtimationRecipeTestInvocation>().Where(x=>x.TestRunId==run.Id&&x.AttemptId==run.AttemptId&&x.State=="Running"&&(all||x.NotAfterUtc<=now)).ToArrayAsync(ct);
        foreach(var row in rows) {
            row.State="InDoubt";row.CompletedAtUtc=now;row.FailureCode="artimation.recipe.test.action_outcome_unknown";row.ConcurrencyToken=Guid.NewGuid();
        }
        if(rows.Length>0)run.ConcurrencyToken=Guid.NewGuid();return rows.Length>0;
    }
    private static ArtimationRecipeTestCompletion Completion(ArtimationRecipeTestRun run,ArtimationRecipeTestClaim claim,ArtimationRecipeTestSnapshotPayload payload)=>new(run.Id,run.TargetOrganizationId,run.ExecutionId,run.State,
        run.CancellationRequested,run.CompletedAtUtc,run.CompletionFingerprint,claim.RequestId,run.SnapshotId,claim.AttemptId,claim.RunnerInstanceId,claim.TargetMachineId,
        ArtimationRecipeTestLeaseRules.Fingerprint(Lease(run,payload,claim.ProtocolVersion,false,claim.RequestId)));
    private static void RequireClaimSelector(ArtimationRecipeTestClaim claim,ArtimationRunnerWorkloadClaimPin pin,ArtimationRunnerLeaseRequest envelope,Guid attempt)
    {
        if(claim.Fingerprint!=ArtimationRecipeTestClaimRules.Compute(claim)||claim.WorkloadBindingId!=pin.BindingId||claim.WorkloadIdentityFingerprint!=pin.IdentityFingerprint||
            claim.RunnerInstanceId!=pin.Registration.RunnerInstanceId||claim.AttemptId!=attempt||claim.LeaseToken!=envelope.LeaseToken||
            claim.ProtocolVersion!=envelope.ProtocolVersion||claim.ApplicationVersion!=envelope.ApplicationVersion||claim.BuildSha256!=envelope.BuildSha256)throw Denied();
    }
    private async Task<ArtimationRecipeTestCompletion?> ReadTerminalAsync(HttpContext request,Guid target,Guid testRunId,Guid attempt,
        ArtimationRunnerLeaseRequest envelope,CancellationToken ct)
    {
        var pin=await ArtimationRunnerWorkloadClaimPin.CreateAsync(request,identities,controlPlanes,ct);RequireEnvelope(pin,envelope);
        await runnerAuthority.RequireTargetScopeAsync(pin.Registration,target,ct);
        await using var fence=await pin.AcquireAsync(ct);await using var tenant=await runtimeTenants.OpenAsync(target,ct);
        var claim=await tenant.Db.Set<ArtimationRecipeTestClaim>().AsNoTracking().SingleOrDefaultAsync(x=>x.TestRunId==testRunId&&x.TargetOrganizationId==target,ct)??throw Denied();
        RequireClaimSelector(claim,pin,envelope,attempt);
        var run=await tenant.Db.Set<ArtimationRecipeTestRun>().AsNoTracking().SingleAsync(x=>x.Id==testRunId&&x.TargetOrganizationId==target,ct);
        if(run.AttemptId!=claim.AttemptId||run.RunnerInstanceId!=claim.RunnerInstanceId||run.LeaseToken!=claim.LeaseToken||run.TargetMachineId!=claim.TargetMachineId)throw Denied();
        await pin.RequireCurrentAsync(pin.Registration,ct);await runnerAuthority.RequireTargetScopeAsync(pin.Registration,target,ct);
        if(run.State=="Running")return null;
        await capacity.ReleaseAsync(claim.RunnerInstanceId,target,run.Id,claim.AttemptId,claim.LeaseToken,"RecipeTestCompleted",ct);
        return Completion(run,claim,await SnapshotAsync(tenant.Db,run,ct));
    }
    // Recovery records only metadata. It never admits, retries, delivers or asserts success for a native action.
    // Source/user revocation does not prevent settling the original runner's expired request as unknown.
    internal async Task<ArtimationRecipeTestCompletion?> ReadSettlementAsync(HttpContext request,Guid target,
        ArtimationRecipeTestClaimRequest envelope,CancellationToken ct)
    {
        if(target==Guid.Empty||envelope.RequestId==Guid.Empty||envelope.TargetMachineId==Guid.Empty)throw Denied();
        var pin=await ArtimationRunnerWorkloadClaimPin.CreateAsync(request,identities,controlPlanes,ct);
        RequireEnvelope(pin,new(Guid.Empty,envelope.ProtocolVersion,envelope.ApplicationVersion,envelope.BuildSha256));
        await runnerAuthority.RequireTargetScopeAsync(pin.Registration,target,ct);
        await using var fence=await pin.AcquireAsync(ct);await using var tenant=await runtimeTenants.OpenAsync(target,ct);var db=tenant.Db;
        var claim=await db.Set<ArtimationRecipeTestClaim>().AsNoTracking().SingleOrDefaultAsync(x=>x.TargetOrganizationId==target&&x.RequestId==envelope.RequestId,ct);
        if(claim is null)return null;
        var fingerprint=Arty.Application.Artimation.ArtimationFingerprint.ComputeObject(new{Purpose="RecipeAuthoringTest",target,envelope.RequestId,envelope.TargetMachineId,
            envelope.ProtocolVersion,envelope.ApplicationVersion,envelope.BuildSha256,pin.BindingId,pin.IdentityFingerprint,pin.Registration.RunnerInstanceId});
        RequireReplay(claim,pin,envelope,fingerprint);
        await using var transaction=db.Database.IsRelational()?await db.Database.BeginTransactionAsync(ct):null;
        if(db.Database.IsNpgsql())await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM artimation_recipe_test_runs WHERE \"Id\"={claim.TestRunId} FOR UPDATE",ct);
        var run=await db.Set<ArtimationRecipeTestRun>().SingleAsync(x=>x.Id==claim.TestRunId&&x.TargetOrganizationId==target,ct);
        if(run.AttemptId!=claim.AttemptId||run.RunnerInstanceId!=claim.RunnerInstanceId||run.LeaseToken!=claim.LeaseToken||run.TargetMachineId!=claim.TargetMachineId)throw Denied();
        if(run.State=="Running") {
            if(run.LeaseExpiresAtUtc>Now&&run.AdmittedNotAfterUtc>Now)return null;
            await SettleUnknownActionsAsync(db,run,true,ct);
            var hadActions=await db.Set<ArtimationRecipeTestInvocation>().AnyAsync(x=>x.TestRunId==run.Id&&x.AttemptId==run.AttemptId,ct);
            run.State=run.CancellationRequested?"Cancelled":hadActions?"InDoubt":"TimedOut";
            run.CompletedAtUtc=Now;run.FailureCode="artimation.recipe.test.lease_expired";run.ConcurrencyToken=Guid.NewGuid();
            run.CompletionFingerprint=Arty.Application.Artimation.ArtimationFingerprint.ComputeObject(new{Purpose="RecipeAuthoringTest",run.Id,run.SnapshotId,run.ExecutionId,run.AttemptId,run.State,run.FailureCode,run.CompletedAtUtc});
            db.ArtimationAuditEvents.Add(new(){EventType="artimation.recipe.test_recovered",ArtimationDefinitionId=run.RecipeDefinitionId,
                UserId=run.RequestedByUserId,ActorOrganizationId=target,TargetOrganizationId=target,AccessPath="DirectMember",OccurredAtUtc=Now,
                MetadataJson=JsonSerializer.Serialize(new{run.Id,run.SnapshotId,run.State,run.CompletionFingerprint},Json)});
            await db.SaveChangesAsync(ct);await pin.RequireCurrentAsync(pin.Registration,ct);await runnerAuthority.RequireTargetScopeAsync(pin.Registration,target,ct);
            if(transaction is not null)await transaction.CommitAsync(ct);
        }
        await pin.RequireCurrentAsync(pin.Registration,ct);await runnerAuthority.RequireTargetScopeAsync(pin.Registration,target,ct);
        await capacity.ReleaseAsync(claim.RunnerInstanceId,target,run.Id,claim.AttemptId,claim.LeaseToken,"RecipeTestSettled",ct);
        return Completion(run,claim,await SnapshotAsync(db,run,ct));
    }
}