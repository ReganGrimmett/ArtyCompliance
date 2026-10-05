using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Microsoft.EntityFrameworkCore;
using CommandRow = Arty.Api.Data.Tenant.Entities.ArtimationLiveRecordingCommand;
namespace Arty.Api.Data.Tenant.Artimation;
internal sealed record LiveRecordingPrivateVariables(Guid QueueExpectedToken,string VariablesJson);
public sealed partial class ArtimationRecorderTenantService
{
    private bool _liveObservation;
    private async Task ClearLivePrivateAsync(Guid session,CancellationToken ct)
    {
        foreach(var command in await _db.Set<CommandRow>().Where(x=>x.SessionId==session).ToArrayAsync(ct)) {
            command.ProtectedVariablesJson=null;command.ProtectedFrameJson=null;command.ConcurrencyToken=Guid.NewGuid();
        }
    }
    internal Task<(ArtimationRecordingSession,ArtimationDefinition,ArtimationConnectionVersion)> RequireLiveContextAsync(
        Guid session,ArtimationActorContext actor,CancellationToken ct)=>RequireMutableAsync(session,actor,ct);
    internal ArtimationRecordingContext LiveContext(ArtimationRecordingSession row)=>ReadSnapshot(row).Context;
    public async Task<ArtimationRecordingState> EnableLiveAsync(Guid session,Guid expected,ArtimationActorContext actor,CancellationToken ct)
    {
        var(row,definition,version)=await RequireMutableAsync(session,actor,ct);
        if(row.ConcurrencyToken!=expected || ReadSnapshot(row).Entries.Count!=0)throw Concurrency();
        if(!row.LiveRequested) {
            row.LiveRequested=true;StoreSnapshot(row,ReadSnapshot(row) with{ConcurrencyToken=Guid.NewGuid()});Fence(definition,version.Connection);Audit(row,actor,"artimation.recording.live_requested");await SaveAsync(ct);
        }
        return State(row);
    }
    public async Task<ArtimationLiveRecordingCommandState> QueueLiveAsync(Guid session,ArtimationLiveRecordingQueueRequest request,
        ArtimationActorContext actor,IArtimationScriptContentProtector protector,CancellationToken ct)
    {
        var(row,definition,version)=await RequireMutableAsync(session,actor,ct);
        if(!row.LiveRequested)throw Invalid();
        var action=request.Action with{InputsJson=ArtimationRecordingRules.NormalizeInputs(LiveContext(row),request.Action)};
        var variables=ArtimationLiveRecordingRules.NormalizeVariables(action,request.VariablesJson);
        var fingerprint=ArtimationFingerprint.ComputeObject(new{session,request.ExpectedConcurrencyToken,action,variables});
        var prior=await _db.Set<CommandRow>().SingleOrDefaultAsync(x=>x.Id==action.ClientEventId,ct);
        if(prior is not null) {
            if(prior.SessionId!=session||prior.Fingerprint!=fingerprint)throw Concurrency();
            return CommandState(prior,row.ConcurrencyToken);
        }
        // The existing session compiler owns sequence, input, event and host validation before queue admission.
        _=ArtimationVisualRecordingSession.Restore(ReadSnapshot(row),_clock).Append(LiveContext(row),request.ExpectedConcurrencyToken,action);
        if(await _db.Set<CommandRow>().AnyAsync(x=>x.SessionId==session&&x.State!="Succeeded",ct))throw Concurrency();
        var protectedValues=await protector.ProtectAsync(row.OwnerOrganizationId,action.ClientEventId,"live-recording-variables",
            JsonSerializer.Serialize(new LiveRecordingPrivateVariables(request.ExpectedConcurrencyToken,variables)),ct);
        StoreSnapshot(row,ReadSnapshot(row) with{ConcurrencyToken=Guid.NewGuid()});
        var command=new CommandRow{Id=action.ClientEventId,SessionId=session,Sequence=action.Sequence,
            ExpectedRecordingConcurrencyToken=row.ConcurrencyToken,ActionJson=JsonSerializer.Serialize(action),Fingerprint=fingerprint,
            ProtectedVariablesJson=JsonSerializer.Serialize(protectedValues),CreatedAtUtc=Now};
        _db.Add(command);Fence(definition,version.Connection);Audit(row,actor,"artimation.recording.live_action_queued");await SaveAsync(ct);
        return CommandState(command,row.ConcurrencyToken);
    }
    public async Task<ArtimationLiveRecordingCommandState?> GetLiveAsync(Guid session,ArtimationActorContext actor,
        IArtimationScriptContentProtector protector,CancellationToken ct)
    {
        var row=await RequireSessionAsync(session,actor,ct);await RequireOwnerAsync(row.RecipeDefinitionId,actor,false,ct);
        var command=await _db.Set<CommandRow>().AsNoTracking().Where(x=>x.SessionId==session).OrderByDescending(x=>x.Sequence).FirstOrDefaultAsync(ct);
        if(command is null)return null;
        string? frame=null;
        // Frames are private, temporary authoring previews. Never release after session expiry or completion.
        if(row.State=="Recording"&&row.ExpiresAtUtc>Now&&command.ProtectedFrameJson is { } protectedJson) {
            _=await RequireMutableAsync(session,actor,ct);
            var p=JsonSerializer.Deserialize<ArtimationProtectedScriptContent>(protectedJson)??throw Invalid();
            frame=await protector.UnprotectAsync(row.OwnerOrganizationId,command.Id,"live-recording-frame",p.Ciphertext,p.KeyId,p.Algorithm,ct);
        }
        return CommandState(command,row.ConcurrencyToken) with{FrameBase64=frame};
    }
    internal async Task<ArtimationRecordingState> AppendLiveAsync(Guid session,Guid expected,ArtimationRecordedAction action,
        ArtimationActorContext actor,CancellationToken ct)
    {
        _liveObservation=true;
        try{return await AppendAsync(session,expected,action,actor,ct);}finally{_liveObservation=false;}
    }
    internal static ArtimationLiveRecordingCommandState CommandState(CommandRow row,Guid recordingToken)=>new(
        row.Id,row.State,JsonSerializer.Deserialize<ArtimationRecordedAction>(row.ActionJson)??throw Invalid(),recordingToken,SessionId:row.SessionId);
}