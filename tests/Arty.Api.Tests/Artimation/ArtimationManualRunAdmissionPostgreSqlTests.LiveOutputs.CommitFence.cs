using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Evidence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public async Task PostgreSql_live_output_quarantine_commit_holds_original_publication_fence_against_retirement()
    {
        var gate=new LiveOutputReceiptSaveGate();
        await RunLiveOutputAsync(async(f,action,service,ct)=>
        {
            var stage=await BeginLiveAsync(f,action,service,10,ct); stage=await RecordLiveAsync(f,action,service,stage,ct);
            var lease=f.Runner.Lease;
            var complete=service.CompleteAsync(f.Runner.Request,f.Source.Target,lease.JobId,lease.AttemptId,f.Runner.Envelope,action.Request.InvocationId,stage.StageId,stage.ConcurrencyToken,ct);
            Task<int>? retirement=null;
            try
            {
                await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(15),ct);
                await using var writer=await f.Source.OpenConnectionAsync(true,ct);
                await using var command=writer.CreateCommand(); command.CommandTimeout=20;
                command.CommandText="UPDATE artimation_script_definitions SET \"Status\"='Retired', \"ConcurrencyToken\"=@token WHERE \"Id\"=@id";
                command.Parameters.AddWithValue("token",Guid.NewGuid()); command.Parameters.AddWithValue("id",f.Source.LiveScript!.ScriptDefinitionId);
                retirement=command.ExecuteNonQueryAsync(ct);
                await f.Source.WaitForBlockingAsync(writer.ProcessID,ct); Assert.False(retirement.IsCompleted);
                gate.Release.TrySetResult(true);
                var receipt=await complete.WaitAsync(TimeSpan.FromSeconds(20),ct);
                Assert.Equal(ArtimationInvocationOutputStageStates.Quarantined,receipt.State); Assert.NotNull(receipt.Receipt);
                Assert.Equal(1,await retirement.WaitAsync(TimeSpan.FromSeconds(20),ct));
            }
            finally {gate.Release.TrySetResult(true); if(!complete.IsCompleted) await complete;}
            await Assert.ThrowsAsync<ArtimationJobTenantException>(()=>service.GetAsync(f.Runner.Request,f.Source.Target,lease.JobId,lease.AttemptId,f.Runner.Envelope,action.Request.InvocationId,stage.StageId,ct));
            await using var db=f.Open(); Assert.Single(await db.ArtimationInvocationOutputStageReceipts.ToArrayAsync(ct)); Assert.Empty(await db.ArtifactVersions.ToArrayAsync(ct));
        },gate);
    }
    private sealed class LiveOutputReceiptSaveGate : SaveChangesInterceptor
    {
        internal TaskCompletionSource<bool> Entered { get; }=new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource<bool> Release { get; }=new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData data,InterceptionResult<int> result,CancellationToken ct=default)
        {
            if(data.Context!.ChangeTracker.Entries<ArtimationInvocationOutputStageReceipt>().Any(value=>value.State==EntityState.Added))
            {Entered.TrySetResult(true);await Release.Task.WaitAsync(TimeSpan.FromSeconds(20),ct);}
            return result;
        }
    }
}