using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Data.Tenant;
public partial class TenantDbContext
{
    private void EnforceArtimationRecipeTestHistory()
    {
        EnforceArtimationRecipeTestOutputHistory();
        foreach(var entry in ChangeTracker.Entries<ArtimationRecipeTestSnapshot>()) {
            if(entry.State is EntityState.Modified or EntityState.Deleted)throw RecipeTestHistoryInvalid();
            if(entry.State!=EntityState.Added)continue;
            var row=entry.Entity;var canonical=ArtimationFingerprint.CanonicalizeJson(row.PayloadJson);
            var payload=JsonSerializer.Deserialize<ArtimationRecipeTestSnapshotPayload>(canonical,new JsonSerializerOptions(JsonSerializerDefaults.Web));
            if(payload is null||row.Id==Guid.Empty||row.TargetOrganizationId==Guid.Empty||row.CreatedByUserId==Guid.Empty||
                payload.SnapshotId!=row.Id||payload.TargetOrganizationId!=row.TargetOrganizationId||payload.RecipeId!=row.RecipeDefinitionId||payload.RequestedByUserId!=row.CreatedByUserId||
                ArtimationInvocationRules.Hash(canonical)!=row.Fingerprint||payload.DraftFingerprint!=ArtimationFingerprint.ComputeRecipe(payload.Draft)||
                payload.CreatedAtUtc!=row.CreatedAtUtc||payload.Connection.TargetOrganizationId!=row.TargetOrganizationId||payload.Scope.ScopedPlanFingerprint!=payload.Plan.Fingerprint)throw RecipeTestHistoryInvalid();
            var definition=ChangeTracker.Entries<ArtimationDefinition>().Select(x=>x.Entity).SingleOrDefault(x=>x.Id==row.RecipeDefinitionId)??ArtimationDefinitions.AsNoTracking().SingleOrDefault(x=>x.Id==row.RecipeDefinitionId);
            if(definition is null||definition.OwnerOrganizationId!=row.TargetOrganizationId||definition.SourceType is not ("Organization" or "Provider"))throw RecipeTestHistoryInvalid();
        }
        foreach(var entry in ChangeTracker.Entries<ArtimationRecipeTestRun>()) {
            if(entry.State==EntityState.Deleted)throw RecipeTestHistoryInvalid();
            if(entry.State is not (EntityState.Added or EntityState.Modified))continue;
            var row=entry.Entity;
            if(row.RequestId==Guid.Empty||row.SnapshotId==Guid.Empty||row.ExecutionId==Guid.Empty||!ArtimationGovernanceRules.IsSha256(row.RequestFingerprint)||row.TargetOrganizationId==Guid.Empty||row.RequestedActorOrganizationId!=row.TargetOrganizationId||row.RequestedByUserId==Guid.Empty||row.ConcurrencyToken==Guid.Empty||
                row.CreatedAtUtc.Kind!=DateTimeKind.Utc||row.AdmittedNotAfterUtc<=row.CreatedAtUtc||row.AdmittedNotAfterUtc>row.CreatedAtUtc.AddMinutes(15))throw RecipeTestHistoryInvalid();
                        if(entry.State==EntityState.Added) {
                if(row.State!="Queued")throw RecipeTestHistoryInvalid();
                var snapshot=ChangeTracker.Entries<ArtimationRecipeTestSnapshot>().Select(x=>x.Entity).SingleOrDefault(x=>x.Id==row.SnapshotId)??Set<ArtimationRecipeTestSnapshot>().AsNoTracking().SingleOrDefault(x=>x.Id==row.SnapshotId);
                if(snapshot is null||snapshot.TargetOrganizationId!=row.TargetOrganizationId||snapshot.RecipeDefinitionId!=row.RecipeDefinitionId||snapshot.CreatedByUserId!=row.RequestedByUserId||snapshot.CreatedAtUtc!=row.CreatedAtUtc)throw RecipeTestHistoryInvalid();
            }
            if(entry.State==EntityState.Modified) {
                var old=entry.OriginalValues.GetValue<string>(nameof(row.State));
                if(old is not ("Queued" or "Running"))throw RecipeTestHistoryInvalid();
                if(old=="Running")foreach(var name in new[]{"RunnerInstanceId","TargetMachineId","AttemptId","LeaseToken","RunnerApplicationVersion","RunnerBuildSha256","StartedAtUtc"})
                    if(entry.Property(name).IsModified)throw RecipeTestHistoryInvalid();
                if(old=="Queued"&&row.State is not ("Queued" or "Running" or "Cancelled" or "TimedOut"))throw RecipeTestHistoryInvalid();
                if(old=="Running"&&row.State is not ("Running" or "Succeeded" or "Failed" or "Cancelled" or "TimedOut" or "InDoubt"))throw RecipeTestHistoryInvalid();
                foreach(var name in new[]{"RequestId","RequestFingerprint","SnapshotId","TargetOrganizationId","RecipeDefinitionId","RequestedByUserId","RequestedActorOrganizationId","ExecutionId","CreatedAtUtc","AdmittedNotAfterUtc"})
                    if(entry.Property(name).IsModified)throw RecipeTestHistoryInvalid();
            }
            if(row.State=="Queued"&&(row.StartedAtUtc.HasValue||row.RunnerInstanceId.HasValue||row.LeaseToken.HasValue||row.CompletedAtUtc.HasValue))throw RecipeTestHistoryInvalid();
            if(row.State=="Running"&&(!row.StartedAtUtc.HasValue||!row.RunnerInstanceId.HasValue||!row.AttemptId.HasValue||!row.LeaseToken.HasValue||!row.LeaseExpiresAtUtc.HasValue||row.LeaseExpiresAtUtc>row.AdmittedNotAfterUtc||row.CompletedAtUtc.HasValue))throw RecipeTestHistoryInvalid();
            if(row.StartedAtUtc.HasValue) {
                var claim=ChangeTracker.Entries<ArtimationRecipeTestClaim>().Select(x=>x.Entity).SingleOrDefault(x=>x.TestRunId==row.Id)??Set<ArtimationRecipeTestClaim>().AsNoTracking().SingleOrDefault(x=>x.TestRunId==row.Id);
                if(claim is null||claim.Fingerprint!=ArtimationRecipeTestClaimRules.Compute(claim)||claim.TargetOrganizationId!=row.TargetOrganizationId||
                    claim.RunnerInstanceId!=row.RunnerInstanceId||claim.TargetMachineId!=row.TargetMachineId||claim.AttemptId!=row.AttemptId||claim.LeaseToken!=row.LeaseToken||
                    claim.ApplicationVersion!=row.RunnerApplicationVersion||claim.BuildSha256!=row.RunnerBuildSha256)throw RecipeTestHistoryInvalid();
            }
            if(row.State is "Succeeded" or "Failed" or "Cancelled" or "TimedOut" or "InDoubt") {
                if(!row.CompletedAtUtc.HasValue||row.CompletedAtUtc<row.CreatedAtUtc)throw RecipeTestHistoryInvalid();
                if(row.State=="Succeeded"&&(!ArtimationGovernanceRules.IsSha256(row.CompletionFingerprint)||!row.StartedAtUtc.HasValue||row.CompletedAtUtc>row.AdmittedNotAfterUtc))throw RecipeTestHistoryInvalid();
            }
        }
        foreach(var entry in ChangeTracker.Entries<ArtimationRecipeTestClaim>()) {
            if(entry.State is EntityState.Modified or EntityState.Deleted)throw RecipeTestHistoryInvalid();
            if(entry.State!=EntityState.Added)continue;
            var row=entry.Entity;
            var run=ChangeTracker.Entries<ArtimationRecipeTestRun>().Select(x=>x.Entity).SingleOrDefault(x=>x.Id==row.TestRunId)??Set<ArtimationRecipeTestRun>().AsNoTracking().SingleOrDefault(x=>x.Id==row.TestRunId);
            if(new[]{row.Id,row.TestRunId,row.TargetOrganizationId,row.RequestId,row.RunnerInstanceId,row.TargetMachineId,row.AttemptId,row.LeaseToken,row.WorkloadBindingId}.Any(x=>x==Guid.Empty)||
                row.Fingerprint!=ArtimationRecipeTestClaimRules.Compute(row)||!ArtimationGovernanceRules.IsSha256(row.RequestFingerprint)||!ArtimationGovernanceRules.IsSha256(row.WorkloadIdentityFingerprint)||!ArtimationGovernanceRules.IsSha256(row.BuildSha256)||
                row.CreatedAtUtc.Kind!=DateTimeKind.Utc||row.OriginalLeaseExpiresAtUtc<=row.CreatedAtUtc||row.OriginalLeaseExpiresAtUtc>row.CreatedAtUtc.AddSeconds(90)||
                row.ProtocolVersion!=Arty.Application.Artimation.Orchestration.ArtimationProtocol.CurrentVersion||string.IsNullOrWhiteSpace(row.ApplicationVersion)||
                run is null||run.TargetOrganizationId!=row.TargetOrganizationId||run.State!="Running"||run.RunnerInstanceId!=row.RunnerInstanceId||run.TargetMachineId!=row.TargetMachineId||
                run.AttemptId!=row.AttemptId||run.LeaseToken!=row.LeaseToken||run.RunnerApplicationVersion!=row.ApplicationVersion||run.RunnerBuildSha256!=row.BuildSha256||
                row.OriginalLeaseExpiresAtUtc>run.AdmittedNotAfterUtc)throw RecipeTestHistoryInvalid();
        }
        foreach(var entry in ChangeTracker.Entries<ArtimationRecipeTestInvocation>()) {
            if(entry.State==EntityState.Deleted)throw RecipeTestHistoryInvalid();
            if(entry.State is not (EntityState.Added or EntityState.Modified))continue;
            var row=entry.Entity;
            if(row.NotAfterUtc<=row.StartedAtUtc||row.ConcurrencyToken==Guid.Empty||!ArtimationGovernanceRules.IsSha256(row.InputFingerprint)||row.InputFingerprint!=ArtimationInvocationRules.Hash(ArtimationFingerprint.CanonicalizeJson(row.InputsJson)))throw RecipeTestHistoryInvalid();
            if(entry.State==EntityState.Added) {
                var run=ChangeTracker.Entries<ArtimationRecipeTestRun>().Select(x=>x.Entity).SingleOrDefault(x=>x.Id==row.TestRunId)??Set<ArtimationRecipeTestRun>().AsNoTracking().SingleOrDefault(x=>x.Id==row.TestRunId);
                if(row.AdmissionToken!=row.ConcurrencyToken||row.State!="Running"||run is null||run.State!="Running"||run.CancellationRequested||run.AttemptId!=row.AttemptId||row.NotAfterUtc>run.AdmittedNotAfterUtc||row.AttemptId==Guid.Empty)throw RecipeTestHistoryInvalid();
            }
            if(entry.State==EntityState.Modified) {
                if(entry.OriginalValues.GetValue<string>(nameof(row.State))!="Running")throw RecipeTestHistoryInvalid();
                foreach(var name in new[]{"TestRunId","AdmissionToken","AttemptId","FramePath","NodeId","ActionType","ActionVersion","InputsJson","InputFingerprint","StartedAtUtc","NotAfterUtc"})
                    if(entry.Property(name).IsModified)throw RecipeTestHistoryInvalid();
            }
            if(row.State is not ("Running" or "Succeeded" or "Failed" or "Cancelled" or "InDoubt"))throw RecipeTestHistoryInvalid();
            if(row.State=="Running"&&row.CompletedAtUtc.HasValue)throw RecipeTestHistoryInvalid();
            if(row.State!="Running"&&(!row.CompletedAtUtc.HasValue||row.CompletedAtUtc<row.StartedAtUtc))throw RecipeTestHistoryInvalid();
            if(row.State=="Succeeded"&&(!ArtimationGovernanceRules.IsSha256(row.OutcomeFingerprint)||row.OutputsJson is null))throw RecipeTestHistoryInvalid();
        }
    }
    private static InvalidOperationException RecipeTestHistoryInvalid()=>new("Recipe test snapshots, owner identity, deadlines and terminal receipts are immutable, isolated authoring history.");
}
