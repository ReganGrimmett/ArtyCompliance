using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Endpoints;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Artimation;

[Collection(ArtimationRunnerSignedProgramCollection.Name)]
public sealed class ArtimationRunnerClaimOperationTransportTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Signed_claim_commits_exact_request_and_minimal_lease_then_fresh_request_replay_does_not_allocate_again(bool legacy)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(legacy: legacy, unclaimed: true);
        var body = Body(f); using var first = await PostAsync(f, body); Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var json = await first.Content.ReadAsStringAsync();
        var acquired = JsonSerializer.Deserialize<ArtimationRunnerClaimControl>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.False(acquired.WasReplay); Assert.Equal(f.JobId, acquired.JobId); Assert.Equal(f.Target, acquired.TargetOrganizationId);
        Assert.Equal(f.RunnerId, acquired.RunnerInstanceId); Assert.Equal(body.RequestId, acquired.RequestId);
        Assert.Equal(ArtimationJobStates.Dispatching, acquired.JobState); Assert.Equal(ArtimationAttemptStates.Dispatching, acquired.AttemptState);
        Assert.Equal("no-store", first.Headers.CacheControl?.ToString());
        foreach (var privateName in new[] { "secretref:", "ExecutablePlan", "ActorOrganization", "AccessGrant", "SourceAdmission", "WorkloadIdentity", "PowerShell" })
            Assert.DoesNotContain(privateName, json, StringComparison.OrdinalIgnoreCase);
        var history = await f.SnapshotAsync(); using var replay = await PostAsync(f, body); Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        var same = (await replay.Content.ReadFromJsonAsync<ArtimationRunnerClaimControl>())!;
        Assert.True(same.WasReplay); Assert.Equal(acquired with { WasReplay = true }, same); Assert.Equal(history, await f.SnapshotAsync());
        await using var restart = f.OpenTenant(); var attempt = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync();
        Assert.Equal(body.RequestId, attempt.WorkloadClaimRequestId); Assert.Equal(acquired.AttemptId, attempt.Id);
        ArtimationRunnerClaimRequestFingerprint.RequireReceipt(attempt, f.Target, f.WorkloadBindingId, f.WorkloadFingerprint, body.ToEnvelope());
        Assert.Single(await restart.ArtimationJobTransitions.AsNoTracking().Where(value => value.ReasonCode == "dispatch.lease.acquired").ToArrayAsync());
        await using var services = f.App.Services.CreateAsyncScope();
        var capacity = await services.ServiceProvider.GetRequiredService<ArtyDbContext>().ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync();
        Assert.Equal(attempt.Id, capacity.AttemptId); Assert.Equal(attempt.LeaseToken, capacity.LeaseToken); Assert.Null(capacity.ReleasedAtUtc);
        Assert.Equal(0, f.Secrets.CredentialCalls); Assert.Equal(0, f.Authentication.MetadataRequests);
    }

    [Fact]
    public async Task Provider_claim_preserves_distinct_original_actor_target_without_a_human_security_context()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(provider: true, unclaimed: true);
        using var response = await PostAsync(f, Body(f)); Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var control = (await response.Content.ReadFromJsonAsync<ArtimationRunnerClaimControl>())!;
        await using var tenant = f.OpenTenant(); var binding = await tenant.ArtimationExecutionBindings.AsNoTracking().SingleAsync();
        Assert.NotEqual(binding.ActorOrganizationId, binding.TargetOrganizationId); Assert.Equal(f.Actor.ActorOrganizationId, binding.ActorOrganizationId);
        Assert.Equal(f.Target, control.TargetOrganizationId); Assert.Equal(f.GrantId, binding.AccessGrantId);
        Assert.All(f.Tenants.RequestedTargets, value => Assert.Equal(f.Target, value));
    }

    [Fact]
    public async Task NoWork_is_ephemeral_and_same_uncommitted_request_may_claim_later_queued_work()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync();
        var body = Body(f); var before = await f.SnapshotAsync(); using (var empty = await PostAsync(f, body)) Assert.Equal(HttpStatusCode.NoContent, empty.StatusCode);
        Assert.Equal(before, await f.SnapshotAsync());
        var queued = await QueueAdditionalAsync(f, "claim-work-after-no-work");
        using var response = await PostAsync(f, body); Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var control = (await response.Content.ReadFromJsonAsync<ArtimationRunnerClaimControl>())!;
        Assert.Equal(queued, control.JobId); Assert.False(control.WasReplay);
        await using var read = f.OpenTenant(); Assert.Equal(2, await read.ArtimationJobAttempts.CountAsync());
        Assert.Equal(1, await read.ArtimationJobAttempts.CountAsync(value => value.WorkloadClaimRequestId == body.RequestId));
    }

    [Fact]
    public async Task Already_started_exact_request_replays_same_running_attempt_without_new_transition()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed: true);
        var body = Body(f); using var first = await PostAsync(f, body); var control = (await first.Content.ReadFromJsonAsync<ArtimationRunnerClaimControl>())!;
        using (var start = await f.PostAsync("start", Lease(control), job: control.JobId, attempt: control.AttemptId)) Assert.Equal(HttpStatusCode.OK, start.StatusCode);
        var history = await f.SnapshotAsync(); using var replay = await PostAsync(f, body); Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        var same = (await replay.Content.ReadFromJsonAsync<ArtimationRunnerClaimControl>())!;
        Assert.True(same.WasReplay); Assert.Equal(control.AttemptId, same.AttemptId); Assert.Equal(control.LeaseToken, same.LeaseToken);
        Assert.Equal(ArtimationJobStates.Running, same.JobState); Assert.Equal(history, await f.SnapshotAsync());
    }

    [Theory]
    [InlineData("expired")]
    [InlineData("terminal")]
    public async Task Committed_request_never_claims_another_job_after_original_lease_expiry_or_completion(string settled)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed: true);
        var body = Body(f); using var first = await PostAsync(f, body); Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var control = (await first.Content.ReadFromJsonAsync<ArtimationRunnerClaimControl>())!;
        if (settled == "expired")
        {
            await using var tenant = f.OpenTenant(); var attempt = await tenant.ArtimationJobAttempts.SingleAsync();
            attempt.LeaseExpiresAtUtc = DateTime.UtcNow.AddSeconds(-1); attempt.ConcurrencyToken = Guid.NewGuid(); await tenant.SaveChangesAsync();
        }
        else
        {
            using (var start = await f.PostAsync("start", Lease(control), job: control.JobId, attempt: control.AttemptId)) Assert.Equal(HttpStatusCode.OK, start.StatusCode);
            using var next = await f.PostAsync("invocations/next", Lease(control), job: control.JobId, attempt: control.AttemptId);
            var action = Assert.Single((await next.Content.ReadFromJsonAsync<ArtimationWorkflowAdmissionResult>())!.Actions);
            using (var outcome = await f.PostAsync($"invocations/{action.Request.InvocationId:D}/outcome", new ArtimationRunnerLeaseOperationEndpoints.InvocationOutcomeRequest(
                control.LeaseToken, control.ProtocolVersion, control.ApplicationVersion, control.BuildSha256,
                action.Request.InvocationConcurrencyToken, true, "{\"result\":{\"os\":\"synthetic\"}}"), job: control.JobId, attempt: control.AttemptId))
                Assert.Equal(HttpStatusCode.OK, outcome.StatusCode);
            using (var complete = await f.PostAsync("complete", Lease(control), job: control.JobId, attempt: control.AttemptId)) Assert.Equal(HttpStatusCode.OK, complete.StatusCode);
        }
        var other = await QueueAdditionalAsync(f, "claim-other-after-settled"); var before = await f.SnapshotAsync();
        using var denied = await PostAsync(f, body); Assert.Equal(HttpStatusCode.Conflict, denied.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
        await using var restart = f.OpenTenant(); Assert.Single(await restart.ArtimationJobAttempts.ToArrayAsync());
        Assert.Equal(ArtimationJobStates.Queued, (await restart.ArtimationJobs.AsNoTracking().SingleAsync(value => value.Id == other)).State);
    }

    [Theory]
    [InlineData("version")]
    [InlineData("build")]
    public async Task Same_request_with_newly_approved_but_different_envelope_conflicts_without_switching_original_lease(string change)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed: true);
        var body = Body(f); using (var claim = await PostAsync(f, body)) Assert.Equal(HttpStatusCode.OK, claim.StatusCode);
        await using (var services = f.App.Services.CreateAsyncScope())
        {
            var registry = services.ServiceProvider.GetRequiredService<ArtimationRunnerRegistryService>(); var current = (await registry.GetAsync(f.RunnerId))!;
            await registry.RegisterOrUpdateAsync(new(current.RunnerInstanceId, current.RunnerType, current.ScopeType, current.ScopeOrganizationId,
                current.AllowedCloudEnvironments, change == "version" ? "new.approved" : current.ApplicationVersion,
                change == "build" ? new string('f', 64) : current.BuildSha256, current.ProtocolVersion, current.MaxConcurrentJobs), current.ConcurrencyToken);
        }
        var changed = change == "version" ? body with { ApplicationVersion = "new.approved" } : body with { BuildSha256 = new string('f', 64) };
        var before = await f.SnapshotAsync(); using var denied = await PostAsync(f, changed);
        Assert.Equal(HttpStatusCode.Conflict, denied.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
    }

    [Fact]
    public async Task Foreign_target_claim_is_denied_before_canonical_tenant_open()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed: true);
        var before = await f.SnapshotAsync(); using var denied = await PostAsync(f, Body(f), target: Guid.NewGuid());
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode); Assert.Empty(f.Tenants.RequestedTargets); Assert.Equal(before, await f.SnapshotAsync());
    }

    [Theory]
    [InlineData("human")]
    [InlineData("anonymous")]
    [InlineData("disabled")]
    public async Task Human_anonymous_or_disabled_workload_cannot_claim_work(string identity)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed: true);
        if (identity == "disabled") await f.DisableWorkloadAsync();
        var before = await f.SnapshotAsync(); using var denied = await PostAsync(f, Body(f),
            token: identity == "human" ? f.HumanToken : identity == "anonymous" ? "" : null);
        Assert.Equal(identity == "disabled" ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized, denied.StatusCode);
        Assert.Empty(f.Tenants.RequestedTargets); Assert.Equal(before, await f.SnapshotAsync());
    }

    [Theory]
    [InlineData("targetOrganizationId")]
    [InlineData("actorOrganizationId")]
    [InlineData("accessGrantId")]
    [InlineData("requestedByUserId")]
    [InlineData("permissions")]
    [InlineData("workloadBindingId")]
    [InlineData("workloadIdentityFingerprint")]
    [InlineData("jobId")]
    [InlineData("attemptId")]
    [InlineData("leaseToken")]
    [InlineData("connectionId")]
    [InlineData("tenantConnectionString")]
    [InlineData("recipe")]
    [InlineData("retryable")]
    [InlineData("maxConcurrentJobs")]
    public async Task Strict_claim_DTO_denies_every_untrusted_authority_selector_without_open_or_mutation(string property)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed: true);
        var body = JsonSerializer.SerializeToElement(Body(f), new JsonSerializerOptions(JsonSerializerDefaults.Web))
            .EnumerateObject().ToDictionary(value => value.Name, value => (object?)value.Value);
        body[property] = "untrusted"; var before = await f.SnapshotAsync(); using var denied = await PostAsync(f, body);
        Assert.Equal(HttpStatusCode.BadRequest, denied.StatusCode); Assert.Empty(f.Tenants.RequestedTargets); Assert.Equal(before, await f.SnapshotAsync());
    }

    [Theory]
    [InlineData("empty-request", 409)]
    [InlineData("protocol", 409)]
    [InlineData("whitespace-version", 409)]
    [InlineData("upper-build", 409)]
    [InlineData("other-version", 403)]
    [InlineData("other-build", 403)]
    public async Task Claim_envelope_must_be_canonical_and_match_the_current_approved_runner(string change, int status)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed: true); var body = Body(f);
        body = change switch
        {
            "empty-request" => body with { RequestId = Guid.Empty }, "protocol" => body with { ProtocolVersion = body.ProtocolVersion + 1 },
            "whitespace-version" => body with { ApplicationVersion = " " + body.ApplicationVersion },
            "upper-build" => body with { BuildSha256 = body.BuildSha256.ToUpperInvariant() },
            "other-version" => body with { ApplicationVersion = "other.approved.version" }, _ => body with { BuildSha256 = new string('e', 64) }
        };
        var before = await f.SnapshotAsync(); using var denied = await PostAsync(f, body);
        Assert.Equal(status, (int)denied.StatusCode); Assert.Empty(f.Tenants.RequestedTargets); Assert.Equal(before, await f.SnapshotAsync());
    }

    [Theory]
    [InlineData("collect")]
    [InlineData("grant")]
    public async Task Late_original_actor_revoke_after_provisional_capacity_creates_no_attempt_and_releases_only_new_capacity(string change)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(provider: true, unclaimed: true);
        var body = Body(f); var before = await f.SnapshotAsync();
        f.ControlPlanes.Arm(() => HasStagedClaim(f, body.RequestId), async () =>
        {
            await using var services = f.App.Services.CreateAsyncScope(); var db = services.ServiceProvider.GetRequiredService<ArtyDbContext>();
            if (change == "collect") db.RolePermissions.RemoveRange(await db.RolePermissions.Where(value => value.Permission.Name == ArtyPermissions.Artimation.Collection.Collect).ToArrayAsync());
            else (await db.ThirdPartyAccessGrants.SingleAsync(value => value.Id == f.GrantId)).IsActive = false;
            await db.SaveChangesAsync();
        });
        using var denied = await PostAsync(f, body); Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode); Assert.Equal(1, f.ControlPlanes.HookCalls);
        Assert.Equal(before, await f.SnapshotAsync()); await using var services = f.App.Services.CreateAsyncScope();
        var capacity = await services.ServiceProvider.GetRequiredService<ArtyDbContext>().ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync();
        Assert.NotNull(capacity.ReleasedAtUtc); Assert.Equal("dispatch.tenant_commit_failed", capacity.ReleaseReason);
        Assert.Equal(f.JobId, capacity.JobId); Assert.Equal(f.Target, capacity.TargetOrganizationId);
        await using var reload = f.OpenTenant(); Assert.Empty(await reload.ArtimationJobAttempts.ToArrayAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Postcommit_unavailable_hands_out_nothing_preserves_original_dispatching_and_retry_does_not_remint(bool revokeBeforeRetry)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed: true); var body = Body(f);
        TenantDbContext? originalClaim = null;
        f.ControlPlanes.Arm(() => ClaimScopeWasDisposed(f, body.RequestId, ref originalClaim), () => throw new ArtimationConnectionAuthorityUnavailableException());
        using var unavailable = await PostAsync(f, body); Assert.Equal(HttpStatusCode.ServiceUnavailable, unavailable.StatusCode); Assert.Equal(1, f.ControlPlanes.HookCalls);
        await using var read = f.OpenTenant(); var attempt = await read.ArtimationJobAttempts.AsNoTracking().SingleAsync();
        Assert.Equal(ArtimationAttemptStates.Dispatching, attempt.State); Assert.Equal(body.RequestId, attempt.WorkloadClaimRequestId);
        Assert.Null(attempt.StartedAtUtc); Assert.Null(attempt.CompletedAtUtc); Assert.Equal(ArtimationJobStates.Dispatching, (await read.ArtimationJobs.AsNoTracking().SingleAsync()).State);
        var before = await f.SnapshotAsync();
        if (revokeBeforeRetry) await f.RevokeSourceAsync();
        using var retry = await PostAsync(f, body); Assert.Equal(revokeBeforeRetry ? HttpStatusCode.Conflict : HttpStatusCode.OK, retry.StatusCode);
        if (!revokeBeforeRetry)
        {
            var same = (await retry.Content.ReadFromJsonAsync<ArtimationRunnerClaimControl>())!;
            Assert.True(same.WasReplay); Assert.Equal(attempt.Id, same.AttemptId); Assert.Equal(attempt.LeaseToken, same.LeaseToken);
        }
        Assert.Equal(before, await f.SnapshotAsync()); await using var services = f.App.Services.CreateAsyncScope();
        var capacity = await services.ServiceProvider.GetRequiredService<ArtyDbContext>().ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync();
        Assert.Equal(attempt.Id, capacity.AttemptId); Assert.Equal(attempt.LeaseToken, capacity.LeaseToken); Assert.Null(capacity.ReleasedAtUtc);
    }

    [Fact]
    public async Task Supported_same_registration_reenrollment_cannot_reinterpret_committed_request_as_another_job()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed: true);
        var body = Body(f); using var first = await PostAsync(f, body); Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var claimed = (await first.Content.ReadFromJsonAsync<ArtimationRunnerClaimControl>())!;
        var another = await QueueAdditionalAsync(f, "claim-no-latest-enrollment-fallback");
        Guid replacement;
        await using (var services = f.App.Services.CreateAsyncScope())
        {
            var db = services.ServiceProvider.GetRequiredService<ArtyDbContext>();
            var member = await db.OrganizationMemberships.AsNoTracking().SingleAsync(value =>
                value.OrganizationId == f.Target && value.UserId == f.Actor.UserId!.Value.ToString("D"));
            var permission = new Arty.Api.Data.Identity.Entities.Permission { Name = ArtyPermissions.Artimation.Runner.Admin,
                Module = "Artimation", Description = "Synthetic persisted enrollment administration." };
            db.AddRange(permission, new Arty.Api.Data.Identity.Entities.RolePermission { RoleId = member.RoleId, PermissionId = permission.Id });
            await db.SaveChangesAsync(); db.ChangeTracker.Clear();
            var admin = await ArtimationPersistedActorAuthorityReader.ReadAsync(db,
                new(f.Actor.UserId!.Value, f.Target, f.Target, null, "DirectMember", null, null));
            Assert.NotNull(admin);
            var original = await db.ArtimationRunnerWorkloadBindings.AsNoTracking().SingleAsync(value => value.Id == f.WorkloadBindingId);
            var registry = services.ServiceProvider.GetRequiredService<ArtimationRunnerRegistryService>();
            var current = (await registry.GetAsync(f.RunnerId))!;
            var enrollment = services.ServiceProvider.GetRequiredService<ArtimationRunnerEnrollmentService>();
            await enrollment.DisableAsync(f.Target, f.RunnerId, original.ConcurrencyToken, admin);
            db.ChangeTracker.Clear();
            var next = await enrollment.EnrollAsync(f.Target, new(new(current.RunnerInstanceId, current.RunnerType,
                current.ScopeType, current.ScopeOrganizationId, current.AllowedCloudEnvironments, current.ApplicationVersion,
                current.BuildSha256, current.ProtocolVersion, current.MaxConcurrentJobs), original.AuthorityProfileKey,
                original.Issuer, original.TenantId, original.ServicePrincipalObjectId, original.ApplicationId, current.ConcurrencyToken), admin);
            Assert.Equal(current.Id, next.Registration.Id); Assert.NotEqual(original.Id, next.WorkloadBindingId);
            replacement = next.WorkloadBindingId;
        }
        // The same real JWT now resolves to a different enabled binding. It is valid
        // authentication, but cannot reinterpret the original committed request UUID.
        using (var self = new HttpRequestMessage(HttpMethod.Get, "/api/artimation/runner/self"))
        {
            self.Headers.Authorization = new AuthenticationHeaderValue("Bearer", f.Authentication.Token());
            using var response = await f.Client.SendAsync(self, HttpCompletionOption.ResponseHeadersRead);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        var history = await f.SnapshotAsync(); using var denied = await PostAsync(f, body);
        Assert.Equal(HttpStatusCode.Conflict, denied.StatusCode); Assert.Equal(history, await f.SnapshotAsync());
        await using var restart = f.OpenTenant(); var attempt = Assert.Single(await restart.ArtimationJobAttempts.AsNoTracking().ToArrayAsync());
        Assert.Equal(claimed.AttemptId, attempt.Id); Assert.Equal(claimed.LeaseToken, attempt.LeaseToken);
        Assert.Equal(f.WorkloadBindingId, attempt.WorkloadBindingId); Assert.NotEqual(replacement, attempt.WorkloadBindingId);
        Assert.Equal(ArtimationJobStates.Queued, (await restart.ArtimationJobs.AsNoTracking().SingleAsync(value => value.Id == another)).State);
        await using var final = f.App.Services.CreateAsyncScope(); var central = final.ServiceProvider.GetRequiredService<ArtyDbContext>();
        var capacity = Assert.Single(await central.ArtimationRunnerCapacityLeases.AsNoTracking().ToArrayAsync());
        Assert.Equal(attempt.Id, capacity.AttemptId); Assert.Equal(attempt.LeaseToken, capacity.LeaseToken); Assert.Null(capacity.ReleasedAtUtc);
    }
    [Theory]
    [InlineData("other-provider")]
    [InlineData("other-access-path")]
    [InlineData("disallowed-cloud")]
    public async Task Immutable_ineligible_prefix_over_twenty_does_not_hide_eligible_tail(string prefix)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(provider: true, unclaimed: true);
        var skipped = new List<Guid>();
        await using (var db = f.OpenTenant())
        {
            (await db.ArtimationJobs.SingleAsync(v => v.Id == f.JobId)).NextAttemptAtUtc = DateTime.UtcNow.AddHours(1);
            await db.SaveChangesAsync();
        }
        for (var index = 0; index < 21; index++)
            skipped.Add(await QueueAdditionalAsync(f, $"prefix-{index}", binding =>
            {
                if (prefix == "other-provider") binding.ActorOrganizationId = Guid.NewGuid();
                else if (prefix == "other-access-path") binding.AccessPath = "DirectMember";
                else binding.CloudEnvironment = "Government";
            }));
        var tail = await QueueAdditionalAsync(f, "eligible-tail");
        await using var beforeDb = f.OpenTenant();
        var before = JsonSerializer.Serialize(await beforeDb.ArtimationJobs.AsNoTracking()
            .Where(v => skipped.Contains(v.Id)).OrderBy(v => v.Id).ToArrayAsync());
        using var response = await PostAsync(f, Body(f)); Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(tail, (await response.Content.ReadFromJsonAsync<ArtimationRunnerClaimControl>())!.JobId);
        await using var restart = f.OpenTenant();
        Assert.Equal(before, JsonSerializer.Serialize(await restart.ArtimationJobs.AsNoTracking()
            .Where(v => skipped.Contains(v.Id)).OrderBy(v => v.Id).ToArrayAsync()));
        var attempt = Assert.Single(await restart.ArtimationJobAttempts.AsNoTracking().ToArrayAsync());
        Assert.Equal(tail, attempt.JobId);
        await using var scope = f.App.Services.CreateAsyncScope();
        var capacity = Assert.Single(await scope.ServiceProvider.GetRequiredService<ArtyDbContext>()
            .ArtimationRunnerCapacityLeases.AsNoTracking().ToArrayAsync());
        Assert.Equal(tail, capacity.JobId); Assert.Equal(attempt.Id, capacity.AttemptId); Assert.Null(capacity.ReleasedAtUtc);
    }

    private static ArtimationRunnerClaimOperationEndpoints.ClaimRequest Body(ArtimationRunnerLeaseOperationSignedFixture f) =>
        new(Guid.NewGuid(), f.Body.ProtocolVersion, f.Body.ApplicationVersion, f.Body.BuildSha256);
    private static ArtimationRunnerLeaseOperationEndpoints.LeaseRequest Lease(ArtimationRunnerClaimControl value) =>
        new(value.LeaseToken, value.ProtocolVersion, value.ApplicationVersion, value.BuildSha256);
    private static async Task<HttpResponseMessage> PostAsync(ArtimationRunnerLeaseOperationSignedFixture f, object body, Guid? target = null, string? token = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/artimation/runner/targets/{target ?? f.Target:D}/claim") { Content = JsonContent.Create(body) };
        if (token != "") request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token ?? f.Authentication.Token());
        return await f.Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
    }
    private static bool HasStagedClaim(ArtimationRunnerLeaseOperationSignedFixture f, Guid requestId) => f.Tenants.Created.Any(db =>
    {
        try { return db.ChangeTracker.Entries<ArtimationJobAttempt>().Any(value => value.State == EntityState.Added && value.Entity.WorkloadClaimRequestId == requestId); }
        catch (ObjectDisposedException) { return false; }
    });
    private static bool ClaimScopeWasDisposed(ArtimationRunnerLeaseOperationSignedFixture f, Guid requestId, ref TenantDbContext? original)
    {
        if (original is null)
        {
            foreach (var candidate in f.Tenants.Created)
            {
                try { if (candidate.ChangeTracker.Entries<ArtimationJobAttempt>().Any(value => value.Entity.WorkloadClaimRequestId == requestId)) { original = candidate; break; } }
                catch (ObjectDisposedException) { }
            }
        }
        if (original is null) return false;
        try { _ = original.ChangeTracker.Entries().Count(); return false; }
        catch (ObjectDisposedException) { return true; }
    }
    private static async Task<Guid> QueueAdditionalAsync(ArtimationRunnerLeaseOperationSignedFixture f, string key, Action<ArtimationExecutionBinding>? configure = null)
    {
        await using var db = f.OpenTenant(); var original = await db.ArtimationExecutionBindings.AsNoTracking().FirstAsync();
        // Trusted sealed initial history remains the established signed fixture scope; no publication-chain claim.
        var binding = JsonSerializer.Deserialize<ArtimationExecutionBinding>(JsonSerializer.Serialize(original))!;
        binding.Id = Guid.NewGuid(); binding.ExecutionId = Guid.NewGuid(); binding.CorrelationId = Guid.NewGuid(); binding.AuthorizedAtUtc = DateTime.UtcNow;
        configure?.Invoke(binding); binding.BindingFingerprint = ArtimationExecutionBindingFingerprint.Compute(binding); db.Add(binding); await db.SaveChangesAsync(); db.ChangeTracker.Clear();
        if (configure is not null)
        {
            // Explicit trusted initial history for jobs this workload is not allowed to claim.
            // Do not pass a fabricated Actor context into the production job authorizer.
            var originalJob = await db.ArtimationJobs.AsNoTracking().SingleAsync(value => value.Id == f.JobId);
            var job = JsonSerializer.Deserialize<ArtimationJob>(JsonSerializer.Serialize(originalJob))!;
            job.Id = Guid.NewGuid(); job.ExecutionBindingId = binding.Id; job.ExecutionId = binding.ExecutionId;
            job.CorrelationId = binding.CorrelationId; job.BindingFingerprint = binding.BindingFingerprint;
            job.CloudEnvironment = binding.CloudEnvironment; job.IdempotencyKey = key; job.NextAttemptAtUtc = DateTime.UtcNow;
            job.CreatedAtUtc = DateTime.UtcNow; job.QueuedAtUtc = job.CreatedAtUtc; job.ConcurrencyToken = Guid.NewGuid();
            db.Attach(binding); job.ExecutionBinding = binding; db.Add(job); await db.SaveChangesAsync(); return job.Id;
        }
        await using var services = f.App.Services.CreateAsyncScope();
        return (await services.ServiceProvider.GetRequiredService<ArtimationJobTenantService>().CreateAsync(db, f.Target,
            new(binding.Id, key, 2, 5, 600, f.Actor))).Id;
    }
}