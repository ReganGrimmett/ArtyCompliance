using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Microsoft.EntityFrameworkCore;
using CommandRow=Arty.Api.Data.Tenant.Entities.ArtimationLiveRecordingCommand;
namespace Arty.Api.Data.Tenant;
public partial class TenantDbContext
{
    private void EnforceLiveRecordingHistory()
    {
        ArtimationRecordingSession? Session(Guid id)=>ChangeTracker.Entries<ArtimationRecordingSession>().Select(x=>x.Entity).SingleOrDefault(x=>x.Id==id)??
            ArtimationRecordingSessions.AsNoTracking().SingleOrDefault(x=>x.Id==id);
        foreach(var entry in ChangeTracker.Entries<ArtimationLiveRecordingClaim>()) {
            if(entry.State is EntityState.Modified or EntityState.Deleted)throw RecordingHistoryInvalid();
            if(entry.State!=EntityState.Added)continue;var c=entry.Entity;var session=Session(c.SessionId);
            if(session is null||!session.LiveRequested||session.State!="Recording"||session.OwnerOrganizationId!=c.TargetOrganizationId||session.ContextFingerprint!=c.ContextFingerprint||
                c.Fingerprint!=ArtimationLiveRecorderRunnerService.ClaimFingerprint(c)||c.ExpiresAtUtc!=session.ExpiresAtUtc||c.CreatedAtUtc<session.CreatedAtUtc||c.ExpiresAtUtc<=c.CreatedAtUtc||
                new[]{c.RequestId,c.AttemptId,c.LeaseToken,c.RunnerInstanceId,c.TargetMachineId,c.WorkloadBindingId}.Any(x=>x==Guid.Empty)||
                !ArtimationGovernanceRules.IsSha256(c.WorkloadIdentityFingerprint)||!ArtimationGovernanceRules.IsSha256(c.RequestFingerprint)||!ArtimationGovernanceRules.IsSha256(c.BuildSha256))throw RecordingHistoryInvalid();
        }
        foreach(var entry in ChangeTracker.Entries<CommandRow>()) {
            if(entry.State==EntityState.Deleted)throw RecordingHistoryInvalid();
            if(entry.State is not (EntityState.Added or EntityState.Modified))continue;var c=entry.Entity;var session=Session(c.SessionId)??throw RecordingHistoryInvalid();
            var action=JsonSerializer.Deserialize<ArtimationRecordedAction>(c.ActionJson)??throw RecordingHistoryInvalid();
            var context=JsonSerializer.Deserialize<ArtimationRecordingContext>(session.ContextJson)??throw RecordingHistoryInvalid();
            if(c.Id!=action.ClientEventId||c.Sequence!=action.Sequence||c.ConcurrencyToken==Guid.Empty||c.ExpectedRecordingConcurrencyToken==Guid.Empty||
                !ArtimationGovernanceRules.IsSha256(c.Fingerprint)||ArtimationRecordingRules.NormalizeInputs(context,action)!=action.InputsJson||
                c.State is not ("Queued" or "Executing" or "Succeeded" or "Failed")||(c.State is "Succeeded" or "Failed")!=c.CompletedAtUtc.HasValue)throw RecordingHistoryInvalid();
            if(entry.State==EntityState.Added) {
                if(!session.LiveRequested||session.State!="Recording"||c.State!="Queued"||c.AdmittedAtUtc.HasValue||c.ProtectedFrameJson is not null||c.ProtectedVariablesJson is null||
                    c.ExpectedRecordingConcurrencyToken!=session.ConcurrencyToken||c.CreatedAtUtc<session.CreatedAtUtc||c.CreatedAtUtc>=session.ExpiresAtUtc)throw RecordingHistoryInvalid();
            }else {
                var before=(CommandRow)entry.OriginalValues.ToObject();
                foreach(var name in new[]{nameof(c.SessionId),nameof(c.Id),nameof(c.ExpectedRecordingConcurrencyToken),nameof(c.Sequence),nameof(c.ActionJson),nameof(c.Fingerprint),nameof(c.CreatedAtUtc)})
                    if(entry.Property(name).IsModified)throw RecordingHistoryInvalid();
                if(c.ConcurrencyToken==before.ConcurrencyToken||before.State=="Queued"&&c.State is not ("Queued" or "Executing")||
                    before.State=="Executing"&&c.State is not ("Executing" or "Succeeded" or "Failed")||
                    before.State is "Succeeded" or "Failed"&&(c.State!=before.State||c.AdmittedAtUtc!=before.AdmittedAtUtc||c.CompletedAtUtc!=before.CompletedAtUtc||
                        c.ProtectedVariablesJson is not null||c.ProtectedFrameJson is not null||c.ObservationFingerprint!=before.ObservationFingerprint))throw RecordingHistoryInvalid();
                if(before.AdmittedAtUtc.HasValue&&c.AdmittedAtUtc!=before.AdmittedAtUtc)throw RecordingHistoryInvalid();
                if(entry.Property(nameof(c.ProtectedVariablesJson)).IsModified&&c.ProtectedVariablesJson is not null)throw RecordingHistoryInvalid();
                if(c.State=="Executing"&&!c.AdmittedAtUtc.HasValue||c.State is "Succeeded" or "Failed"&&(!ArtimationGovernanceRules.IsSha256(c.ObservationFingerprint)||!c.AdmittedAtUtc.HasValue||c.ProtectedVariablesJson is not null||c.CompletedAtUtc<c.AdmittedAtUtc))throw RecordingHistoryInvalid();
            }
        }
    }
}