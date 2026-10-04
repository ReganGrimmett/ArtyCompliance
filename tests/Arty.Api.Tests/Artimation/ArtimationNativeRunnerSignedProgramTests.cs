using Arty.Api.Data;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Infrastructure.Artimation.Runner;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Artimation;

// Actual Program/JWT/tenant/runtime transport; native OS work alone is synthetic.
[Collection(ArtimationRunnerSignedProgramCollection.Name)]
public sealed partial class ArtimationNativeRunnerSignedProgramTests
{
    [Theory]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, false, true)]
    public async Task Genuine_signed_claim_native_observation_and_server_settlement_survive_lost_outcome_ack(
        bool legacy, bool succeeded, bool loseOutcome)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(legacy: legacy, unclaimed: true);
        var options = Options(f);
        using var wire = new Wire(f, loseOutcome);
        using var transport = Transport(f, options, wire);
        var registration = await transport.SelfAsync(); options.RequireRegistration(registration);
        options.RequireRegistration(await transport.RegistryHeartbeatAsync(registration));
        var requestId = Guid.NewGuid();
        var lease = await transport.ClaimAsync(f.Target, requestId);
        Assert.NotNull(lease); Assert.Equal(requestId, lease.RequestId); Assert.Equal(f.JobId, lease.JobId);
        var executor = new Native(succeeded);
        var exit = await new ArtimationRunnerLeaseLifecycle(transport, new Factory(executor), options).RunAsync(lease);
        Assert.True(exit.TerminalAcknowledged);
        Assert.Equal(succeeded ? "artimation.runner.host.succeeded" : "artimation.runner.host.failed", exit.ReasonCode);
        Assert.Equal(1, executor.Calls); Assert.Equal(1, executor.Disposals);
        Assert.Equal(loseOutcome ? 2 : 1, wire.Outcomes);
        Assert.Equal(loseOutcome ? 2 : 1, wire.OutcomeBodies.Count);
        if (loseOutcome) Assert.Equal(wire.OutcomeBodies[0], wire.OutcomeBodies[1]);
        await using var tenant = f.OpenTenant();
        var job = await tenant.ArtimationJobs.AsNoTracking().SingleAsync();
        var attempt = await tenant.ArtimationJobAttempts.AsNoTracking().SingleAsync();
        var invocation = await tenant.ArtimationActionInvocations.AsNoTracking().SingleAsync();
        Assert.Equal(succeeded ? ArtimationJobStates.Succeeded : ArtimationJobStates.Failed, job.State);
        Assert.Equal(job.State, attempt.State); Assert.NotNull(job.CompletedAtUtc);
        Assert.Equal(job.CompletedAtUtc, attempt.CompletedAtUtc);
        Assert.Equal(requestId, attempt.WorkloadClaimRequestId); Assert.Equal(f.WorkloadBindingId, attempt.WorkloadBindingId);
        Assert.Equal(succeeded ? "Succeeded" : "Failed", invocation.State);
        Assert.Single(await tenant.ArtimationJobTransitions.AsNoTracking().Where(v => v.ReasonCode ==
            (succeeded ? "dispatch.workflow_succeeded" : "dispatch.workflow_failed")).ToArrayAsync());
        await using var centralScope = f.App.Services.CreateAsyncScope();
        var capacity = await centralScope.ServiceProvider.GetRequiredService<ArtyDbContext>()
            .ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync();
        Assert.NotNull(capacity.ReleasedAtUtc); Assert.Equal(lease.LeaseToken, capacity.LeaseToken);
        Assert.Equal(lease.JobId, capacity.JobId); Assert.Equal(lease.AttemptId, capacity.AttemptId);
        var before = await f.SnapshotAsync();
        var replay = await new ArtimationRunnerLeaseLifecycle(transport, new Factory(executor), options).RunAsync(lease);
        Assert.False(replay.TerminalAcknowledged); Assert.Equal(1, executor.Calls);
        Assert.Equal(before, await f.SnapshotAsync());
    }

    [Theory]
    [InlineData("workload")]
    [InlineData("source")]
    public async Task Revocation_after_genuine_claim_prevents_native_start_without_erasing_original_attempt(string change)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(legacy: true, unclaimed: true);
        var options = Options(f); using var wire = new Wire(f, false); using var transport = Transport(f, options, wire);
        var lease = await transport.ClaimAsync(f.Target, Guid.NewGuid()); Assert.NotNull(lease);
        if (change == "workload")
        {
            await using var scope = f.App.Services.CreateAsyncScope();
            var central = scope.ServiceProvider.GetRequiredService<ArtyDbContext>();
            var binding = await central.ArtimationRunnerWorkloadBindings.SingleAsync(v => v.Id == f.WorkloadBindingId);
            binding.IsEnabled = false; binding.DisabledAtUtc = DateTime.UtcNow; binding.ConcurrencyToken = Guid.NewGuid();
            await central.SaveChangesAsync();
        }
        else
        {
            await using var tenant = f.OpenTenant();
            var binding = await tenant.ArtimationExecutionBindings.AsNoTracking().SingleAsync();
            var connection = await tenant.ArtimationConnections.SingleAsync(v => v.Id == binding.ConnectionId && v.TargetOrganizationId == f.Target);
            connection.Status = Arty.Application.Artimation.ArtimationConnectionStatuses.Disabled; await tenant.SaveChangesAsync();
        }
        var before = await f.SnapshotAsync(); var executor = new Native(true);
        var exit = await new ArtimationRunnerLeaseLifecycle(transport, new Factory(executor), options).RunAsync(lease);
        Assert.False(exit.TerminalAcknowledged); Assert.Equal(0, executor.Calls); Assert.Equal(0, wire.Outcomes);
        Assert.Equal(before, await f.SnapshotAsync());
        await using var final = f.OpenTenant();
        Assert.Equal(ArtimationAttemptStates.Dispatching, (await final.ArtimationJobAttempts.AsNoTracking().SingleAsync()).State);
    }

    [Fact]
    public async Task Signed_native_transport_cannot_claim_a_foreign_target_even_when_local_configuration_lists_it()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed: true);
        var foreign = Guid.NewGuid(); var options = Options(f) with { TargetOrganizationIds = [f.Target, foreign] };
        using var wire = new Wire(f, false); using var transport = Transport(f, options, wire);
        var before = await f.SnapshotAsync();
        var denied = await Assert.ThrowsAsync<ArtimationRunnerHostException>(() => transport.ClaimAsync(foreign, Guid.NewGuid()));
        Assert.Equal(403, denied.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
        Assert.Equal(0, wire.Outcomes); Assert.DoesNotContain(foreign, f.Tenants.RequestedTargets);
    }

    private static ArtimationRunnerHostOptions Options(ArtimationRunnerLeaseOperationSignedFixture f) =>
        new("https://arty-native-acceptance.test/", f.Authentication.RunnerId, "Windows", f.Body.ApplicationVersion,
            f.Body.BuildSha256, [f.Target], Guid.NewGuid());
    private static ArtimationRunnerHttpTransport Transport(ArtimationRunnerLeaseOperationSignedFixture f,
        ArtimationRunnerHostOptions options, Wire wire) => new(options, new Token(f), new HttpClient(wire), TimeProvider.System);
    private sealed class Token(ArtimationRunnerLeaseOperationSignedFixture f) : IArtimationRunnerAccessTokenProvider
    {
        public Task<ArtimationRunnerAccessToken> GetAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new ArtimationRunnerAccessToken(f.Authentication.Token(), DateTime.UtcNow.AddMinutes(5)));
    }
    private sealed class Wire : DelegatingHandler
    {
        private readonly bool _lose; public int Outcomes; public List<string> OutcomeBodies = [];
        internal Func<CancellationToken, Task>? BeforeCompletion { get; set; }
        internal Wire(ArtimationRunnerLeaseOperationSignedFixture f, bool lose) : base(f.App.Server.CreateHandler()) => _lose = lose;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var outcome = request.RequestUri!.AbsolutePath.EndsWith("/outcome", StringComparison.Ordinal);
            if (outcome) { Outcomes++; OutcomeBodies.Add(await request.Content!.ReadAsStringAsync(ct)); }
            if (BeforeCompletion is not null && request.RequestUri!.AbsolutePath.EndsWith("/complete", StringComparison.Ordinal))
                await BeforeCompletion(ct);
            var response = await base.SendAsync(request, ct);
            if (_lose && outcome && Outcomes == 1 && response.IsSuccessStatusCode)
            { response.Dispose(); throw new HttpRequestException("Synthetic lost committed receipt."); }
            return response;
        }
    }
    private sealed class Factory(Native executor) : IArtimationNativeAttemptExecutorFactory
    {
        public Task<IArtimationNativeAttemptExecutor> CreateAsync(Arty.Infrastructure.Artimation.Runner.ArtimationRunnerClaimControl lease,
            CancellationToken cancellationToken = default) => Task.FromResult<IArtimationNativeAttemptExecutor>(executor);
    }
    private sealed class Native(bool succeeded) : IArtimationNativeAttemptExecutor
    {
        public int Calls, Disposals;
        public Task<ArtimationNativeActionResult> ExecuteAsync(ArtimationNativeActionRequest request,
            CancellationToken cancellationToken = default)
        {
            Calls++; return Task.FromResult(new ArtimationNativeActionResult(request.InvocationId, request.InvocationConcurrencyToken,
                succeeded, succeeded ? "{\"result\":{\"os\":\"synthetic\"}}" : "{}", succeeded ? null : "collection.failed",
                succeeded ? null : "Native action did not succeed."));
        }
        public ValueTask DisposeAsync() { Disposals++; return ValueTask.CompletedTask; }
    }
}