using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationInvocationRecoveryTests
{
    [Fact]
    public async Task Dispatcher_cannot_report_success_with_unsettled_work()
    {
        await using var f = await Fixture.CreateAsync();
        await f.Begin();
        await Assert.ThrowsAsync<ArtimationDispatchException>(() =>
            f.Dispatcher.CompleteAsync(f.JobFixture.Db, f.Lease.JobId, f.Lease.AttemptId,
                f.Lease.RunnerInstanceId, f.Lease.LeaseToken,
                new ArtimationAttemptCompletion(true, false, null, null)));
        var job = await f.JobFixture.Db.ArtimationJobs.SingleAsync();
        Assert.Equal(ArtimationJobStates.Running, job.State);
        Assert.Single(await f.JobFixture.Db.ArtimationInvocationEvents.ToArrayAsync());
    }

    [Fact]
    public async Task Expired_final_attempt_retains_an_unknown_invocation_outcome()
    {
        await using var f = await Fixture.CreateAsync();
        await f.Begin();
        var attempt = await f.JobFixture.Db.ArtimationJobAttempts.SingleAsync();
        attempt.LeaseExpiresAtUtc = DateTime.UtcNow.AddSeconds(-1);
        await f.JobFixture.Db.SaveChangesAsync();
        Assert.Equal(1, await f.Dispatcher.RecoverExpiredAsync(
            f.JobFixture.Db, f.JobFixture.TargetOrganizationId));
        Assert.Equal(ArtimationJobStates.Failed, (await f.JobFixture.Db.ArtimationJobs.SingleAsync()).State);
        Assert.Equal(ArtimationInvocationStates.InDoubt,
            (await f.JobFixture.Db.ArtimationActionInvocations.SingleAsync()).State);
        Assert.Equal(2, await f.JobFixture.Db.ArtimationInvocationEvents.CountAsync());
    }

    [Fact]
    public async Task Attempt_failure_commits_unknown_invocations_with_its_terminal_state()
    {
        await using var f = await Fixture.CreateAsync();
        await f.Begin();
        var job = await f.Dispatcher.CompleteAsync(
            f.JobFixture.Db, f.Lease.JobId, f.Lease.AttemptId,
            f.Lease.RunnerInstanceId, f.Lease.LeaseToken,
            new ArtimationAttemptCompletion(false, false, "test.failure", "Synthetic failure."));
        Assert.Equal(ArtimationJobStates.Failed, job.State);
        Assert.Equal(ArtimationInvocationStates.InDoubt,
            (await f.JobFixture.Db.ArtimationActionInvocations.SingleAsync()).State);
        Assert.Equal(2, await f.JobFixture.Db.ArtimationInvocationEvents.CountAsync());
    }

    [Fact]
    public async Task Cancellation_keeps_unfinished_invocations_as_in_doubt_not_succeeded()
    {
        await using var f = await Fixture.CreateAsync();
        await f.Begin();
        var job = await f.JobFixture.Db.ArtimationJobs.SingleAsync();
        await new ArtimationJobTenantService().CancelAsync(
            f.JobFixture.Db, f.JobFixture.TargetOrganizationId,
            new CancelArtimationJobCommand(job.Id, job.ConcurrencyToken, f.JobFixture.Actor));
        var result = await f.Dispatcher.CompleteAsync(
            f.JobFixture.Db, f.Lease.JobId, f.Lease.AttemptId,
            f.Lease.RunnerInstanceId, f.Lease.LeaseToken,
            new ArtimationAttemptCompletion(true, false, null, null));
        Assert.Equal(ArtimationJobStates.Cancelled, result.State);
        Assert.Equal(ArtimationInvocationStates.InDoubt,
            (await f.JobFixture.Db.ArtimationActionInvocations.SingleAsync()).State);
        Assert.Equal(2, await f.JobFixture.Db.ArtimationInvocationEvents.CountAsync());
    }

    private sealed record Fixture(
        ArtimationJobTenantServiceTests.JobFixture JobFixture,
        ArtyDbContext ControlDb,
        ArtimationDispatcherTenantService Dispatcher,
        ArtimationDispatchLease Lease) : IAsyncDisposable
    {
        public Task<ArtimationInvocationReceipt> Begin() =>
            new ArtimationInvocationJournalTenantService().StartAsync(
                JobFixture.Db, JobFixture.TargetOrganizationId,
                new ArtimationInvocationLease(Lease.JobId, Lease.AttemptId,
                    Lease.RunnerInstanceId, Lease.LeaseToken),
                new StartArtimationInvocation("root", "root"));

        public static async Task<Fixture> CreateAsync()
        {
            // Reuse the canonical dispatcher fixture's connection and actor setup.
            // A second synthetic binding is inserted; its historical predecessor
            // is never modified to manufacture a graph plan.
            var f = await ArtimationJobTenantServiceTests.CreateFixtureAsync(maxAttempts: 1);
            ArtyDbContext? controlDb = null;
            try
            {
                var compiled = ArtimationWorkflowCompiler.CompileForPublication(
                    ArtimationWorkflowSchemaVersions.Graph,
                    """
                    {
                      "graphVersion":2,"entryNodeId":"root",
                      "nodes":[{"id":"root","type":"action","actionType":"browser.wait","actionVersion":1,"selector":"body"}]
                    }
                    """, ArtimationRunnerTypes.Web, "microsoft.graph");
                var binding = (ArtimationExecutionBinding)f.Db.Entry(f.Binding).CurrentValues.ToObject();
                binding.Id = Guid.NewGuid();
                binding.ExecutionId = Guid.NewGuid();
                binding.CorrelationId = Guid.NewGuid();
                binding.ExecutablePlanSchemaVersion = compiled.Plan.PlanSchemaVersion;
                binding.ExecutablePlanJson = ArtimationFingerprint.CanonicalizeJson(
                    JsonSerializer.Serialize(compiled.Plan, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
                binding.ExecutablePlanFingerprint = compiled.Plan.Fingerprint;
                binding.WorkflowCompatibilityMode = compiled.Plan.CompatibilityMode;
                binding.BindingFingerprint = ArtimationFingerprint.ComputeObject(new
                {
                    binding.ExecutionId, binding.CorrelationId, binding.ExecutablePlanFingerprint
                });
                f.Db.ArtimationExecutionBindings.Add(binding);
                await f.Db.SaveChangesAsync();

                var command = f.CreateCommand() with
                {
                    ExecutionBindingId = binding.Id,
                    IdempotencyKey = "journal:" + binding.ExecutionId.ToString("N")
                };
                await new ArtimationJobTenantService().CreateAsync(f.Db, f.TargetOrganizationId, command);

                controlDb = new ArtyDbContext(new DbContextOptionsBuilder<ArtyDbContext>()
                    .UseInMemoryDatabase("invocation-recovery-control-" + Guid.NewGuid()).Options);
                var registry = new ArtimationRunnerRegistryService(controlDb);
                var runner = await registry.RegisterOrUpdateAsync(new ArtimationRunnerRegistrationDraft(
                    Guid.NewGuid(), ArtimationRunnerTypes.Web, ArtimationRunnerScopes.Hosted, null,
                    new[] { "Commercial" }, "journal.test", new string('9', 64),
                    ArtimationProtocol.CurrentVersion, 4));
                var dispatcher = new ArtimationDispatcherTenantService(registry);
                var lease = Assert.IsType<ArtimationDispatchLease>(await dispatcher.ClaimNextAsync(
                    f.Db, f.TargetOrganizationId, runner.RunnerInstanceId));
                await dispatcher.StartAsync(f.Db, lease.JobId, lease.AttemptId,
                    lease.RunnerInstanceId, lease.LeaseToken);
                return new Fixture(f, controlDb, dispatcher, lease);
            }
            catch
            {
                if (controlDb is not null)
                    await controlDb.DisposeAsync();
                await f.DisposeAsync();
                throw;
            }
        }

        public async ValueTask DisposeAsync()
        {
            await JobFixture.DisposeAsync();
            await ControlDb.DisposeAsync();
        }
    }
}
