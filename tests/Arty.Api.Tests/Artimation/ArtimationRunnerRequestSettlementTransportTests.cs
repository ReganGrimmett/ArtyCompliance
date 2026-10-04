using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using ArtimationRunnerClaimControl = Arty.Infrastructure.Artimation.Runner.ArtimationRunnerClaimControl;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Infrastructure.Artimation.Runner;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Artimation;

[Collection(ArtimationRunnerSignedProgramCollection.Name)]
public sealed class ArtimationRunnerRequestSettlementTransportTests
{
    [Theory]
    [InlineData(false, true)][InlineData(false, false)][InlineData(true, true)][InlineData(true, false)]
    public async Task Genuine_signed_workflow_settlement_is_readonly_and_matches_the_original_native_selector(bool legacy, bool success)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(legacy: legacy, unclaimed: true);
        using var transport = Transport(f); var claim = await transport.ClaimAsync(f.Target, Guid.NewGuid()); Assert.NotNull(claim);
        Assert.Null(await transport.ReadSettlementAsync(f.Target, claim.RequestId));
        var executor = new Executor(success);
        var exit = await new ArtimationRunnerLeaseLifecycle(transport, new Factory(executor), Options(f)).RunAsync(claim);
        Assert.True(exit.TerminalAcknowledged); Assert.Equal(1, executor.Calls);
        await using (var db = f.OpenTenant())
        {
            var binding = await db.ArtimationExecutionBindings.AsNoTracking().SingleAsync();
            (await db.ArtimationConnections.SingleAsync(v => v.Id == binding.ConnectionId)).Status = "Disabled";
            await db.SaveChangesAsync();
        }
        var before = await f.SnapshotAsync(); var receipt = await transport.ReadSettlementAsync(f.Target, claim.RequestId);
        Assert.NotNull(receipt); Assert.Equal(success ? "Succeeded" : "Failed", receipt.AttemptState);
        Assert.Equal(claim.AttemptId, receipt.AttemptId); Assert.Equal(claim.RequestId, receipt.RequestId);
        Assert.Equal(ArtimationRunnerSelectorRules.LeaseFingerprint(claim), receipt.LeaseFingerprint);
        Assert.Equal(receipt, await transport.ReadSettlementAsync(f.Target, claim.RequestId));
        Assert.Equal(before, await f.SnapshotAsync()); Assert.Equal(0, f.Secrets.CredentialCalls);
    }
    [Theory]
    [InlineData("lease")][InlineData("timeout")][InlineData("cancel")][InlineData("review")]
    public async Task Server_recovery_or_review_closes_the_exact_original_claim_without_external_replay(string kind)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed: true, review: kind == "review", timeoutSeconds: kind == "timeout" ? 5 : 600);
        using var transport = Transport(f); var claim = await transport.ClaimAsync(f.Target, Guid.NewGuid()); Assert.NotNull(claim);
        if (kind == "review")
        {
            var executor = new Executor(false);
            var exit = await new ArtimationRunnerLeaseLifecycle(transport, new Factory(executor), Options(f)).RunAsync(claim);
            Assert.False(exit.TerminalAcknowledged); Assert.Equal(1, executor.Calls);
        }
        else
        {
            if (kind == "timeout") { await transport.StartAsync(claim); await Task.Delay(TimeSpan.FromSeconds(6)); }
            if (kind == "cancel")
            {
                await using var scope = f.App.Services.CreateAsyncScope(); await using var db = f.OpenTenant();
                var job = await db.ArtimationJobs.AsNoTracking().SingleAsync();
                await scope.ServiceProvider.GetRequiredService<ArtimationJobTenantService>().CancelAsync(db, f.Target, new(job.Id, job.ConcurrencyToken, f.Actor));
            }
            await using (var db = f.OpenTenant())
            {
                var attempt = await db.ArtimationJobAttempts.SingleAsync(v => v.Id == claim.AttemptId);
                attempt.LeaseExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1); attempt.ConcurrencyToken = Guid.NewGuid(); await db.SaveChangesAsync();
            }
            Assert.Equal(1, (await transport.RecoverAsync(f.Target)).RecoveredCount);
        }
        var before = await f.SnapshotAsync(); var receipt = await transport.ReadSettlementAsync(f.Target, claim.RequestId);
        Assert.NotNull(receipt); Assert.Equal(kind switch { "lease" => "LeaseLost", "timeout" => "TimedOut", "cancel" => "Cancelled", _ => "ReviewPending" }, receipt.AttemptState);
        Assert.Equal(ArtimationRunnerSelectorRules.LeaseFingerprint(claim), receipt.LeaseFingerprint);
        Assert.Equal(before, await f.SnapshotAsync());
    }
    [Theory]
    [InlineData("TargetOrganizationId")][InlineData("ActorOrganizationId")][InlineData("JobId")][InlineData("AttemptId")]
    [InlineData("LeaseToken")][InlineData("NowUtc")][InlineData("Succeeded")][InlineData("FailureCode")][InlineData("Take")]
    public async Task Strict_settlement_body_rejects_client_authority_and_outcome_before_tenant_open(string field)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed: true);
        var body = new Dictionary<string, object> { ["ProtocolVersion"] = f.Body.ProtocolVersion,
            ["ApplicationVersion"] = f.Body.ApplicationVersion, ["BuildSha256"] = f.Body.BuildSha256, [field] = "untrusted" };
        var before = await f.SnapshotAsync(); using var response = await Post(f, Guid.NewGuid(), body);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode); Assert.Empty(f.Tenants.RequestedTargets); Assert.Equal(before, await f.SnapshotAsync());
    }
    [Theory]
    [InlineData("workload")][InlineData("foreign_target")][InlineData("human")][InlineData("build")]
    public async Task Settlement_never_bypasses_current_authenticated_workload_or_target(string change)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed: true);
        using var transport = Transport(f); var claim = await transport.ClaimAsync(f.Target, Guid.NewGuid()); Assert.NotNull(claim);
        if (change == "workload") await f.DisableWorkloadAsync();
        var before = await f.SnapshotAsync(); var targets = f.Tenants.RequestedTargets.Count;
        var body = new { f.Body.ProtocolVersion, f.Body.ApplicationVersion, BuildSha256 = change == "build" ? new string('f', 64) : f.Body.BuildSha256 };
        using var response = await Post(f, claim.RequestId, body, change == "foreign_target" ? Guid.NewGuid() : f.Target, change == "human" ? f.HumanToken : null);
        Assert.Contains(response.StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.Conflict, HttpStatusCode.Unauthorized });
        Assert.Equal(targets, f.Tenants.RequestedTargets.Count); Assert.Equal(before, await f.SnapshotAsync());
    }
    [Fact]
    public async Task Unknown_original_request_is_no_content_and_never_a_native_settlement_receipt()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed: true);
        using var transport = Transport(f); var before = await f.SnapshotAsync();
        Assert.Null(await transport.ReadSettlementAsync(f.Target, Guid.NewGuid())); Assert.Equal(before, await f.SnapshotAsync());
    }
    private static ArtimationRunnerHostOptions Options(ArtimationRunnerLeaseOperationSignedFixture f) => new("https://arty-native-acceptance.test/", f.Authentication.RunnerId, "Windows", f.Body.ApplicationVersion, f.Body.BuildSha256, [f.Target], Guid.NewGuid());
    private static ArtimationRunnerHttpTransport Transport(ArtimationRunnerLeaseOperationSignedFixture f) => new(Options(f), new Token(f), new HttpClient(f.App.Server.CreateHandler()), TimeProvider.System);
    private static async Task<HttpResponseMessage> Post(ArtimationRunnerLeaseOperationSignedFixture f, Guid request, object body, Guid? target = null, string? token = null)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, $"/api/artimation/runner/targets/{target ?? f.Target:D}/requests/{request:D}/settlement") { Content = JsonContent.Create(body) };
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token ?? f.Authentication.Token()); return await f.Client.SendAsync(message);
    }
    private sealed class Token(ArtimationRunnerLeaseOperationSignedFixture f) : IArtimationRunnerAccessTokenProvider
    { public Task<ArtimationRunnerAccessToken> GetAsync(CancellationToken ct = default) => Task.FromResult(new ArtimationRunnerAccessToken(f.Authentication.Token(), DateTime.UtcNow.AddMinutes(5))); }
    private sealed class Factory(Executor executor) : IArtimationNativeAttemptExecutorFactory
    { public Task<IArtimationNativeAttemptExecutor> CreateAsync(ArtimationRunnerClaimControl claim, CancellationToken ct = default) => Task.FromResult<IArtimationNativeAttemptExecutor>(executor); }
    private sealed class Executor(bool success) : IArtimationNativeAttemptExecutor
    {
        internal int Calls;
        public Task<ArtimationNativeActionResult> ExecuteAsync(ArtimationNativeActionRequest request, CancellationToken ct = default)
        { Calls++; return Task.FromResult(new ArtimationNativeActionResult(request.InvocationId, request.InvocationConcurrencyToken, success, success ? "{\"result\":{\"os\":\"synthetic\"}}" : "{}", success ? null : "collection.failed", success ? null : "Native action failed.")); }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}