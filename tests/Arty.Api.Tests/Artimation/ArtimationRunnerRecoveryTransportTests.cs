using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Endpoints;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Artimation;

[Collection(ArtimationRunnerSignedProgramCollection.Name)]
public sealed class ArtimationRunnerRecoveryTransportTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Signed_original_pinned_expiry_cleanup_allows_revoked_actor_and_source_and_replays_no_new_work(bool legacy)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(legacy: legacy, provider: true);
        await ExpireAsync(f);
        await using (var services = f.App.Services.CreateAsyncScope())
        {
            var db = services.ServiceProvider.GetRequiredService<ArtyDbContext>();
            (await db.ThirdPartyAccessGrants.SingleAsync(v => v.Id == f.GrantId)).IsActive = false;
            if (f.SourceId != Guid.Empty) (await db.ApplicationUserSyncSources.SingleAsync(v => v.Id == f.SourceId)).ConcurrencyToken = Guid.NewGuid();
            await db.SaveChangesAsync();
        }
        await using (var db = f.OpenTenant())
        {
            var binding = await db.ArtimationExecutionBindings.AsNoTracking().SingleAsync();
            (await db.ArtimationConnections.SingleAsync(v => v.Id == binding.ConnectionId)).Status = "Disabled";
            await db.SaveChangesAsync();
        }
        using var response = await PostAsync(f, Body(f)); Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync();
        Assert.Equal(new ArtimationRunnerRecoveryControl(1, 1), JsonSerializer.Deserialize<ArtimationRunnerRecoveryControl>(text, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());

        foreach (var privateName in new[] { "LeaseToken", "ActorOrganization", "SourceAdmission", "secretref:", "ExecutablePlan" })
            Assert.DoesNotContain(privateName, text, StringComparison.OrdinalIgnoreCase);
        await using var restart = f.OpenTenant();
        var attempt = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync();
        Assert.Equal(f.WorkloadBindingId, attempt.WorkloadBindingId); Assert.Null(attempt.WorkloadClaimRequestId);
        Assert.Equal(ArtimationAttemptStates.LeaseLost, attempt.State); Assert.True(attempt.Retryable);
        Assert.Equal(ArtimationJobStates.Queued, (await restart.ArtimationJobs.AsNoTracking().SingleAsync()).State);
        var history = await f.SnapshotAsync(); using var again = await PostAsync(f, Body(f));
        Assert.Equal(new ArtimationRunnerRecoveryControl(0, 0), await again.Content.ReadFromJsonAsync<ArtimationRunnerRecoveryControl>());
        Assert.Equal(history, await f.SnapshotAsync()); Assert.Equal(0, f.Secrets.CredentialCalls);
    }
    [Theory]
    [InlineData("TargetOrganizationId")]
    [InlineData("ActorOrganizationId")]
    [InlineData("WorkloadBindingId")]
    [InlineData("WorkloadIdentityFingerprint")]
    [InlineData("RunnerInstanceId")]
    [InlineData("JobId")]
    [InlineData("AttemptId")]
    [InlineData("LeaseToken")]
    [InlineData("RequestId")]
    [InlineData("ConnectionId")]
    [InlineData("Take")]
    [InlineData("NowUtc")]
    [InlineData("Succeeded")]
    [InlineData("Retryable")]
    [InlineData("FailureCode")]
    public async Task Strict_recovery_body_denies_untrusted_selectors_time_and_outcome(string field)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync();
        var body = new Dictionary<string, object?> { ["ProtocolVersion"] = f.Body.ProtocolVersion,
            ["ApplicationVersion"] = f.Body.ApplicationVersion, ["BuildSha256"] = f.Body.BuildSha256, [field] = "untrusted" };
        var before = await f.SnapshotAsync(); using var response = await PostAsync(f, body);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode); Assert.Empty(f.Tenants.RequestedTargets);
        Assert.Equal(before, await f.SnapshotAsync());
    }

    [Theory]
    [InlineData("protocol")]
    [InlineData("version")]
    [InlineData("build")]
    public async Task Recovery_header_must_match_exact_current_approved_policy_before_target_open(string field)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync();
        var body = Body(f); body = field switch { "protocol" => body with { ProtocolVersion = body.ProtocolVersion + 1 },
            "version" => body with { ApplicationVersion = "other" }, _ => body with { BuildSha256 = new string('b', 64) } };
        using var response = await PostAsync(f, body); Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Empty(f.Tenants.RequestedTargets); Assert.Null((await CapacityAsync(f)).ReleasedAtUtc);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Human_or_missing_token_does_not_authorize_recovery(bool human)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync();
        var before = await f.SnapshotAsync(); using var response = await PostAsync(f, Body(f), token: human ? f.HumanToken : "");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode); Assert.Empty(f.Tenants.RequestedTargets);
        Assert.Equal(before, await f.SnapshotAsync()); Assert.Null((await CapacityAsync(f)).ReleasedAtUtc);
    }

    [Fact]
    public async Task Foreign_target_is_denied_before_canonical_tenant_open()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync();
        using var response = await PostAsync(f, Body(f), target: Guid.NewGuid());
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode); Assert.Empty(f.Tenants.RequestedTargets);
        Assert.Null((await CapacityAsync(f)).ReleasedAtUtc);
    }
    [Theory]
    [InlineData("binding")]
    [InlineData("registration")]
    [InlineData("idp")]
    [InlineData("target")]
    [InlineData("relationship")]
    [InlineData("heartbeat")]
    public async Task Disabled_or_expired_original_workload_authority_cannot_perform_cleanup(string change)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(provider: true);
        await ExpireAsync(f); var before = await f.SnapshotAsync(); var capacity = await CapacityAsync(f);
        if (change == "binding") await f.DisableWorkloadAsync();
        else
        {
            await using var services = f.App.Services.CreateAsyncScope(); var db = services.ServiceProvider.GetRequiredService<ArtyDbContext>();
            var registration = await db.ArtimationRunnerRegistrations.SingleAsync(v => v.RunnerInstanceId == f.RunnerId);
            if (change == "registration") registration.IsEnabled = false;
            else if (change == "heartbeat") registration.LastHeartbeatAtUtc = DateTime.UtcNow.AddMinutes(-3);
            else if (change == "idp")
            {
                var binding = await db.ArtimationRunnerWorkloadBindings.SingleAsync(v => v.Id == f.WorkloadBindingId);
                (await db.OrganizationIdentityProviders.SingleAsync(v => v.Id == binding.OrganizationIdentityProviderId)).IsEnabled = false;
            }
            else if (change == "target") (await db.Organizations.SingleAsync(v => v.Id == f.Target)).IsActive = false;
            else (await db.OrganizationRelationships.SingleAsync(v => v.Id == f.RelationshipId)).ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }
        using var response = await PostAsync(f, Body(f)); Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(f.Tenants.RequestedTargets); Assert.Equal(before, await f.SnapshotAsync());
        Assert.Equal(capacity.ReleasedAtUtc, (await CapacityAsync(f)).ReleasedAtUtc);
    }

    [Fact]
    public async Task Trusted_null_original_workload_pins_remain_history_and_are_not_recovery_authority()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(legacyClaim: true);
        await ExpireAsync(f); var before = await f.SnapshotAsync();
        using var response = await PostAsync(f, Body(f)); Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new ArtimationRunnerRecoveryControl(0, 0), await response.Content.ReadFromJsonAsync<ArtimationRunnerRecoveryControl>());
        Assert.Equal(before, await f.SnapshotAsync()); Assert.Null((await CapacityAsync(f)).ReleasedAtUtc);
    }

    [Fact]
    public async Task Current_unexpired_attempt_is_not_settled_or_released()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync();
        var before = await f.SnapshotAsync(); using var response = await PostAsync(f, Body(f));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new ArtimationRunnerRecoveryControl(0, 0), await response.Content.ReadFromJsonAsync<ArtimationRunnerRecoveryControl>());
        Assert.Equal(before, await f.SnapshotAsync()); Assert.Null((await CapacityAsync(f)).ReleasedAtUtc);
    }
    private static ArtimationRunnerRecoveryEndpoints.RecoveryRequest Body(ArtimationRunnerLeaseOperationSignedFixture f) =>
        new(f.Body.ProtocolVersion, f.Body.ApplicationVersion, f.Body.BuildSha256);
    private static async Task<HttpResponseMessage> PostAsync(ArtimationRunnerLeaseOperationSignedFixture f, object body,
        Guid? target = null, string? token = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/artimation/runner/targets/{target ?? f.Target:D}/recover")
            { Content = JsonContent.Create(body) };
        if (token != "") request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token ?? f.Authentication.Token());
        return await f.Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
    }
    private static async Task ExpireAsync(ArtimationRunnerLeaseOperationSignedFixture f)
    {
        await using (var db = f.OpenTenant())
        {
            var attempt = await db.ArtimationJobAttempts.SingleAsync(v => v.Id == f.AttemptId);
            attempt.LeaseExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1); attempt.ConcurrencyToken = Guid.NewGuid();
            await db.SaveChangesAsync();
        }
        await using var services = f.App.Services.CreateAsyncScope(); var central = services.ServiceProvider.GetRequiredService<ArtyDbContext>();
        var capacity = await central.ArtimationRunnerCapacityLeases.SingleAsync(v => v.AttemptId == f.AttemptId);
        capacity.ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1); await central.SaveChangesAsync();
    }
    private static async Task<Arty.Api.Data.Entities.ArtimationRunnerCapacityLease> CapacityAsync(ArtimationRunnerLeaseOperationSignedFixture f)
    {
        await using var services = f.App.Services.CreateAsyncScope();
        return await services.ServiceProvider.GetRequiredService<ArtyDbContext>().ArtimationRunnerCapacityLeases.AsNoTracking()
            .SingleAsync(v => v.AttemptId == f.AttemptId);
    }
}
