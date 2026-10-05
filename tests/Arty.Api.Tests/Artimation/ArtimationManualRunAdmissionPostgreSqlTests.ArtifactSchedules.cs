using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task Artifact_schedule_PostgreSQL_scoped_inventory_detail_and_history_follow_published_immutable_origin() => RunAsync(async (f, ct) =>
    {
        var originalDefinition = f.ArtifactId; await f.PublishOutputOriginAsync(ct);
        var current = ScheduleCurrent(f); var service = ScheduleService(f); ArtimationRunScheduleState schedule;
        await using (var db = f.OpenTenant()) schedule = await service.CreateAsync(db, f.Target, new("artifact-scoped-schedule", ScheduleDraft(f)), current, ct);
        await using (var db = f.OpenTenant())
        {
            var artifact = await db.Artifacts.SingleAsync(x => x.Id == f.OutputOriginArtifactId, ct);
            artifact.ArtifactDefinitionId = originalDefinition;
            db.Add(new Artifact { Name = "Unassociated same-Target Artifact", OwnerOrganizationId = f.Target, CollectionMethod = "Automatic" });
            await db.SaveChangesAsync(ct);
        }
        await using var restart = f.OpenTenant();
        var page = await service.ListAsync(restart, f.Target, current, cancellationToken: ct, artifactId: f.OutputOriginArtifactId);
        Assert.Equal(1, page.TotalCount); Assert.Equal(schedule.Id, Assert.Single(page.Items).Id);
        Assert.Equal(schedule with { OriginArtifactId = f.OutputOriginArtifactId }, await service.GetAsync(restart, f.Target, schedule.Id, current, ct, f.OutputOriginArtifactId));
        Assert.Single((await service.HistoryAsync(restart, f.Target, schedule.Id, current, cancellationToken: ct, artifactId: f.OutputOriginArtifactId)).Items);
        var other = await restart.Artifacts.SingleAsync(x => x.Id != f.OutputOriginArtifactId, ct);
        Assert.Empty((await service.ListAsync(restart, f.Target, current, cancellationToken: ct, artifactId: other.Id)).Items);
        await Assert.ThrowsAsync<ArtimationNotFoundException>(() => service.GetAsync(restart, f.Target, schedule.Id, current, ct, other.Id));
        await Assert.ThrowsAsync<ArtimationNotFoundException>(() => service.HistoryAsync(restart, f.Target, schedule.Id, current, cancellationToken: ct, artifactId: other.Id));
        var denied = current with { Permissions = current.Permissions.Where(x => x != ArtyPermissions.Artifact.View).ToHashSet() };
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.ListAsync(restart, f.Target, denied, cancellationToken: ct, artifactId: f.OutputOriginArtifactId));
        Assert.Empty(await restart.ArtimationJobs.ToArrayAsync(ct)); Assert.Equal(1, await restart.ArtimationRunSchedules.CountAsync(ct));
        var runtimeCurrent = ArtifactPublicationContext(f) with { Permissions = ArtifactPublicationContext(f).Permissions.Append(ArtyPermissions.Artimation.Runs.View).ToHashSet() };
        var runtimeService = new ArtifactAutomationExperienceTenantService(restart);
        var runtime = await runtimeService.RuntimeAsync(f.Target, f.OutputOriginArtifactId, runtimeCurrent, ct: ct);
        Assert.Equal(1, runtime.ActiveScheduleCount); Assert.Equal(schedule.Id, runtime.NextSchedule!.ScheduleId);
        var persisted = await restart.ArtimationRunSchedules.AsNoTracking().SingleAsync(ct);
        Assert.Equal(persisted.NextOccurrenceUtc, runtime.NextSchedule.ScheduledForUtc);
        var globalSchedule=await service.GetAsync(restart,f.Target,schedule.Id,current,ct);
        Assert.Equal(f.OutputOriginArtifactId,globalSchedule.OriginArtifactId);Assert.True(globalSchedule.CursorInitialized);Assert.Equal(persisted.NextOccurrenceUtc,globalSchedule.NextOccurrenceUtc);
        Assert.Equal(f.OutputOriginArtifactId,Assert.Single((await service.ListAsync(restart,f.Target,current,cancellationToken:ct)).Items).OriginArtifactId);
        Assert.Null((await service.GetAsync(restart,f.Target,schedule.Id,denied,ct)).OriginArtifactId);
        var inventory = Assert.Single((await runtimeService.InventoryAsync(f.Target, runtimeCurrent, ct: ct)).Items.Where(x => x.ArtifactId == f.OutputOriginArtifactId));
        Assert.Equal(1, inventory.ScheduleCount); Assert.Equal(1, inventory.ActiveScheduleCount); Assert.Equal(runtime.NextSchedule, inventory.NextSchedule);
        var overview = await new ArtimationTargetWorkspaceService(restart).OverviewAsync(f.Target, runtimeCurrent, ct);
        Assert.Equal(1, overview.ActiveScheduleCount); Assert.Equal(runtime.NextSchedule, overview.NextSchedule);
        Assert.Equal(0, (await runtimeService.RuntimeAsync(f.Target, other.Id, runtimeCurrent, ct: ct)).ActiveScheduleCount);
        await service.PauseAsync(restart, f.Target, new(schedule.Id, schedule.ConcurrencyToken), current, ct);
        var afterPause = await runtimeService.RuntimeAsync(f.Target, f.OutputOriginArtifactId, runtimeCurrent, ct: ct);
        Assert.Equal(0, afterPause.ActiveScheduleCount); Assert.Null(afterPause.NextSchedule);
        Assert.Null((await service.GetAsync(restart,f.Target,schedule.Id,current,ct)).NextOccurrenceUtc);
        var pausedInventory = Assert.Single((await runtimeService.InventoryAsync(f.Target, runtimeCurrent, ct: ct)).Items.Where(x => x.ArtifactId == f.OutputOriginArtifactId));
        Assert.Equal(1, pausedInventory.ScheduleCount); Assert.Equal(0, pausedInventory.ActiveScheduleCount); Assert.Null(pausedInventory.NextSchedule);
        var pausedOverview = await new ArtimationTargetWorkspaceService(restart).OverviewAsync(f.Target, runtimeCurrent, ct);
        Assert.Equal(0, pausedOverview.ActiveScheduleCount); Assert.Null(pausedOverview.NextSchedule);
        await using (var change = f.OpenTenant())
        {
            var artifact = await change.Artifacts.SingleAsync(x => x.Id == f.OutputOriginArtifactId, ct);
            artifact.IsArchived = true; await change.SaveChangesAsync(ct);
        }
        await using var archived = f.OpenTenant();
        var error = await Assert.ThrowsAsync<ArtimationPolicyException>(() => service.CreateAsync(archived, f.Target,
            new("denied-archived-origin", ScheduleDraft(f)), current, ct));
        Assert.Equal("artimation.artifact_origin.invalid", error.Code);
        Assert.Equal(1, await archived.ArtimationRunSchedules.CountAsync(ct));
        Assert.Equal(1, (await service.ListAsync(archived, f.Target, current, cancellationToken: ct, artifactId: f.OutputOriginArtifactId)).TotalCount);
    });
}