using System.Net;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Artimation;

[Collection(ArtimationRunnerSignedProgramCollection.Name)]
public sealed class ArtimationRunnerLeaseOperationLateAuthorityTests
{
    [Theory]
    [InlineData("actor-permission")]
    [InlineData("actor-grant")]
    [InlineData("workload-binding")]
    [InlineData("workload-idp")]
    public async Task Late_original_actor_or_workload_revocation_denies_staged_review_without_history_or_capacity_settlement(string change)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(provider: true, review: true);
        var action = await f.StartAndAdmitAsync();
        await f.PersistFailedObservationWithoutReviewAsync(action);
        Assert.NotEqual(f.Actor.ActorOrganizationId, f.Target);
        await using (var before = f.OpenTenant())
        {
            Assert.Equal(ArtimationJobStates.Running, (await before.ArtimationJobs.AsNoTracking().SingleAsync()).State);
            Assert.Equal(ArtimationAttemptStates.Running, (await before.ArtimationJobAttempts.AsNoTracking().SingleAsync()).State);
            Assert.Empty(await before.ArtimationHumanReviewRequests.AsNoTracking().ToArrayAsync());
        }
        var original = await SnapshotAsync(f);
        // The hook fires only once the real target review is staged, during its final
        // fresh authority await; an ordinary preflight denial cannot satisfy this test.
        f.ControlPlanes.Arm(() => f.Tenants.HasStagedReview, () => RevokeAsync(f, change));
        using var response = await f.PostAsync("invocations/next");
        await AssertDeniedAsync(response);
        Assert.Equal(1, f.ControlPlanes.HookCalls);
        Assert.Equal(original, await SnapshotAsync(f));
        await using var tenant = f.OpenTenant();
        Assert.Empty(await tenant.ArtimationHumanReviewRequests.AsNoTracking().ToArrayAsync());
        Assert.Empty(await tenant.ArtimationHumanReviewDecisions.AsNoTracking().ToArrayAsync());
        Assert.Equal(ArtimationJobStates.Running, (await tenant.ArtimationJobs.AsNoTracking().SingleAsync()).State);
        Assert.Equal(ArtimationAttemptStates.Running, (await tenant.ArtimationJobAttempts.AsNoTracking().SingleAsync()).State);
        await AssertOriginalCapacityAsync(f);
        Assert.Equal(0, f.Authentication.MetadataRequests);
    }

    [Theory]
    [InlineData("actor-permission")]
    [InlineData("workload-binding")]
    public async Task Late_original_authority_denial_preserves_supported_cancellation_request_without_terminal_transition_or_capacity_release(string change)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(provider: true);
        await f.StartAndAdmitAsync();
        await using (var services = f.App.Services.CreateAsyncScope())
        await using (var tenant = f.OpenTenant())
        {
            var job = await tenant.ArtimationJobs.AsNoTracking().SingleAsync();
            await services.ServiceProvider.GetRequiredService<ArtimationJobTenantService>().CancelAsync(tenant, f.Target,
                new(f.JobId, job.ConcurrencyToken, f.Actor));
        }
        // Source retirement does not invalidate cancellation cleanup, but the current
        // original workload/Actor still must authorize the transport's tenant mutation.
        await f.RevokeSourceAsync();
        var original = await SnapshotAsync(f);
        f.ControlPlanes.Arm(() => HasStagedCancellation(f), () => RevokeAsync(f, change));
        using var response = await f.PostAsync("complete");
        await AssertDeniedAsync(response);
        Assert.Equal(1, f.ControlPlanes.HookCalls);
        Assert.Equal(original, await SnapshotAsync(f));
        await using var read = f.OpenTenant();
        var persistedJob = await read.ArtimationJobs.AsNoTracking().SingleAsync();
        var persistedAttempt = await read.ArtimationJobAttempts.AsNoTracking().SingleAsync();
        Assert.NotNull(persistedJob.CancellationRequestedAtUtc);
        Assert.Equal(ArtimationJobStates.Running, persistedJob.State);
        Assert.Equal(ArtimationAttemptStates.Running, persistedAttempt.State);
        Assert.Null(persistedJob.CompletedAtUtc); Assert.Null(persistedAttempt.CompletedAtUtc);
        await AssertOriginalCapacityAsync(f);
    }

    private static bool HasStagedCancellation(ArtimationRunnerLeaseOperationSignedFixture f) => f.Tenants.Created.Any(db =>
    {
        try
        {
            return db.ChangeTracker.Entries<ArtimationJobAttempt>().Any(entry => entry.State == EntityState.Modified &&
                entry.Entity.Id == f.AttemptId && entry.Entity.State == ArtimationAttemptStates.Cancelled);
        }
        catch (ObjectDisposedException) { return false; }
    });

    private static async Task RevokeAsync(ArtimationRunnerLeaseOperationSignedFixture f, string change)
    {
        if (change == "workload-binding") { await f.DisableWorkloadAsync(); return; }
        await using var services = f.App.Services.CreateAsyncScope();
        var central = services.ServiceProvider.GetRequiredService<ArtyDbContext>();
        if (change == "actor-permission")
        {
            var membership = await central.OrganizationMemberships.AsNoTracking().SingleAsync(value =>
                value.OrganizationId == f.Actor.ActorOrganizationId && value.UserId == f.Actor.UserId!.Value.ToString());
            var permissionId = await central.Permissions.AsNoTracking().Where(value =>
                value.Name == ArtyPermissions.Artimation.Collection.Collect).Select(value => value.Id).SingleAsync();
            central.RolePermissions.Remove(await central.RolePermissions.SingleAsync(value =>
                value.RoleId == membership.RoleId && value.PermissionId == permissionId));
        }
        else if (change == "actor-grant")
        {
            Assert.NotNull(f.GrantId);
            (await central.ThirdPartyAccessGrants.SingleAsync(value => value.Id == f.GrantId)).IsActive = false;
        }
        else if (change == "workload-idp")
        {
            var idpId = await central.ArtimationRunnerWorkloadBindings.AsNoTracking().Where(value => value.Id == f.WorkloadBindingId)
                .Select(value => value.OrganizationIdentityProviderId).SingleAsync();
            Assert.NotNull(idpId);
            (await central.OrganizationIdentityProviders.SingleAsync(value => value.Id == idpId)).IsEnabled = false;
        }
        else throw new InvalidOperationException("Unknown bounded synthetic revocation.");
        await central.SaveChangesAsync();
    }

    private static async Task<string> SnapshotAsync(ArtimationRunnerLeaseOperationSignedFixture f)
    {
        await using var services = f.App.Services.CreateAsyncScope(); await using var tenant = f.OpenTenant();
        var central = services.ServiceProvider.GetRequiredService<ArtyDbContext>();
        return ArtimationFingerprint.ComputeObject(new
        {
            Execution = await f.SnapshotAsync(),
            Audits = await tenant.ArtimationAuditEvents.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(),
            Capacity = await central.ArtimationRunnerCapacityLeases.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync()
        });
    }

    private static async Task AssertOriginalCapacityAsync(ArtimationRunnerLeaseOperationSignedFixture f)
    {
        await using var services = f.App.Services.CreateAsyncScope();
        var capacity = await services.ServiceProvider.GetRequiredService<ArtyDbContext>().ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync();
        Assert.Null(capacity.ReleasedAtUtc); Assert.Equal(f.JobId, capacity.JobId); Assert.Equal(f.AttemptId, capacity.AttemptId);
        Assert.Equal(f.Target, capacity.TargetOrganizationId); Assert.Equal(f.RunnerId, capacity.RunnerInstanceId);
        Assert.Equal(f.Body.LeaseToken, capacity.LeaseToken);
    }

    private static async Task AssertDeniedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using var error = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("artimation.runner.operation.denied", error.RootElement.GetProperty("title").GetString());
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
    }
}
