using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using P=Arty.Application.Security.ArtyPermissions.Artimation;
using CommandRow=Arty.Api.Data.Tenant.Entities.ArtimationLiveRecordingCommand;
namespace Arty.Api.Services.Artimation;

/// <summary>Original-owner manual browser authority; no production execution/evidence privileges. Claims are never reassigned.</summary>
public sealed class ArtimationLiveRecorderRunnerService(
    ArtimationRunnerWorkloadIdentityResolver identities,IArtimationConnectionControlPlaneScopeFactory controlPlanes,
    IArtimationConnectionRuntimeTenantScopeFactory runtimeTenants,ArtimationRunnerLeaseOperationAuthority runnerAuthority,
    IArtimationConnectionExecutionAuthority connections,ArtimationStoredActorAuthority owners,
    ArtimationRunnerRegistryService registry,ArtimationRunnerCapacityLeaseService capacity,IArtimationScriptContentProtector protector)
{
    private IArtimationConnectionExecutionAuthority Connections=>connections;
    private ArtimationRunnerCapacityLeaseService Capacity=>capacity;
    private ArtimationRunnerLeaseOperationAuthority RunnerAuthority=>runnerAuthority;
    private static DateTime Now {get{var time=DateTime.UtcNow;return new(time.Ticks-time.Ticks%10,DateTimeKind.Utc);}}
    private static ArtimationDispatchException Denied()=>new(403,"artimation.recording.live.authority_invalid","Live recording authority is unavailable.");
    private static ArtimationDispatchException Changed()=>new(409,"artimation.recording.live.changed","Live recording changed; uncertain browser actions cannot be replayed.");
    private static ArtimationActorContext Actor(ArtimationRecordingSession row)=>new(row.ActorUserId,row.OwnerOrganizationId,row.OwnerOrganizationId,"DirectMember",null,null);
    internal static string ClaimFingerprint(ArtimationLiveRecordingClaim c)=>ArtimationFingerprint.ComputeObject(new{
        Purpose=ArtimationLiveRecordingRules.Purpose,c.SessionId,c.TargetOrganizationId,c.RequestId,c.RunnerInstanceId,c.TargetMachineId,c.AttemptId,c.LeaseToken,
        c.WorkloadBindingId,c.WorkloadIdentityFingerprint,c.ProtocolVersion,c.ApplicationVersion,c.BuildSha256,c.RequestFingerprint,c.ContextFingerprint,c.CreatedAtUtc,c.ExpiresAtUtc});
    private static void RequireEnvelope(ArtimationRunnerWorkloadClaimPin pin,ArtimationLiveRecordingEnvelope e)
    {
        if(pin.Registration.RunnerType!=ArtimationRunnerTypes.Web||e.ProtocolVersion!=ArtimationProtocol.CurrentVersion||
            pin.Registration.ProtocolVersion!=e.ProtocolVersion||pin.Registration.ApplicationVersion!=e.ApplicationVersion||pin.Registration.BuildSha256!=e.BuildSha256)throw Denied();
    }
    internal async Task<ArtimationLiveRecordingLease?> ClaimAsync(HttpContext request,Guid target,ArtimationLiveRecordingClaimRequest e,CancellationToken ct)
    {
        if(target==Guid.Empty||e.RequestId==Guid.Empty||e.TargetMachineId==Guid.Empty)throw Denied();
        var pin=await ArtimationRunnerWorkloadClaimPin.CreateAsync(request,identities,controlPlanes,ct);
        var envelope=new ArtimationLiveRecordingEnvelope(Guid.Empty,e.ProtocolVersion,e.ApplicationVersion,e.BuildSha256);
        RequireEnvelope(pin,envelope);await runnerAuthority.RequireTargetScopeAsync(pin.Registration,target,ct);
        var fp=ArtimationFingerprint.ComputeObject(new{Purpose=ArtimationLiveRecordingRules.Purpose,target,e,pin.BindingId,pin.IdentityFingerprint,pin.Registration.RunnerInstanceId});
        Guid? selected=null;Guid token=Guid.Empty;bool replay=false;
        await using(var tenant=await runtimeTenants.OpenAsync(target,ct)) {
            var db=tenant.Db;
            var previous=await db.Set<ArtimationLiveRecordingClaim>().AsNoTracking().SingleOrDefaultAsync(x=>x.TargetOrganizationId==target&&x.RequestId==e.RequestId,ct);
            if(previous is not null) {
                if(previous.RequestFingerprint!=fp||previous.Fingerprint!=ClaimFingerprint(previous))throw Denied();
                selected=previous.SessionId;token=previous.LeaseToken;replay=true;
            }else {
                var candidates=await db.ArtimationRecordingSessions.AsNoTracking().Where(x=>x.OwnerOrganizationId==target&&x.State=="Recording"&&x.LiveRequested&&x.ExpiresAtUtc>Now&&
                    !db.Set<ArtimationLiveRecordingClaim>().Any(c=>c.SessionId==x.Id)).OrderBy(x=>x.CreatedAtUtc).Take(20).Select(x=>x.Id).ToArrayAsync(ct);
                foreach(var session in candidates) {
                    await using var op=await OpenContextAsync(request,target,session,envelope,null,ct);
                    if(await op.Db.Set<ArtimationLiveRecordingClaim>().AnyAsync(x=>x.SessionId==session,ct))continue;
                    var eligible=await registry.GetEligibleAsync(pin.Registration.RunnerInstanceId,target,target,"DirectMember",ArtimationRunnerTypes.Web,op.Context.CloudEnvironment,Now,ct);
                    if(eligible is null)continue;
                    var c=new ArtimationLiveRecordingClaim{SessionId=session,TargetOrganizationId=target,RequestId=e.RequestId,RunnerInstanceId=pin.Registration.RunnerInstanceId,
                        TargetMachineId=e.TargetMachineId,AttemptId=Guid.NewGuid(),LeaseToken=Guid.NewGuid(),WorkloadBindingId=pin.BindingId,WorkloadIdentityFingerprint=pin.IdentityFingerprint,
                        ProtocolVersion=e.ProtocolVersion,ApplicationVersion=e.ApplicationVersion,BuildSha256=e.BuildSha256,RequestFingerprint=fp,
                        ContextFingerprint=op.Row.ContextFingerprint,CreatedAtUtc=Now,ExpiresAtUtc=op.Row.ExpiresAtUtc};
                    if(await capacity.TryAcquireAsync(c.RunnerInstanceId,eligible.ConcurrencyToken,target,session,c.AttemptId,c.LeaseToken,c.ExpiresAtUtc,ct) is null)continue;
                    c.Fingerprint=ClaimFingerprint(c);op.Db.Add(c);Audit(op,"artimation.recording.live_claimed",c.AttemptId);await op.CommitAsync(ct);
                    selected=session;token=c.LeaseToken;break;
                }
            }
        }
        if(selected is null)return null;
        // Never return a private/browser handoff using stale pre-commit authority.
        await using var fresh=await OpenContextAsync(request,target,selected.Value,envelope with{LeaseToken=token},true,ct);
        await fresh.RequireCurrentAsync(ct);return Lease(fresh.Claim!,fresh.Context,replay);
    }
    internal async Task<ArtimationLiveRecordingLease> CurrentAsync(HttpContext request,Guid target,Guid session,ArtimationLiveRecordingEnvelope e,CancellationToken ct)
    {
        await using var op=await OpenContextAsync(request,target,session,e,true,ct);await op.RequireCurrentAsync(ct);
        return Lease(op.Claim!,op.Context,false);
    }
    internal async Task<ArtimationLiveRecordingDelivery> NextAsync(HttpContext request,Guid target,Guid session,ArtimationLiveRecordingEnvelope e,CancellationToken ct)
    {
        Arty.Application.Artimation.Recording.ArtimationLiveRecordingCommand? delivery=null;
        await using(var op=await OpenContextAsync(request,target,session,e,true,ct)) {
            var command=await op.Db.Set<CommandRow>().SingleOrDefaultAsync(x=>x.SessionId==session&&(x.State=="Queued"||x.State=="Executing"),ct);
            if(command?.State=="Executing")throw Changed(); // Admission uncertainty never permits another native action.
            if(command is not null) {
                var action=JsonSerializer.Deserialize<ArtimationRecordedAction>(command.ActionJson)??throw Denied();
                var p=JsonSerializer.Deserialize<ArtimationProtectedScriptContent>(command.ProtectedVariablesJson??throw Denied())??throw Denied();
                var privateJson=await protector.UnprotectAsync(target,command.Id,"live-recording-variables",p.Ciphertext,p.KeyId,p.Algorithm,ct);
                var privateValues=JsonSerializer.Deserialize<LiveRecordingPrivateVariables>(privateJson)??throw Denied();
                var values=privateValues.VariablesJson;
                if(command.Fingerprint!=ArtimationFingerprint.ComputeObject(new{session,ExpectedConcurrencyToken=privateValues.QueueExpectedToken,action,variables=values}))throw Denied();
                _=ArtimationLiveRecordingRules.NormalizeVariables(action,values);
                command.State="Executing";command.AdmittedAtUtc=Now;command.ConcurrencyToken=Guid.NewGuid();
                Audit(op,"artimation.recording.live_action_admitted",command.Id);await op.CommitAsync(ct);delivery=new(command.Id,command.ExpectedRecordingConcurrencyToken,action,values);
            }
        }
        // Dispose old fences, then reacquire fresh post-commit owner/source/workload/session authority for private delivery.
        await using var fresh=await OpenContextAsync(request,target,session,e,true,ct);
        await fresh.RequireCurrentAsync(ct);
        return new(Lease(fresh.Claim!,fresh.Context,false),delivery);
    }
    internal async Task<ArtimationLiveRecordingCommandState> ObserveAsync(HttpContext request,Guid target,Guid session,Guid commandId,
        ArtimationLiveRecordingObservation observation,CancellationToken ct)
    {
        await using var op=await OpenContextAsync(request,target,session,observation.Envelope,true,ct);
        var command=await op.Db.Set<CommandRow>().SingleOrDefaultAsync(x=>x.Id==commandId&&x.SessionId==session,ct)??throw Denied();
        var observationFingerprint=ArtimationFingerprint.ComputeObject(new{commandId,observation.Succeeded,FrameHash=observation.FrameBase64 is null?null:ArtimationInvocationRules.Hash(observation.FrameBase64)});
        if(command.State is "Succeeded" or "Failed") {
            if((command.State=="Succeeded")!=observation.Succeeded||command.ObservationFingerprint!=observationFingerprint)throw Changed();
            return ArtimationRecorderTenantService.CommandState(command,op.Row.ConcurrencyToken);
        }
        if(command.State!="Executing")throw Changed();
        if(observation.Succeeded) {
            var action=JsonSerializer.Deserialize<ArtimationRecordedAction>(command.ActionJson)??throw Denied();
            var service=new ArtimationRecorderTenantService(op.Db);
            await service.AppendLiveAsync(session,command.ExpectedRecordingConcurrencyToken,action,Actor(op.Row),ct);
            if(observation.FrameBase64 is { } frame) {
                byte[] bytes;
                try{bytes=Convert.FromBase64String(frame);}catch(FormatException){throw Denied();}
                try{
                    // Validate actual PNG, dimensions and original live context. It remains a private authoring frame.
                    _=ArtimationReferenceImageRules.Create(op.Context,$"recorded-{action.Sequence}",bytes,Now);
                    foreach(var old in await op.Db.Set<CommandRow>().Where(x=>x.SessionId==session&&x.Id!=commandId&&x.ProtectedFrameJson!=null).ToArrayAsync(ct)) {
                        old.ProtectedFrameJson=null;old.ConcurrencyToken=Guid.NewGuid();
                    }
                    var protectedFrame=await protector.ProtectAsync(target,command.Id,"live-recording-frame",frame,ct);
                    command.ProtectedFrameJson=JsonSerializer.Serialize(protectedFrame);
                }finally{Array.Clear(bytes);}
            }
        }else if(observation.FrameBase64 is not null)throw Denied();
        command.ObservationFingerprint=observationFingerprint;command.State=observation.Succeeded?"Succeeded":"Failed";command.CompletedAtUtc=Now;command.ProtectedVariablesJson=null;command.ConcurrencyToken=Guid.NewGuid();
        await op.CommitAsync(ct);
        return ArtimationRecorderTenantService.CommandState(command,op.Row.ConcurrencyToken);
    }
    private static void Audit(Operation op,string eventType,Guid referenceId)=>op.Db.ArtimationAuditEvents.Add(new(){
        EventType=eventType,ArtimationDefinitionId=op.Row.RecipeDefinitionId,ConnectionId=op.Context.ConnectionId,ConnectionVersionId=op.Context.ConnectionVersionId,
        UserId=op.Row.ActorUserId,ActorOrganizationId=op.Row.OwnerOrganizationId,TargetOrganizationId=op.Row.OwnerOrganizationId,AccessPath="DirectMember",OccurredAtUtc=Now,
        MetadataJson=JsonSerializer.Serialize(new{Purpose=ArtimationLiveRecordingRules.Purpose,SessionId=op.Row.Id,ReferenceId=referenceId,op.Row.ContextFingerprint})});
    private static ArtimationLiveRecordingLease Lease(ArtimationLiveRecordingClaim c,ArtimationRecordingContext context,bool replay)=>new(
        c.RequestId,c.AttemptId,c.RunnerInstanceId,c.TargetMachineId,c.LeaseToken,context,c.Fingerprint,replay);
    private async Task<Operation> OpenContextAsync(HttpContext request,Guid target,Guid session,ArtimationLiveRecordingEnvelope e,bool? claimed,CancellationToken ct)
    {
        var pin=await ArtimationRunnerWorkloadClaimPin.CreateAsync(request,identities,controlPlanes,ct);
        RequireEnvelope(pin,e);await runnerAuthority.RequireTargetScopeAsync(pin.Registration,target,ct);
        var fence=await pin.AcquireAsync(ct);ArtimationConnectionRuntimeTenantScope? tenant=null;ArtimationConnectionAuthorityLease? connection=null;
        ArtimationStoredActorAuthorityLease? owner=null;IDbContextTransaction? tx=null;
        try {
            tenant=await runtimeTenants.OpenAsync(target,ct);var db=tenant.Db;
            var selected=await db.ArtimationRecordingSessions.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==session&&x.OwnerOrganizationId==target,ct)??throw Denied();
            var context=new ArtimationRecorderTenantService(db).LiveContext(selected);
            connection=await connections.AcquireAsync(db,target,context.ConnectionId,context.ConnectionVersionId,context.ConnectionFingerprint,ct);
            if(db.Database.IsRelational()&&db.Database.CurrentTransaction is null)tx=await db.Database.BeginTransactionAsync(ct);
            if(db.Database.IsNpgsql())await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM artimation_recording_sessions WHERE \"Id\"={session} FOR UPDATE",ct);
            var row=await db.ArtimationRecordingSessions.SingleAsync(x=>x.Id==session&&x.OwnerOrganizationId==target,ct);
            var recorder=new ArtimationRecorderTenantService(db);_=await recorder.RequireLiveContextAsync(session,Actor(row),ct);
            if(!row.LiveRequested)throw Denied();
            var claim=await db.Set<ArtimationLiveRecordingClaim>().AsNoTracking().SingleOrDefaultAsync(x=>x.SessionId==session,ct);
            if(claimed==true&&claim is null)throw Denied();
            if(claim is not null&&(claim.Fingerprint!=ClaimFingerprint(claim)||claim.ContextFingerprint!=row.ContextFingerprint||claim.TargetOrganizationId!=target||
                claim.WorkloadBindingId!=pin.BindingId||claim.WorkloadIdentityFingerprint!=pin.IdentityFingerprint||claim.RunnerInstanceId!=pin.Registration.RunnerInstanceId||
                claim.LeaseToken!=e.LeaseToken||claim.ProtocolVersion!=e.ProtocolVersion||claim.ApplicationVersion!=e.ApplicationVersion||claim.BuildSha256!=e.BuildSha256||claim.ExpiresAtUtc<=Now))throw Denied();
            var required=new HashSet<string>([P.Automation.Edit,P.Validation.Test],StringComparer.Ordinal);
            var queued=await db.Set<CommandRow>().AsNoTracking().Where(x=>x.SessionId==session&&(x.State=="Queued"||x.State=="Executing")).ToArrayAsync(ct);
            foreach(var command in queued) {
                var action=JsonSerializer.Deserialize<ArtimationRecordedAction>(command.ActionJson)??throw Denied();
                if(!ArtimationWorkflowActionCatalog.TryGet(action.ActionType,1,out var descriptor)||descriptor is null)throw Denied();
                if(descriptor.RequiredPermission is { } permission)required.Add(permission);
            }
            owner=await owners.AcquireRecipeTestOwnerAsync(target,row.ActorUserId,required,connection,ct);
            var op=new Operation(this,db,pin,e,fence,tenant,connection,owner,tx,row,claim,context);await op.RequireCurrentAsync(ct);return op;
        }catch{
            if(owner is not null)await owner.DisposeAsync();if(tx is not null)await tx.DisposeAsync();if(connection is not null)await connection.DisposeAsync();
            if(tenant is not null)await tenant.DisposeAsync();await fence.DisposeAsync();throw;
        }
    }
    private sealed class Operation(ArtimationLiveRecorderRunnerService service,TenantDbContext db,ArtimationRunnerWorkloadClaimPin pin,
        ArtimationLiveRecordingEnvelope envelope,ArtimationRunnerWorkloadBindingFence fence,ArtimationConnectionRuntimeTenantScope tenant,
        ArtimationConnectionAuthorityLease connection,ArtimationStoredActorAuthorityLease owner,IDbContextTransaction? tx,
        ArtimationRecordingSession row,ArtimationLiveRecordingClaim? claim,ArtimationRecordingContext context):IAsyncDisposable
    {
        internal TenantDbContext Db=>db;internal ArtimationRecordingSession Row=>row;internal ArtimationLiveRecordingClaim? Claim=>claim;
        internal ArtimationRecordingContext Context=>context;
        internal async Task RequireCurrentAsync(CancellationToken ct) {
            _=await new ArtimationRecorderTenantService(db).RequireLiveContextAsync(row.Id,Actor(row),ct);
            await service.Connections.RequireAsync(db,row.OwnerOrganizationId,context.ConnectionId,context.ConnectionVersionId,context.ConnectionFingerprint,ct);
            var currentClaim=claim??db.ChangeTracker.Entries<ArtimationLiveRecordingClaim>().Select(x=>x.Entity).SingleOrDefault(x=>x.SessionId==row.Id);
            if(currentClaim is not null&&(!await service.Capacity.HasActiveLeaseAsync(currentClaim.RunnerInstanceId,row.OwnerOrganizationId,row.Id,currentClaim.AttemptId,currentClaim.LeaseToken,ct)||
                currentClaim.Fingerprint!=ClaimFingerprint(currentClaim)||currentClaim.WorkloadBindingId!=pin.BindingId||currentClaim.WorkloadIdentityFingerprint!=pin.IdentityFingerprint))throw Denied();
            RequireEnvelope(pin,envelope);
            if(!ArtimationOrchestrationRules.IsRunnerEligible(pin.Registration,row.OwnerOrganizationId,row.OwnerOrganizationId,"DirectMember",ArtimationRunnerTypes.Web,context.CloudEnvironment,Now))throw Denied();
            await owner.RequireForCommitAsync(ct);await service.RunnerAuthority.RequireTargetScopeAsync(pin.Registration,row.OwnerOrganizationId,ct);await pin.RequireCurrentAsync(pin.Registration,ct);
        }
        internal async Task CommitAsync(CancellationToken ct) {
            await db.SaveChangesAsync(ct);await RequireCurrentAsync(ct);
            if(tx is not null)await tx.CommitAsync(ct);else if(connection.OwnsTenantTransaction)await connection.CommitAsync(ct);
        }
        public async ValueTask DisposeAsync() {
            try{await owner.DisposeAsync();}finally{try{if(tx is not null)await tx.DisposeAsync();}finally{
                try{await connection.DisposeAsync();}finally{try{await tenant.DisposeAsync();}finally{await fence.DisposeAsync();}}}}
        }
    }
}