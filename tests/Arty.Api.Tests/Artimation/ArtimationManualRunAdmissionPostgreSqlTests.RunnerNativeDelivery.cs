using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_native_delivery_keeps_source_or_legacy_connection_fence_across_the_last_joined_authority_await(bool legacy) =>
        RunAsync(async (f, ct) =>
        {
            var gate = new RunnerFinalAuthorityResultGate();
            await using var run = await RunnerOperationHarness.CreateAsync(f, legacy, false, null, ct,
                new RunnerGuardControlPlanes(f, gate));
            await run.Service.StartAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
            gate.Ready = () => run.RuntimeScopes.HasSavedInvocationFence;
            gate.ReadyAsync = async token =>
            {
                // Save has already made EF tracking Unchanged inside the new owned transaction.
                // Only independently visible history proves the Journal commit has finished.
                await using var visible = f.OpenTenant();
                return await visible.ArtimationActionInvocations.AsNoTracking().AnyAsync(value =>
                    value.JobId == run.Lease.JobId && value.AttemptId == run.Lease.AttemptId &&
                    value.State == ArtimationInvocationStates.Running, token);
            };
            gate.Armed = true;
            var delivery = run.Service.AdmitNextAsync(run.Request, f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct);
            Task<int>? revocation = null;
            try
            {
                await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(15), ct);
                // The journal Execute receipt has committed. The NEW delivery fence is now retained
                // across the final real Actor/workload/capacity SQL, distinct from the earlier Begin fence.
                await using (var outside = f.OpenTenant())
                {
                    Assert.Equal(1, await outside.ArtimationActionInvocations.CountAsync(ct));
                    Assert.Equal(1, await outside.ArtimationInvocationEvents.CountAsync(ct));
                    Assert.Equal(ArtimationJobStates.Running, (await outside.ArtimationJobs.AsNoTracking().SingleAsync(ct)).State);
                }
                await using var writer = await f.OpenConnectionAsync(legacy, ct);
                await using var command = writer.CreateCommand(); command.CommandTimeout = 15;
                command.CommandText = legacy
                    ? "UPDATE artimation_connections SET \"Status\" = 'Disabled', \"ConcurrencyToken\" = @token WHERE \"Id\" = @id"
                    : "UPDATE application_user_sync_sources SET \"ConcurrencyToken\" = @token WHERE \"Id\" = @id";
                command.Parameters.AddWithValue("token", Guid.NewGuid()); command.Parameters.AddWithValue("id", legacy ? f.LegacyId : f.SourceId);
                revocation = command.ExecuteNonQueryAsync(ct);
                await f.WaitForBlockingAsync(writer.ProcessID, ct); Assert.False(revocation.IsCompleted);
                gate.Release.TrySetResult(true);
                var valid = await delivery.WaitAsync(TimeSpan.FromSeconds(20), ct);
                var action = Assert.Single(valid.Actions); Assert.Equal("windows.system-info", action.Request.ActionType);
                Assert.Null(action.Request.PowerShell); Assert.Equal(f.Target, action.Request.TargetOrganizationId);
                Assert.Equal(1, await revocation.WaitAsync(TimeSpan.FromSeconds(15), ct));
            }
            finally { gate.Release.TrySetResult(true); if (!delivery.IsCompleted) await delivery; }
            Assert.Equal(1, gate.Calls);
            var before = await RunnerOperationHistoryAsync(f, ct);
            var denied = await Assert.ThrowsAsync<ArtimationJobTenantException>(() => run.Service.AdmitNextAsync(run.Request,
                f.Target, run.Lease.JobId, run.Lease.AttemptId, run.Envelope, ct));
            Assert.Equal(409, denied.StatusCode); Assert.Equal(legacy ? "artimation.workflow.execution.connection.invalid" : "artimation.workflow.execution.connection.source_denied", denied.Code);
            Assert.Equal(before, await RunnerOperationHistoryAsync(f, ct));
        });
}