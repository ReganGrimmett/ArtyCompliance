using Arty.Api.Data.Tenant.Artifacts;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Artifacts;
using Arty.Application.Artimation.Evidence;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_live_output_quarantines_exact_pinned_multipart_without_early_artifact_version() =>
        RunLiveOutputAsync(async (f, action, service, ct) =>
        {
            var decryptions = f.Source.OutputProtector.UnprotectCalls;
            var stage = await BeginLiveAsync(f, action, service, 20, ct);
            Assert.Equal(ArtimationInvocationOutputStageStates.Uploading, stage.State);
            Assert.Equal(2, stage.PartCount);
            Assert.Equal(stage.StageId, (await BeginLiveAsync(f, action, service, 20, ct, await ObservationAsync(f,stage.StageId,ct))).StageId);
            Assert.Equal(1, f.Provider.BeginCalls);
            stage = await RecordLiveAsync(f, action, service, stage, ct);
            var lease = f.Runner.Lease;
            var done = await service.CompleteAsync(f.Runner.Request,f.Source.Target,lease.JobId,lease.AttemptId,f.Runner.Envelope,
                action.Request.InvocationId,stage.StageId,stage.ConcurrencyToken,ct);
            Assert.Equal(ArtimationInvocationOutputStageStates.Quarantined,done.State); Assert.NotNull(done.Receipt);
            Assert.Equal(done.Receipt,(await service.GetAsync(f.Runner.Request,f.Source.Target,lease.JobId,lease.AttemptId,f.Runner.Envelope,action.Request.InvocationId,done.StageId,ct)).Receipt);
            await using var db=f.Open();
            var receipt=await ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(db,f.Source.Target,done.Receipt!,ct);
            Assert.Equal("Users.csv",receipt.Admission.Output.FileName); Assert.Equal("text/csv",receipt.Admission.Output.ContentType);
            Assert.Empty(await db.ArtifactVersions.ToArrayAsync(ct)); Assert.Empty(await db.ArtifactFiles.ToArrayAsync(ct));
            Assert.Equal(ArtifactStorageQuotaReservationStates.Reserved,(await db.ArtifactStorageAdmissionReservations.SingleAsync(ct)).State);
            Assert.Single(await db.ArtimationInvocationOutputStageReceipts.ToArrayAsync(ct)); Assert.Equal(1,f.Provider.CompleteCalls);
            Assert.Equal(decryptions,f.Source.OutputProtector.UnprotectCalls); // staging policy never decrypts
        });

    [Theory]
    [InlineData("begin")]
    [InlineData("complete")]
    public Task PostgreSql_live_output_uncertain_provider_operation_reuses_original_stage_and_reservation(string failure) =>
        RunLiveOutputAsync(async (f, action, service, ct) =>
        {
            var observed=new ArtimationInvocationOutputObservation("users",10,new string('a',64),DateTime.UtcNow);
            f.Provider.FailBegin=failure=="begin";
            if(f.Provider.FailBegin) await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(()=>BeginLiveAsync(f,action,service,10,ct,observed));
            f.Provider.FailBegin=false;
            var stage=await BeginLiveAsync(f,action,service,10,ct,observed);
            stage=await RecordLiveAsync(f,action,service,stage,ct);
            var lease=f.Runner.Lease;
            if(failure=="complete")
            {
                f.Provider.FailComplete=true;
                await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(()=>service.CompleteAsync(f.Runner.Request,f.Source.Target,lease.JobId,lease.AttemptId,f.Runner.Envelope,action.Request.InvocationId,stage.StageId,stage.ConcurrencyToken,ct));
                f.Provider.FailComplete=false;
                stage=await service.GetAsync(f.Runner.Request,f.Source.Target,lease.JobId,lease.AttemptId,f.Runner.Envelope,action.Request.InvocationId,stage.StageId,ct);
                Assert.Equal(ArtimationInvocationOutputStageStates.Completing,stage.State);
            }
            var completed=await service.CompleteAsync(f.Runner.Request,f.Source.Target,lease.JobId,lease.AttemptId,f.Runner.Envelope,action.Request.InvocationId,stage.StageId,stage.ConcurrencyToken,ct);
            Assert.NotNull(completed.Receipt);
            await using var db=f.Open(); Assert.Single(await db.ArtimationInvocationOutputStages.ToArrayAsync(ct));
            Assert.Single(await db.ArtifactStorageAdmissionReservations.ToArrayAsync(ct)); Assert.Single(f.Provider.Sessions);
        });

    [Fact]
    public Task PostgreSql_live_output_failed_cleanup_remains_charged_until_exact_pinned_retry_succeeds() =>
        RunLiveOutputAsync(async (f,action,service,ct)=>
        {
            var stage=await BeginLiveAsync(f,action,service,10,ct); var lease=f.Runner.Lease;
            f.Provider.FailDelete=true;
            await Assert.ThrowsAsync<ArtifactObjectStorageUnavailableException>(()=>service.AbortAsync(f.Runner.Request,f.Source.Target,lease.JobId,lease.AttemptId,f.Runner.Envelope,action.Request.InvocationId,stage.StageId,stage.ConcurrencyToken,ct));
            await using(var db=f.Open()) Assert.Equal(ArtifactStorageQuotaReservationStates.CleanupPending,(await db.ArtifactStorageAdmissionReservations.SingleAsync(ct)).State);
            f.Provider.FailDelete=false;
            var done=await service.AbortAsync(f.Runner.Request,f.Source.Target,lease.JobId,lease.AttemptId,f.Runner.Envelope,action.Request.InvocationId,stage.StageId,stage.ConcurrencyToken,ct);
            Assert.Equal(ArtimationInvocationOutputStageStates.Aborted,done.State);
            await using(var db=f.Open()) Assert.Equal(ArtifactStorageQuotaReservationStates.Released,(await db.ArtifactStorageAdmissionReservations.SingleAsync(ct)).State);
            Assert.Equal(2,f.Provider.DeleteCalls);
        });

    [Theory]
    [InlineData("source")]
    [InlineData("workload")]
    [InlineData("grant")]
    [InlineData("storage")]
    [InlineData("script")]
    public Task PostgreSql_live_output_provider_io_releases_fences_and_post_io_revocation_prevents_receipt(string authority) =>
        RunLiveOutputAsync(async (f,action,service,ct)=>
        {
            var stage=await BeginLiveAsync(f,action,service,10,ct); stage=await RecordLiveAsync(f,action,service,stage,ct);
            var revoked=false;
            f.Provider.BeforeComplete=async()=>
            {
                Assert.False(f.Runner.RuntimeScopes.HasSavedInvocationFence);
                await using var central=await f.Source.ControlPlanes.OpenAsync(ct);
                if(authority=="source") (await central.Db.ApplicationUserSyncSources.SingleAsync(v=>v.Id==f.Source.SourceId,ct)).ConcurrencyToken=Guid.NewGuid();
                else if(authority=="workload")
                {
                    var binding=await central.Db.ArtimationRunnerWorkloadBindings.SingleAsync(v=>v.Id==f.Runner.BindingId,ct);
                    binding.IsEnabled=false; binding.DisabledAtUtc=DateTime.UtcNow; binding.ConcurrencyToken=Guid.NewGuid();
                }
                else if(authority=="grant") (await central.Db.ThirdPartyAccessGrants.SingleAsync(v=>v.Id==f.Source.AccessGrantId,ct)).IsActive=false;
                else if(authority=="storage") (await central.Db.OrganizationStorageBindings.SingleAsync(v=>v.Id==f.StorageId,ct)).State=Arty.Application.Deployment.OrganizationStorageBindingStates.Disabled;
                else
                {
                    await using var owner=f.Open();
                    var definition=await owner.ArtimationScriptDefinitions.AsNoTracking().SingleAsync(v=>v.Id==f.Source.LiveScript!.ScriptDefinitionId,ct);
                    await new ArtimationScriptTenantService(owner,f.Source.OutputProtector).RetireAsync(new(definition.Id,definition.ConcurrencyToken,new(f.Source.UserId,f.Source.Target,f.Source.Target,"DirectMember",null,null)),ct);
                }
                await central.Db.SaveChangesAsync(ct); revoked=true;
            };
            var lease=f.Runner.Lease;
            var denied=await Record.ExceptionAsync(()=>service.CompleteAsync(f.Runner.Request,f.Source.Target,lease.JobId,lease.AttemptId,f.Runner.Envelope,action.Request.InvocationId,stage.StageId,stage.ConcurrencyToken,ct));
            Assert.NotNull(denied); Assert.True(revoked,denied.GetType().Name + ": " + denied.Message); Assert.Equal(1,f.Provider.CompleteCalls);
            await using var db=f.Open(); Assert.Empty(await db.ArtimationInvocationOutputStageReceipts.ToArrayAsync(ct));
            Assert.Equal(ArtimationInvocationOutputStageStates.Completing,(await db.ArtimationInvocationOutputStages.SingleAsync(ct)).State);
            Assert.Equal(ArtifactStorageQuotaReservationStates.Reserved,(await db.ArtifactStorageAdmissionReservations.SingleAsync(ct)).State);
        });

    [Fact]
    public Task PostgreSql_live_output_rejects_undeclared_output_foreign_stage_and_conflicting_part_without_provider_completion() =>
        RunLiveOutputAsync(async (f,action,service,ct)=>
        {
            var lease=f.Runner.Lease;
            await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>service.StartAsync(f.Runner.Request,f.Source.Target,lease.JobId,lease.AttemptId,f.Runner.Envelope,action.Request.InvocationId,new("undeclared",10,new string('a',64),DateTime.UtcNow),ct));
            Assert.Equal(0,f.Provider.BeginCalls);
            var stage=await BeginLiveAsync(f,action,service,10,ct);
            await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>service.GetAsync(f.Runner.Request,f.Source.Target,lease.JobId,lease.AttemptId,f.Runner.Envelope,action.Request.InvocationId,Guid.NewGuid(),ct));
            stage=await RecordLiveAsync(f,action,service,stage,ct);
            await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(()=>service.RecordPartAsync(f.Runner.Request,f.Source.Target,lease.JobId,lease.AttemptId,f.Runner.Envelope,action.Request.InvocationId,stage.StageId,new(1,10,new string('b',64),"different-etag"),ct));
            Assert.Equal(0,f.Provider.CompleteCalls);
            await using var db=f.Open(); Assert.Single(await db.ArtimationInvocationOutputParts.ToArrayAsync(ct));
        });

    private static Task<ArtimationInvocationOutputTransferState> BeginLiveAsync(StorageQuotaSetup f,ArtimationAdmittedAction action,ArtimationInvocationOutputService service,long bytes,CancellationToken ct,ArtimationInvocationOutputObservation? observation=null)
    {var lease=f.Runner.Lease; return service.StartAsync(f.Runner.Request,f.Source.Target,lease.JobId,lease.AttemptId,f.Runner.Envelope,action.Request.InvocationId,observation??new("users",bytes,new string('a',64),DateTime.UtcNow),ct);}
    private static async Task<ArtimationInvocationOutputObservation> ObservationAsync(StorageQuotaSetup f,Guid stage,CancellationToken ct)
    {await using var db=f.Open();var row=await db.ArtimationInvocationOutputStages.SingleAsync(v=>v.Id==stage,ct);var output=ArtimationInvocationOutputStageReader.ReadStage(row).Output;return new(output.OutputKey,output.FileSizeBytes,output.Sha256Hex,output.ObservedAtUtc);}
    private static async Task<ArtimationInvocationOutputTransferState> RecordLiveAsync(StorageQuotaSetup f,ArtimationAdmittedAction action,ArtimationInvocationOutputService service,ArtimationInvocationOutputTransferState stage,CancellationToken ct)
    {
        var lease=f.Runner.Lease;
        for(var part=1;part<=stage.PartCount;part++)
        {
            var destination=await service.AuthorizePartAsync(f.Runner.Request,f.Source.Target,lease.JobId,lease.AttemptId,f.Runner.Envelope,action.Request.InvocationId,stage.StageId,part,ct);
            Assert.True(destination.ExpiresAtUtc<=stage.ExpiresAtUtc);
            stage=await service.RecordPartAsync(f.Runner.Request,f.Source.Target,lease.JobId,lease.AttemptId,f.Runner.Envelope,action.Request.InvocationId,stage.StageId,new(part,Math.Min(10,20-(part-1)*10),new string('a',64),"etag-"+part),ct);
        }
        return stage;
    }
}