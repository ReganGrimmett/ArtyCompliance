using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Endpoints;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Security;
using Arty.Application.Artimation.Workflow;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Artimation;

[Collection(ArtimationRunnerSignedProgramCollection.Name)]
public sealed class ArtimationRunnerLeaseOperationTransportTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Signed_original_workload_starts_heartbeats_observes_work_and_completes_only_from_server_plan_then_replays(bool legacy)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(legacy: legacy);
        using (var start = await f.PostAsync("start")) Assert.Equal(HttpStatusCode.OK, start.StatusCode);
        var started = await f.SnapshotAsync();
        using (var replay = await f.PostAsync("start")) Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        Assert.Equal(started, await f.SnapshotAsync());
        using (var heartbeat = await f.PostAsync("heartbeat")) Assert.Equal(HttpStatusCode.OK, heartbeat.StatusCode);
        using var next = await f.PostAsync("invocations/next"); Assert.Equal(HttpStatusCode.OK, next.StatusCode);
        var admitted = Assert.Single((await next.Content.ReadFromJsonAsync<ArtimationWorkflowAdmissionResult>())!.Actions);
        Assert.Equal(f.Target, admitted.Request.TargetOrganizationId); Assert.Equal(f.Authentication.RunnerId, admitted.Request.RunnerInstanceId);
        using (var outcome = await f.PostAsync($"invocations/{admitted.Request.InvocationId:D}/outcome", f.Outcome(admitted)))
            Assert.Equal(HttpStatusCode.OK, outcome.StatusCode);
        await using (var before = f.OpenTenant()) Assert.Equal(ArtimationJobStates.Running, (await before.ArtimationJobs.AsNoTracking().SingleAsync()).State);
        using (var finish = await f.PostAsync("complete"))
        {
            Assert.Equal(HttpStatusCode.OK, finish.StatusCode);
            Assert.Equal(ArtimationJobStates.Succeeded, (await finish.Content.ReadFromJsonAsync<ArtimationJobState>())!.State);
            Assert.Equal("no-store", finish.Headers.CacheControl?.ToString());
        }
        var completed = await f.SnapshotAsync();
        using (var replay = await f.PostAsync("complete")) Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        Assert.Equal(completed, await f.SnapshotAsync());
        await using var tenant = f.OpenTenant(); var attempt = await tenant.ArtimationJobAttempts.AsNoTracking().SingleAsync();
        Assert.Equal(f.WorkloadBindingId, attempt.WorkloadBindingId); Assert.Equal(f.WorkloadFingerprint, attempt.WorkloadIdentityFingerprint);
        Assert.Single(await tenant.ArtimationJobTransitions.AsNoTracking().Where(value => value.ReasonCode == "dispatch.workflow_succeeded").ToArrayAsync());
        await using var scope = f.App.Services.CreateAsyncScope();
        var capacity = await scope.ServiceProvider.GetRequiredService<ArtyDbContext>().ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync();
        Assert.NotNull(capacity.ReleasedAtUtc); Assert.Equal(attempt.LeaseToken, capacity.LeaseToken);
        Assert.Equal(0, f.Authentication.MetadataRequests);
    }

    [Fact]
    public async Task Signed_provider_scope_preserves_distinct_actor_target_and_original_delegation()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(provider: true);
        var action = await f.StartAndAdmitAsync();
        Assert.NotEqual(f.Actor.ActorOrganizationId, f.Target);
        Assert.Equal(f.Actor.ActorOrganizationId, action.Request.ActorOrganizationId);
        Assert.Equal(f.Target, action.Request.TargetOrganizationId); Assert.Equal(f.RunnerId, action.Request.RunnerInstanceId);
        Assert.All(f.Tenants.RequestedTargets, value => Assert.Equal(f.Target, value));
    }
    [Fact]
    public async Task Revoked_provider_relationship_denies_before_target_database_open()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(provider: true);
        await using (var scope = f.App.Services.CreateAsyncScope())
        {
            var central = scope.ServiceProvider.GetRequiredService<ArtyDbContext>();
            var relationship = await central.OrganizationRelationships.SingleAsync(value => value.Id == f.RelationshipId);
            relationship.RevokedAtUtc = DateTime.UtcNow; relationship.IsActive = false; await central.SaveChangesAsync();
        }
        var before = await f.SnapshotAsync(); using var response = await f.PostAsync("start");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode); Assert.Empty(f.Tenants.RequestedTargets);
        Assert.Equal(before, await f.SnapshotAsync());
    }
    [Theory]
    [InlineData("disabled")]
    [InlineData("expired")]
    [InlineData("assessment")]
    [InlineData("other-target")]
    public async Task Original_provider_grant_must_remain_live_and_exact(string change)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(provider: true);
        await using (var scope = f.App.Services.CreateAsyncScope())
        {
            var central = scope.ServiceProvider.GetRequiredService<ArtyDbContext>();
            var grant = await central.ThirdPartyAccessGrants.SingleAsync(value => value.Id == f.GrantId);
            if (change == "disabled") grant.IsActive = false;
            else if (change == "expired") grant.ExpiresAtUtc = DateTime.UtcNow.AddSeconds(-1);
            else if (change == "assessment") grant.AssessmentId = Guid.NewGuid();
            else grant.TargetOrganizationId = Guid.NewGuid();
            await central.SaveChangesAsync();
        }
        var before = await f.SnapshotAsync(); using var response = await f.PostAsync("start");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
        Assert.All(f.Tenants.RequestedTargets, value => Assert.Equal(f.Target, value));
    }
    [Fact]
    public async Task Identifier_only_completion_cannot_succeed_without_observed_workflow_history()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync();
        using (var start = await f.PostAsync("start")) Assert.Equal(HttpStatusCode.OK, start.StatusCode);
        var before = await f.SnapshotAsync(); using var response = await f.PostAsync("complete");
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
    }
    [Fact]
    public async Task Running_invocation_denies_job_success_without_rewriting_history()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); await f.StartAndAdmitAsync();
        var before = await f.SnapshotAsync(); using var response = await f.PostAsync("complete");
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
    }
    [Fact]
    public async Task Foreign_target_selector_is_rejected_before_canonical_tenant_open()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); var before = await f.SnapshotAsync();
        using var response = await f.PostAsync("start", target: Guid.NewGuid()); Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(f.Tenants.RequestedTargets); Assert.Equal(before, await f.SnapshotAsync());
    }
    [Fact]
    public async Task Legacy_unpinned_attempt_is_historical_but_transport_denied()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(legacyClaim: true);
        var before = await f.SnapshotAsync(); using var response = await f.PostAsync("start");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
    }
    [Fact]
    public async Task Disabled_original_binding_cannot_renew_or_obtain_work()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); await f.StartAndAdmitAsync();
        await f.DisableWorkloadAsync(); var before = await f.SnapshotAsync();
        foreach (var path in new[] { "heartbeat", "invocations/next", "complete" })
        { using var response = await f.PostAsync(path); Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode); }
        Assert.Equal(before, await f.SnapshotAsync());
    }
    [Fact]
    public async Task Binding_revocation_during_canonical_target_await_is_rechecked_before_running_commit()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); var before = await f.SnapshotAsync();
        f.Tenants.BeforeOpen = () => f.DisableWorkloadAsync();
        using var response = await f.PostAsync("start"); Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(before, await f.SnapshotAsync());
    }
    [Fact]
    public async Task Temporary_canonical_target_authority_outage_returns_sanitized_503_without_tenant_mutation()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); var before = await f.SnapshotAsync();
        f.Tenants.BeforeOpen = () => throw new ArtimationConnectionAuthorityUnavailableException();
        using var response = await f.PostAsync("start"); Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal(before, await f.SnapshotAsync());
        Assert.DoesNotContain(f.Authentication.Token(), await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }
    [Fact]
    public async Task Same_registration_same_principal_reenrollment_does_not_inherit_old_attempt()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); await f.DisableWorkloadAsync();
        await using (var scope = f.App.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ArtyDbContext>();
            var original = await db.ArtimationRunnerWorkloadBindings.AsNoTracking().SingleAsync();
            db.ArtimationRunnerWorkloadBindings.Add(new ArtimationRunnerWorkloadBinding
            { RunnerRegistrationId = original.RunnerRegistrationId, OrganizationIdentityProviderId = original.OrganizationIdentityProviderId,
                AuthorityProfileKey = original.AuthorityProfileKey, Issuer = original.Issuer, TenantId = original.TenantId,
                ServicePrincipalObjectId = original.ServicePrincipalObjectId, ApplicationId = original.ApplicationId });
            await db.SaveChangesAsync();
        }
        var before = await f.SnapshotAsync(); using var response = await f.PostAsync("start");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
    }
    [Fact]
    public async Task Prior_arbitrary_trusted_dispatch_success_is_not_authenticated_workflow_replay_proof()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync();
        using (var start = await f.PostAsync("start")) Assert.Equal(HttpStatusCode.OK, start.StatusCode);
        await using (var scope = f.App.Services.CreateAsyncScope())
        await using (var tenant = f.OpenTenant())
            await scope.ServiceProvider.GetRequiredService<ArtimationDispatcherTenantService>().CompleteAsync(tenant,
                f.JobId, f.AttemptId, f.Authentication.RunnerId, f.Body.LeaseToken, new(true, false, "dispatch.workflow_succeeded", "dispatch.workflow_succeeded"));
        await using (var verify = f.OpenTenant())
        {
            var attempt = await verify.ArtimationJobAttempts.AsNoTracking().SingleAsync();
            Assert.Equal(f.WorkloadBindingId, attempt.WorkloadBindingId);
            Assert.Equal("dispatch.workflow_succeeded", attempt.FailureCode);
            var transition = Assert.Single(await verify.ArtimationJobTransitions.AsNoTracking().Where(value => value.ToState == ArtimationJobStates.Succeeded).ToArrayAsync());
            Assert.Equal("dispatch.succeeded", transition.ReasonCode);
            Assert.Empty(await verify.ArtimationJobTransitions.AsNoTracking().Where(value => value.ReasonCode == "dispatch.workflow_succeeded").ToArrayAsync());
        }
        var before = await f.SnapshotAsync(); using var response = await f.PostAsync("complete");
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
    }
    [Fact]
    public async Task Sensitive_outcome_is_rejected_and_never_echoed_or_persisted()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); var action = await f.StartAndAdmitAsync();
        var before = await f.SnapshotAsync(); using var response = await f.PostAsync($"invocations/{action.Request.InvocationId:D}/outcome",
            f.Outcome(action, outputs: "{\"result\":{\"password\":\"private-synthetic-sentinel\"}}"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
        Assert.DoesNotContain("private-synthetic-sentinel", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }
    [Fact]
    public async Task Journal_output_limit_is_enforced_through_real_program_before_outcome_write()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); var action = await f.StartAndAdmitAsync();
        var before = await f.SnapshotAsync(); using var response = await f.PostAsync($"invocations/{action.Request.InvocationId:D}/outcome",
            f.Outcome(action, outputs: "{\"result\":{\"value\":\"" + new string('x', 65536) + "\"}}"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
    }
    [Fact]
    public async Task Transport_body_limit_bounds_chunked_input_before_json_binding_and_tenant_open()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); var before = await f.SnapshotAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, f.Route("complete"))
        { Content = new UnknownLengthJson(new string(' ', 131073)) };
        request.Content!.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", f.Authentication.Token());
        using var response = await f.Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode); Assert.Empty(f.Tenants.RequestedTargets);
        Assert.Equal(before, await f.SnapshotAsync());
    }
    [Fact]
    public async Task Source_revocation_before_start_denies_running_transition()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); await f.RevokeSourceAsync();
        var before = await f.SnapshotAsync(); using var response = await f.PostAsync("start");
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
    }
    [Fact]
    public async Task Observed_failure_settlement_survives_source_revocation_without_admitting_more_work()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); var action = await f.StartAndAdmitAsync();
        await f.RevokeSourceAsync(); using var response = await f.PostAsync($"invocations/{action.Request.InvocationId:D}/outcome", f.Outcome(action, false));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var receipt = await response.Content.ReadFromJsonAsync<ArtimationWorkflowCompletionResult>(); Assert.NotNull(receipt);
        Assert.Equal(ArtimationInvocationStates.Failed, receipt.Receipt.State); Assert.Equal(ArtimationScheduleStates.Failed, receipt.Decision.State);
        await using var db = f.OpenTenant(); Assert.Equal(ArtimationJobStates.Running, (await db.ArtimationJobs.AsNoTracking().SingleAsync()).State);
        Assert.Equal(2, await db.ArtimationInvocationEvents.CountAsync());
        using var denied = await f.PostAsync("invocations/next"); Assert.Equal(HttpStatusCode.Conflict, denied.StatusCode);
    }
    [Fact]
    public async Task Source_revocation_denies_successful_observation_without_outcome_or_event_write()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); var action = await f.StartAndAdmitAsync();
        await f.RevokeSourceAsync(); var before = await f.SnapshotAsync();
        using var response = await f.PostAsync($"invocations/{action.Request.InvocationId:D}/outcome", f.Outcome(action));
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
    }
    [Fact]
    public async Task Exact_invocation_retry_replays_original_outcome_but_altered_outcome_conflicts()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); var action = await f.StartAndAdmitAsync();
        using (var first = await f.PostAsync($"invocations/{action.Request.InvocationId:D}/outcome", f.Outcome(action))) Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var before = await f.SnapshotAsync();
        using (var replay = await f.PostAsync($"invocations/{action.Request.InvocationId:D}/outcome", f.Outcome(action))) Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        Assert.Equal(before, await f.SnapshotAsync());
        using var altered = await f.PostAsync($"invocations/{action.Request.InvocationId:D}/outcome", f.Outcome(action, outputs: "{\"result\":{\"os\":\"changed\"}}"));
        Assert.Equal(HttpStatusCode.Conflict, altered.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
    }
    [Fact]
    public async Task Supported_human_cancellation_settles_after_source_revocation_and_releases_original_capacity()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); await f.StartAndAdmitAsync();
        await using (var scope = f.App.Services.CreateAsyncScope())
        await using (var tenant = f.OpenTenant())
        {
            var job = await tenant.ArtimationJobs.AsNoTracking().SingleAsync();
            await scope.ServiceProvider.GetRequiredService<ArtimationJobTenantService>().CancelAsync(tenant, f.Target, new(f.JobId, job.ConcurrencyToken, f.Actor));
        }
        await f.RevokeSourceAsync(); using var response = await f.PostAsync("complete"); Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(ArtimationJobStates.Cancelled, (await response.Content.ReadFromJsonAsync<ArtimationJobState>())!.State);
        await using var verify = f.App.Services.CreateAsyncScope();
        var capacity = await verify.ServiceProvider.GetRequiredService<ArtyDbContext>().ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync();
        Assert.NotNull(capacity.ReleasedAtUtc); Assert.Equal(f.Body.LeaseToken, capacity.LeaseToken);
    }
    [Fact]
    public async Task Lost_original_actor_membership_denies_new_execution_without_changing_target_history()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync();
        await using (var scope = f.App.Services.CreateAsyncScope())
        {
            var central = scope.ServiceProvider.GetRequiredService<ArtyDbContext>();
            central.OrganizationMemberships.Remove(await central.OrganizationMemberships.SingleAsync()); await central.SaveChangesAsync();
        }
        var before = await f.SnapshotAsync(); using var response = await f.PostAsync("start");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
    }
    [Fact]
    public async Task Late_approved_build_change_is_checked_inside_source_fence_before_invocation_success_mutation()
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); var action = await f.StartAndAdmitAsync();
        var before = await f.SnapshotAsync();
        await using var services = f.App.Services.CreateAsyncScope();
        var request = new DefaultHttpContext(); ArtimationRunnerPrincipalValidator.BindRequest(request,
            new(ArtimationRunnerSignedAuthenticationFactory.Profile, f.Authentication.Issuer, f.Authentication.Tenant,
                f.Authentication.ObjectId, f.Authentication.ApplicationId));
        await using var operation = await services.ServiceProvider.GetRequiredService<ArtimationRunnerLeaseOperationAuthority>().OpenAsync(request,
            f.Target, f.JobId, f.AttemptId, new(f.Body.LeaseToken, f.Body.ProtocolVersion, f.Body.ApplicationVersion, f.Body.BuildSha256), true, CancellationToken.None);
        var journal = services.ServiceProvider.GetRequiredService<ArtimationInvocationJournalTenantService>();
        await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => journal.CompleteForWorkloadAsync(operation.Db, f.Target, operation.Lease,
            new(action.Request.InvocationId, action.Request.InvocationConcurrencyToken, true, "{\"result\":{\"os\":\"synthetic\"}}"), async ct =>
            {
                await using var writer = f.App.Services.CreateAsyncScope(); var registry = writer.ServiceProvider.GetRequiredService<ArtimationRunnerRegistryService>();
                var row = await registry.GetAsync(f.Authentication.RunnerId, ct); Assert.NotNull(row);
                await registry.RegisterOrUpdateAsync(new(row!.RunnerInstanceId, row.RunnerType, row.ScopeType, row.ScopeOrganizationId,
                    row.AllowedCloudEnvironments, row.ApplicationVersion, new string('b', 64), row.ProtocolVersion, row.MaxConcurrentJobs), row.ConcurrencyToken, ct);
                await operation.RequireCurrentAsync(true, true, ct);
            }));
        Assert.False(operation.Db.ChangeTracker.HasChanges()); Assert.Equal(before, await f.SnapshotAsync());
    }

    [Theory]
    [InlineData("protocol")]
    [InlineData("application")]
    [InlineData("build")]
    [InlineData("empty-lease")]
    [InlineData("other-lease")]
    public async Task Lease_protocol_and_original_approved_build_tuple_is_exact(string mutation)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); var before = await f.SnapshotAsync();
        var body = mutation switch
        { "protocol" => f.Body with { ProtocolVersion = 2 }, "application" => f.Body with { ApplicationVersion = "unapproved" },
            "build" => f.Body with { BuildSha256 = new string('b', 64) }, "empty-lease" => f.Body with { LeaseToken = Guid.Empty },
            _ => f.Body with { LeaseToken = Guid.NewGuid() } };
        using var response = await f.PostAsync("start", body); Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(before, await f.SnapshotAsync());
    }
    [Theory]
    [InlineData("start")]
    [InlineData("heartbeat")]
    [InlineData("invocations/next")]
    [InlineData("invocations/00000000-0000-0000-0000-000000000001/outcome")]
    [InlineData("complete")]
    public async Task Actual_human_security_context_token_cannot_enter_any_workload_lease_route(string suffix)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); var before = await f.SnapshotAsync();
        using var response = await f.PostAsync(suffix, token: f.HumanToken); Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(f.Tenants.RequestedTargets); Assert.Equal(before, await f.SnapshotAsync());
    }
    [Theory]
    [InlineData("start")]
    [InlineData("heartbeat")]
    [InlineData("invocations/next")]
    [InlineData("invocations/00000000-0000-0000-0000-000000000001/outcome")]
    [InlineData("complete")]
    public async Task Missing_workload_token_fails_before_operation_body_or_tenant_lookup(string suffix)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); var before = await f.SnapshotAsync();
        using var response = await f.Client.PostAsJsonAsync(f.Route(suffix), f.Body); Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(f.Tenants.RequestedTargets); Assert.Equal(before, await f.SnapshotAsync());
    }
    [Theory]
    [InlineData("RunnerInstanceId")]
    [InlineData("ActorOrganizationId")]
    [InlineData("TargetOrganizationId")]
    [InlineData("WorkloadBindingId")]
    [InlineData("WorkloadIdentityFingerprint")]
    [InlineData("OwnerOrganizationId")]
    [InlineData("ConnectionId")]
    [InlineData("ConnectionVersionId")]
    [InlineData("ConnectionFingerprint")]
    [InlineData("NodeId")]
    [InlineData("FramePath")]
    [InlineData("Succeeded")]
    [InlineData("Retryable")]
    [InlineData("FailureCode")]
    [InlineData("ExecutablePlanJson")]
    [InlineData("EvidenceAccepted")]
    public async Task Identifier_only_completion_dto_rejects_untrusted_authority_and_success_fields_through_real_program(string field)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); var before = await f.SnapshotAsync();
        var json = JsonSerializer.Serialize(f.Body); json = json[..^1] + ",\"" + field + "\":\"untrusted-sentinel\"}";
        using var request = new HttpRequestMessage(HttpMethod.Post, f.Route("complete")) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", f.Authentication.Token());
        using var response = await f.Client.SendAsync(request); Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(f.Tenants.RequestedTargets); Assert.Equal(before, await f.SnapshotAsync());
        Assert.DoesNotContain("untrusted-sentinel", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }
    [Theory]
    [InlineData("RunnerInstanceId")]
    [InlineData("ActorOrganizationId")]
    [InlineData("TargetOrganizationId")]
    [InlineData("WorkloadBindingId")]
    [InlineData("OwnerOrganizationId")]
    [InlineData("ConnectionId")]
    [InlineData("NodeId")]
    [InlineData("FramePath")]
    [InlineData("DownloadCapture")]
    [InlineData("EvidenceAccepted")]
    public async Task Invocation_observation_dto_has_no_authority_source_or_evidence_override(string field)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); var action = await f.StartAndAdmitAsync(); var before = await f.SnapshotAsync();
        var json = JsonSerializer.Serialize(f.Outcome(action)); json = json[..^1] + ",\"" + field + "\":\"untrusted-sentinel\"}";
        using var request = new HttpRequestMessage(HttpMethod.Post, f.Route($"invocations/{action.Request.InvocationId:D}/outcome"))
        { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", f.Authentication.Token());
        using var response = await f.Client.SendAsync(request); Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(before, await f.SnapshotAsync());
    }
    [Theory]
    [InlineData("job")]
    [InlineData("attempt")]
    public async Task Signed_workload_cannot_use_another_job_or_attempt_identifier(string changed)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(); var before = await f.SnapshotAsync();
        using var response = await f.PostAsync("start", job: changed == "job" ? Guid.NewGuid() : null,
            attempt: changed == "attempt" ? Guid.NewGuid() : null);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
        Assert.All(f.Tenants.RequestedTargets, value => Assert.Equal(f.Target, value));
    }
    [Theory]
    [InlineData(false, Arty.Application.Security.ArtyPermissions.Artimation.Collection.Collect)]
    [InlineData(false, Arty.Application.Security.ArtyPermissions.Artimation.Automation.View)]
    [InlineData(false, Arty.Application.Security.ArtyPermissions.Artimation.Connection.View)]
    [InlineData(false, Arty.Application.Security.ArtyPermissions.Artifact.View)]
    [InlineData(true, Arty.Application.Security.ArtyPermissions.Artimation.Collection.Collect)]
    [InlineData(true, Arty.Application.Security.ArtyPermissions.Artimation.Automation.View)]
    [InlineData(true, Arty.Application.Security.ArtyPermissions.Artimation.Connection.View)]
    [InlineData(true, Arty.Application.Security.ArtyPermissions.Artifact.View)]
    public async Task Original_direct_or_provider_role_capability_revocation_denies_fresh_work(bool provider, string permission)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(provider: provider);
        await using (var services = f.App.Services.CreateAsyncScope())
        {
            var db = services.ServiceProvider.GetRequiredService<ArtyDbContext>();
            var row = await db.RolePermissions.Include(value => value.Permission).SingleAsync(value => value.Permission.Name == permission);
            db.RolePermissions.Remove(row); await db.SaveChangesAsync();
        }
        var before = await f.SnapshotAsync(); using var response = await f.PostAsync("start");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode); Assert.Equal(before, await f.SnapshotAsync());
    }
    private sealed class UnknownLengthJson(string body) : HttpContent
    {
        private readonly byte[] _bytes = Encoding.UTF8.GetBytes(body);
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => stream.WriteAsync(_bytes).AsTask();
        protected override bool TryComputeLength(out long length) { length = 0; return false; }
    }
}