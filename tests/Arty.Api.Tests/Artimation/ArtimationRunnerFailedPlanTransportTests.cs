using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Artimation;

[Collection(ArtimationRunnerSignedProgramCollection.Name)]
public sealed class ArtimationRunnerFailedPlanTransportTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Signed_server_observed_failure_settles_terminal_without_auto_retry_after_source_retirement_and_exactly_replays(bool legacy)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(legacy: legacy);
        await ObserveFailedAsync(f);
        var before = await f.SnapshotAsync();
        await RetireAuthorityAsync(f);
        using var finished = await f.PostAsync("complete");
        Assert.Equal(HttpStatusCode.OK, finished.StatusCode);
        var result = (await finished.Content.ReadFromJsonAsync<ArtimationJobState>())!;
        Assert.Equal(ArtimationJobStates.Failed, result.State);
        Assert.NotEqual(before, await f.SnapshotAsync());
        var history = await f.SnapshotAsync();
        using var replay = await f.PostAsync("complete");
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        Assert.Equal(result, await replay.Content.ReadFromJsonAsync<ArtimationJobState>());
        Assert.Equal(history, await f.SnapshotAsync());
        await using var tenant = f.OpenTenant();
        var attempt = Assert.Single(await tenant.ArtimationJobAttempts.AsNoTracking().ToArrayAsync());
        Assert.Equal(ArtimationAttemptStates.Failed, attempt.State); Assert.False(attempt.Retryable);
        Assert.Equal(f.WorkloadBindingId, attempt.WorkloadBindingId); Assert.Equal(f.WorkloadFingerprint, attempt.WorkloadIdentityFingerprint);
        Assert.Equal("workflow.plan.failed", attempt.FailureCode);
        Assert.Single(await tenant.ArtimationJobTransitions.AsNoTracking().Where(v => v.ReasonCode == "dispatch.workflow_failed").ToArrayAsync());
        Assert.Empty(await tenant.ArtimationHumanReviewRequests.AsNoTracking().ToArrayAsync());
        await AssertCapacityAsync(f, released: true);
        Assert.Equal("no-store", finished.Headers.CacheControl?.ToString());
        Assert.Equal(0, f.Secrets.CredentialCalls); Assert.Equal(0, f.Authentication.MetadataRequests);
        // These signed fixtures are verified legacy initial binding histories without admission receipts.
        // Real-PG cases exercise current Manual and child Rerun receipts independently.
        Assert.Empty(await tenant.ArtimationRunAdmissions.AsNoTracking().ToArrayAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Trusted_failure_completion_cannot_fabricate_private_server_failure_replay_even_with_matching_reason_text(bool legacy)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(legacy: legacy);
        await ObserveFailedAsync(f);
        await using (var services = f.App.Services.CreateAsyncScope())
        await using (var tenant = f.OpenTenant())
            await services.ServiceProvider.GetRequiredService<ArtimationDispatcherTenantService>().CompleteAsync(tenant,
                f.JobId, f.AttemptId, f.RunnerId, f.Body.LeaseToken,
                new(false, false, "dispatch.workflow_failed", "dispatch.workflow_failed"));
        await using (var verify = f.OpenTenant())
        {
            Assert.Empty(await verify.ArtimationJobTransitions.Where(v => v.ReasonCode == "dispatch.workflow_failed").ToArrayAsync());
            Assert.Single(await verify.ArtimationJobTransitions.Where(v => v.ReasonCode == "dispatch.failed").ToArrayAsync());
        }
        var before = await f.SnapshotAsync();
        using var response = await f.PostAsync("complete");
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
    }

    [Theory]
    [InlineData("permission")]
    [InlineData("grant")]
    [InlineData("user")]
    public async Task Observed_failure_cleanup_does_not_bypass_current_original_actor_authority(string change)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(provider: true);
        await ObserveFailedAsync(f); await RetireAuthorityAsync(f); await RevokeActorAsync(f, change);
        var before = await f.SnapshotAsync(); using var response = await f.PostAsync("complete");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
        await AssertCapacityAsync(f, released: false);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Disabled_original_workload_or_IdP_cannot_settle_observed_failure(bool idp)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); await ObserveFailedAsync(f);
        if (!idp) await f.DisableWorkloadAsync();
        else
        {
            await using var services = f.App.Services.CreateAsyncScope();
            var central = services.ServiceProvider.GetRequiredService<ArtyDbContext>();
            var id = (await central.ArtimationRunnerWorkloadBindings.AsNoTracking().SingleAsync()).OrganizationIdentityProviderId;
            (await central.OrganizationIdentityProviders.SingleAsync(v => v.Id == id)).IsEnabled = false; await central.SaveChangesAsync();
        }
        var before = await f.SnapshotAsync(); using var response = await f.PostAsync("complete");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
        await AssertCapacityAsync(f, released: false);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Running_invocation_or_unsettled_review_is_not_a_terminal_failure_proof(bool review)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(review: review);
        var action = await f.StartAndAdmitAsync();
        if (review) await f.PersistFailedObservationWithoutReviewAsync(action);
        var before = await f.SnapshotAsync(); using var response = await f.PostAsync("complete");
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
        await AssertCapacityAsync(f, released: false);
    }

    [Fact]
    public async Task Retired_source_does_not_authorize_success_or_action_delivery_through_historical_failure_reader()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); var action = await f.StartAndAdmitAsync();
        using (var outcome = await f.PostAsync($"invocations/{action.Request.InvocationId:D}/outcome", f.Outcome(action)))
            Assert.Equal(HttpStatusCode.OK, outcome.StatusCode);
        await RetireAuthorityAsync(f); var before = await f.SnapshotAsync();
        using var response = await f.PostAsync("complete"); Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(before, await f.SnapshotAsync()); await AssertCapacityAsync(f, released: false);
        using var next = await f.PostAsync("invocations/next"); Assert.Equal(HttpStatusCode.Conflict, next.StatusCode);
        Assert.Equal(before, await f.SnapshotAsync());
    }

    [Fact]
    public async Task Supported_human_cancellation_takes_precedence_over_observed_failure_after_source_retirement()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); await ObserveFailedAsync(f);
        await using (var services = f.App.Services.CreateAsyncScope())
        await using (var tenant = f.OpenTenant())
        {
            var job = await tenant.ArtimationJobs.AsNoTracking().SingleAsync();
            await services.ServiceProvider.GetRequiredService<ArtimationJobTenantService>().CancelAsync(tenant, f.Target,
                new(job.Id, job.ConcurrencyToken, f.Actor));
        }
        await RetireAuthorityAsync(f);
        using var response = await f.PostAsync("complete"); Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(ArtimationJobStates.Cancelled, (await response.Content.ReadFromJsonAsync<ArtimationJobState>())!.State);
        await using var read = f.OpenTenant();
        Assert.Empty(await read.ArtimationJobTransitions.Where(v => v.ReasonCode == "dispatch.workflow_failed").ToArrayAsync());
        Assert.Equal(ArtimationInvocationStates.Failed, (await read.ArtimationActionInvocations.AsNoTracking().SingleAsync()).State);
        await AssertCapacityAsync(f, released: true);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Foreign_target_or_wrong_original_lease_cannot_replay_proven_failure(bool foreignTarget)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); await ObserveFailedAsync(f);
        using (var finish = await f.PostAsync("complete")) Assert.Equal(HttpStatusCode.OK, finish.StatusCode);
        var before = await f.SnapshotAsync();
        using var response = foreignTarget
            ? await f.PostAsync("complete", target: Guid.NewGuid())
            : await f.PostAsync("complete", f.Body with { LeaseToken = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
    }

    [Theory]
    [InlineData("Succeeded", "true")]
    [InlineData("Retryable", "true")]
    [InlineData("FailureCode", "\"dispatch.workflow_failed\"")]
    public async Task Identifier_only_completion_rejects_caller_failure_or_retry_authority(string field, string value)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); await ObserveFailedAsync(f);
        var values = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(JsonSerializer.Serialize(f.Body))!;
        values[field] = JsonSerializer.Deserialize<JsonElement>(value);
        var before = await f.SnapshotAsync(); using var response = await f.PostAsync("complete", values);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
        await AssertCapacityAsync(f, released: false);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Late_current_actor_or_workload_denial_before_failure_Save_persists_no_terminal_transition_or_release(bool workload)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(provider: true);
        await ObserveFailedAsync(f); var before = await f.SnapshotAsync();
        f.ControlPlanes.Arm(() => HasStagedFailure(f),
            () => workload ? f.DisableWorkloadAsync() : RevokeActorAsync(f, "grant"));
        using var response = await f.PostAsync("complete");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode); Assert.Equal(1, f.ControlPlanes.HookCalls);
        Assert.Equal(before, await f.SnapshotAsync()); await AssertCapacityAsync(f, released: false);
    }

    private static async Task ObserveFailedAsync(ArtimationRunnerLeaseOperationSignedFixture f)
    {
        var action = await f.StartAndAdmitAsync();
        using var outcome = await f.PostAsync($"invocations/{action.Request.InvocationId:D}/outcome", f.Outcome(action, false));
        Assert.Equal(HttpStatusCode.OK, outcome.StatusCode);
        await using var read = f.OpenTenant();
        Assert.Equal(ArtimationInvocationStates.Failed, (await read.ArtimationActionInvocations.AsNoTracking().SingleAsync()).State);
        Assert.Equal(ArtimationJobStates.Running, (await read.ArtimationJobs.AsNoTracking().SingleAsync()).State);
    }
    private static async Task RetireAuthorityAsync(ArtimationRunnerLeaseOperationSignedFixture f)
    {
        if (f.SourceId != Guid.Empty) await f.RevokeSourceAsync();
        await using var read = f.OpenTenant();
        var connectionId = await read.ArtimationJobs.AsNoTracking().Where(v => v.Id == f.JobId)
            .Select(v => v.ExecutionBinding.ConnectionId).SingleAsync();
        (await read.ArtimationConnections.SingleAsync(v => v.Id == connectionId && v.TargetOrganizationId == f.Target)).Status = ArtimationConnectionStatuses.Disabled;
        await read.SaveChangesAsync();
    }
    private static bool HasStagedFailure(ArtimationRunnerLeaseOperationSignedFixture f) => f.Tenants.Created.Any(db =>
    {
        try { return db.ChangeTracker.Entries<ArtimationJobAttempt>().Any(v => v.State == EntityState.Modified &&
            v.Entity.Id == f.AttemptId && v.Entity.State == ArtimationAttemptStates.Failed); }
        catch (ObjectDisposedException) { return false; }
    });
    private static async Task RevokeActorAsync(ArtimationRunnerLeaseOperationSignedFixture f, string change)
    {
        await using var services = f.App.Services.CreateAsyncScope(); var central = services.ServiceProvider.GetRequiredService<ArtyDbContext>();
        if (change == "grant") (await central.ThirdPartyAccessGrants.SingleAsync(v => v.Id == f.GrantId)).IsActive = false;
        else if (change == "user") (await central.Users.SingleAsync(v => v.Id == f.Actor.UserId!.Value.ToString())).IsActive = false;
        else
        {
            var member = await central.OrganizationMemberships.AsNoTracking().SingleAsync(v => v.OrganizationId == f.Actor.ActorOrganizationId &&
                v.UserId == f.Actor.UserId!.Value.ToString());
            var permission = await central.Permissions.SingleAsync(v => v.Name == ArtyPermissions.Artimation.Collection.Collect);
            var grants = await central.RolePermissions.Where(v => v.PermissionId == permission.Id &&
                (v.RoleId == member.RoleId || v.RoleId == (central.ThirdPartyAccessGrants.Where(g => g.Id == f.GrantId).Select(g => g.RoleId).FirstOrDefault()))).ToArrayAsync();
            central.RolePermissions.RemoveRange(grants);
        }
        await central.SaveChangesAsync();
    }
    private static async Task AssertCapacityAsync(ArtimationRunnerLeaseOperationSignedFixture f, bool released)
    {
        await using var services = f.App.Services.CreateAsyncScope();
        var capacity = await services.ServiceProvider.GetRequiredService<ArtyDbContext>().ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync();
        Assert.Equal(f.AttemptId, capacity.AttemptId); Assert.Equal(f.JobId, capacity.JobId); Assert.Equal(f.Body.LeaseToken, capacity.LeaseToken);
        Assert.Equal(f.RunnerId, capacity.RunnerInstanceId); Assert.Equal(f.Target, capacity.TargetOrganizationId);
        Assert.Equal(released, capacity.ReleasedAtUtc.HasValue);
    }
}