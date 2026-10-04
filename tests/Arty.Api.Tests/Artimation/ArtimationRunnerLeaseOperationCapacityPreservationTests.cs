using System.Net;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Arty.Api.Tests.Artimation;

[Collection(ArtimationRunnerSignedProgramCollection.Name)]
public sealed class ArtimationRunnerLeaseOperationCapacityPreservationTests
{
    [Theory]
    [InlineData("start")]
    [InlineData("heartbeat")]
    [InlineData("complete")]
    public async Task Late_original_actor_denial_clears_only_new_tenant_changes_and_preserves_claim_owned_capacity(string operation)
    {
        await using var f = await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync();
        if (operation == "heartbeat")
        {
            using var started = await f.PostAsync("start"); Assert.Equal(HttpStatusCode.OK, started.StatusCode);
        }
        else if (operation == "complete")
        {
            var action = await f.StartAndAdmitAsync();
            using var observation = await f.PostAsync($"invocations/{action.Request.InvocationId:D}/outcome", f.Outcome(action));
            Assert.Equal(HttpStatusCode.OK, observation.StatusCode);
        }
        var history = await f.SnapshotAsync();
        await using var services = f.App.Services.CreateAsyncScope();
        var central = services.ServiceProvider.GetRequiredService<ArtyDbContext>();
        var original = await central.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync();
        Assert.Null(original.ReleasedAtUtc);
        f.ControlPlanes.Arm(() => IsAttemptStaged(f, operation), async () =>
        {
            await using var revocation = f.App.Services.CreateAsyncScope();
            var writer = revocation.ServiceProvider.GetRequiredService<ArtyDbContext>();
            writer.RolePermissions.RemoveRange(await writer.RolePermissions
                .Where(value => value.Permission.Name == ArtyPermissions.Artimation.Collection.Collect).ToArrayAsync());
            await writer.SaveChangesAsync();
        });
        using var denied = await f.PostAsync(operation);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode); Assert.Equal(1, f.ControlPlanes.HookCalls);
        using var error = JsonDocument.Parse(await denied.Content.ReadAsStringAsync());
        Assert.Equal("artimation.runner.operation.denied", error.RootElement.GetProperty("title").GetString());
        Assert.Equal(history, await f.SnapshotAsync());
        var preserved = await central.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync();
        Assert.Equal(original.Id, preserved.Id); Assert.Equal(original.RunnerRegistrationId, preserved.RunnerRegistrationId);
        Assert.Equal(original.RunnerInstanceId, preserved.RunnerInstanceId); Assert.Equal(original.TargetOrganizationId, preserved.TargetOrganizationId);
        Assert.Equal(original.JobId, preserved.JobId); Assert.Equal(original.AttemptId, preserved.AttemptId);
        Assert.Equal(original.LeaseToken, preserved.LeaseToken); Assert.Equal(original.AcquiredAtUtc, preserved.AcquiredAtUtc);
        Assert.Null(preserved.ReleasedAtUtc); Assert.Null(preserved.ReleaseReason);
        if (operation == "complete")
        {
            Assert.Equal(original.ExpiresAtUtc, preserved.ExpiresAtUtc); Assert.Equal(original.LastRenewedAtUtc, preserved.LastRenewedAtUtc);
            Assert.Equal(original.ConcurrencyToken, preserved.ConcurrencyToken);
        }
        else
        {
            // Existing RenewAsync independently committed a bounded renewal before the late guard.
            // No new lease was acquired, and transport cleanup must never release this claim-owned row.
            Assert.True(preserved.LastRenewedAtUtc >= original.LastRenewedAtUtc);
            Assert.True(preserved.ExpiresAtUtc >= original.ExpiresAtUtc);
            Assert.NotEqual(original.ConcurrencyToken, preserved.ConcurrencyToken);
        }
    }

    private static bool IsAttemptStaged(ArtimationRunnerLeaseOperationSignedFixture f, string operation) => f.Tenants.Created.Any(db =>
    {
        try
        {
            return db.ChangeTracker.Entries<ArtimationJobAttempt>().Any(value => value.State == EntityState.Modified &&
                value.Entity.Id == f.AttemptId && value.Entity.State ==
                    (operation == "complete" ? ArtimationAttemptStates.Succeeded : ArtimationAttemptStates.Running));
        }
        catch (ObjectDisposedException) { return false; }
    });
}