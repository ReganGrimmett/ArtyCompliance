using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Infrastructure.Artimation.Runner;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
namespace Arty.Api.Services.Artimation;
public sealed partial class ArtimationRecipeTestRunnerService
{
    internal async Task<ArtimationRecipeTestLease?> ClaimAsync(HttpContext request,Guid target,
        ArtimationRecipeTestClaimRequest envelope,CancellationToken ct)
    {
        if(target==Guid.Empty||envelope.RequestId==Guid.Empty||envelope.TargetMachineId==Guid.Empty)throw Denied();
        var pin=await ArtimationRunnerWorkloadClaimPin.CreateAsync(request,identities,controlPlanes,ct);
        var transport=new ArtimationRunnerLeaseRequest(Guid.Empty,envelope.ProtocolVersion,envelope.ApplicationVersion,envelope.BuildSha256);
        RequireEnvelope(pin,transport);await runnerAuthority.RequireTargetScopeAsync(pin.Registration,target,ct);
        var fingerprint=ArtimationFingerprint.ComputeObject(new{Purpose="RecipeAuthoringTest",target,envelope.RequestId,envelope.TargetMachineId,
            envelope.ProtocolVersion,envelope.ApplicationVersion,envelope.BuildSha256,pin.BindingId,pin.IdentityFingerprint,pin.Registration.RunnerInstanceId});
        Guid? claimedRun=null;Guid? claimedAttempt=null;Guid? claimedLease=null;var replay=false;
        await using(var tenant=await runtimeTenants.OpenAsync(target,ct)) {
            var db=tenant.Db;
            var prior=await db.Set<ArtimationRecipeTestClaim>().AsNoTracking().SingleOrDefaultAsync(x=>x.TargetOrganizationId==target&&x.RequestId==envelope.RequestId,ct);
            if(prior is not null) {
                RequireReplay(prior,pin,envelope,fingerprint);claimedRun=prior.TestRunId;claimedAttempt=prior.AttemptId;claimedLease=prior.LeaseToken;replay=true;
            } else {
                var candidates=await db.Set<ArtimationRecipeTestRun>().AsNoTracking().Where(x=>x.TargetOrganizationId==target&&x.State=="Queued"&&!x.CancellationRequested&&x.AdmittedNotAfterUtc>Now)
                    .OrderBy(x=>x.CreatedAtUtc).ThenBy(x=>x.Id).Take(20).ToArrayAsync(ct);
                foreach(var selected in candidates) {
                    ct.ThrowIfCancellationRequested();var payload=await SnapshotAsync(db,selected,ct);
                    var eligible=await registry.GetEligibleAsync(pin.Registration.RunnerInstanceId,target,target,"DirectMember",payload.Plan.RunnerType,payload.Connection.CloudEnvironment,Now,ct);
                    if(eligible is null)continue;
                    await using var connection=await connections.AcquireAsync(db,target,payload.Connection.ConnectionId,payload.Connection.ConnectionVersionId,payload.Connection.Fingerprint,ct);
                    IDbContextTransaction? transaction=null;
                    try {
                        if(db.Database.IsRelational()&&db.Database.CurrentTransaction is null)transaction=await db.Database.BeginTransactionAsync(ct);
                        if(db.Database.IsNpgsql()) {
                            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({target.ToString()+envelope.RequestId.ToString()}, 0))",ct);
                            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM artimation_recipe_test_runs WHERE \"Id\"={selected.Id} FOR UPDATE",ct);
                            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM artimation_connections WHERE \"Id\"={payload.Connection.ConnectionId} FOR SHARE",ct);
                        }
                        prior=await db.Set<ArtimationRecipeTestClaim>().AsNoTracking().SingleOrDefaultAsync(x=>x.TargetOrganizationId==target&&x.RequestId==envelope.RequestId,ct);
                        if(prior is not null) {
                            RequireReplay(prior,pin,envelope,fingerprint);claimedRun=prior.TestRunId;claimedAttempt=prior.AttemptId;claimedLease=prior.LeaseToken;replay=true;break;
                        }
                        var run=await db.Set<ArtimationRecipeTestRun>().SingleAsync(x=>x.Id==selected.Id&&x.TargetOrganizationId==target,ct);
                        if(run.State!="Queued"||run.CancellationRequested||run.AdmittedNotAfterUtc<=Now) {db.Entry(run).State=EntityState.Detached;continue;}
                        await RequireDraftAsync(db,run,payload,ct);
                        await using var owner=await owners.AcquireRecipeTestOwnerAsync(target,run.RequestedByUserId,RequiredPermissions(payload),connection,ct);
                        await using var bindingFence=await pin.AcquireAsync(ct);
                        await connections.RequireAsync(db,target,payload.Connection.ConnectionId,payload.Connection.ConnectionVersionId,payload.Connection.Fingerprint,ct);
                        var now=Now;var attempt=Guid.NewGuid();var lease=Guid.NewGuid();var expiry=new[]{now.AddSeconds(90),run.AdmittedNotAfterUtc}.Min();
                        var reservation=await capacity.TryAcquireAsync(eligible.RunnerInstanceId,eligible.ConcurrencyToken,target,run.Id,attempt,lease,expiry,ct);
                        if(reservation is null) {db.Entry(run).State=EntityState.Detached;continue;}
                        // Capacity is bounded. If commit outcome becomes uncertain, never release or reset a possibly committed claim.
                        run.State="Running";run.StartedAtUtc=now;run.RunnerInstanceId=eligible.RunnerInstanceId;run.TargetMachineId=envelope.TargetMachineId;
                        run.AttemptId=attempt;run.LeaseToken=lease;run.LeaseExpiresAtUtc=expiry;run.RunnerApplicationVersion=envelope.ApplicationVersion;
                        run.RunnerBuildSha256=envelope.BuildSha256;run.ConcurrencyToken=Guid.NewGuid();
                        var receipt=new ArtimationRecipeTestClaim{TestRunId=run.Id,TargetOrganizationId=target,RequestId=envelope.RequestId,RequestFingerprint=fingerprint,
                            RunnerInstanceId=eligible.RunnerInstanceId,TargetMachineId=envelope.TargetMachineId,AttemptId=attempt,LeaseToken=lease,
                            WorkloadBindingId=pin.BindingId,WorkloadIdentityFingerprint=pin.IdentityFingerprint,ProtocolVersion=envelope.ProtocolVersion,
                            ApplicationVersion=envelope.ApplicationVersion,BuildSha256=envelope.BuildSha256,CreatedAtUtc=now,OriginalLeaseExpiresAtUtc=expiry};
                        receipt.Fingerprint=ArtimationRecipeTestClaimRules.Compute(receipt);db.Add(receipt);
                        db.ArtimationAuditEvents.Add(new(){EventType="artimation.recipe.test_claimed",ArtimationDefinitionId=run.RecipeDefinitionId,
                            UserId=run.RequestedByUserId,ActorOrganizationId=target,TargetOrganizationId=target,AccessPath="DirectMember",OccurredAtUtc=now,
                            MetadataJson=JsonSerializer.Serialize(new{run.Id,run.SnapshotId,RunnerInstanceId=eligible.RunnerInstanceId,AttemptId=attempt,envelope.RequestId,payload.Scope.Fingerprint},Json)});
                        await db.SaveChangesAsync(ct);await RequireDraftAsync(db,run,payload,ct);await owner.RequireForCommitAsync(ct);
                        await connections.RequireAsync(db,target,payload.Connection.ConnectionId,payload.Connection.ConnectionVersionId,payload.Connection.Fingerprint,ct);
                        if(!await capacity.HasActiveLeaseAsync(eligible.RunnerInstanceId,target,run.Id,attempt,lease,ct))throw Denied();
                        await runnerAuthority.RequireTargetScopeAsync(pin.Registration,target,ct);await pin.RequireCurrentAsync(pin.Registration,ct);
                        if(expiry<=Now||run.AdmittedNotAfterUtc<=Now)throw Denied();
                        if(transaction is not null)await transaction.CommitAsync(ct);else if(connection.OwnsTenantTransaction)await connection.CommitAsync(ct);
                        claimedRun=run.Id;claimedAttempt=attempt;claimedLease=lease;break;
                    }
                    finally {if(transaction is not null)await transaction.DisposeAsync();}
                }
            }
        }
        if(!claimedRun.HasValue)return null;
        // Reopen fresh authority for exact post-commit handoff; denial never erases the committed original request.
        await using var operation=await OpenAsync(request,target,claimedRun.Value,claimedAttempt!.Value,transport with{LeaseToken=claimedLease!.Value},ct);
        if(operation.Run.CancellationRequested)throw Conflict();await operation.RequireCurrentAsync(ct);
        return Lease(operation.Run,operation.Payload,envelope.ProtocolVersion,replay,operation.Claim.RequestId);
    }
    private static void RequireReplay(ArtimationRecipeTestClaim prior,ArtimationRunnerWorkloadClaimPin pin,
        ArtimationRecipeTestClaimRequest envelope,string fingerprint)
    {
        if(prior.Fingerprint!=ArtimationRecipeTestClaimRules.Compute(prior)||prior.RequestFingerprint!=fingerprint||prior.WorkloadBindingId!=pin.BindingId||
            prior.WorkloadIdentityFingerprint!=pin.IdentityFingerprint||prior.RunnerInstanceId!=pin.Registration.RunnerInstanceId||
            prior.TargetMachineId!=envelope.TargetMachineId||prior.ProtocolVersion!=envelope.ProtocolVersion||prior.ApplicationVersion!=envelope.ApplicationVersion||prior.BuildSha256!=envelope.BuildSha256)throw Denied();
    }
    private static ArtimationRecipeTestLease Lease(ArtimationRecipeTestRun run,ArtimationRecipeTestSnapshotPayload payload,int protocol,bool replay,Guid requestId)=>new(
        run.Id,run.SnapshotId,run.TargetOrganizationId,run.ExecutionId,run.AttemptId!.Value,run.RunnerInstanceId!.Value,run.TargetMachineId!.Value,
        run.LeaseToken!.Value,run.LeaseExpiresAtUtc!.Value,protocol,run.RunnerApplicationVersion!,run.RunnerBuildSha256!,payload.TimeoutSeconds,run.AdmittedNotAfterUtc,replay,run.CancellationRequested,requestId);
}