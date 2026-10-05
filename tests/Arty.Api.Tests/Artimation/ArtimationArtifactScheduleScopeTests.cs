using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Tests.Artimation;
public sealed class ArtimationArtifactScheduleScopeTests
{
    private static async Task<Artifact> SeedOriginAsync(ArtimationRunScheduleManagementFixture f)
    {
        var artifact = new Artifact { OwnerOrganizationId = f.Target, Name = "Schedule origin", CollectionMethod = "Automatic" };
        f.Db.Add(artifact);
        f.Db.Add(new ArtifactArtimationOrigin { ArtifactId = artifact.Id, ArtifactDefinitionId = f.Manual.Artifact.ArtifactDefinitionId,
            TargetOrganizationId = f.Target, ActorOrganizationId = f.Target, CreatedByUserId = f.Current.UserId });
        await f.Db.SaveChangesAsync(); return artifact;
    }
    [Fact]
    public async Task Scoped_schedule_inventory_counts_and_exact_history_follow_immutable_origin_not_current_Artifact_selection()
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync();
        var first = await f.CreateScheduleAsync(); var second = await f.CreateScheduleAsync("second-evidence");
        var artifact = await SeedOriginAsync(f); artifact.ArtifactDefinitionId = Guid.NewGuid(); await f.Db.SaveChangesAsync();
        var result = await f.Service.ListAsync(f.Db, f.Target, f.Current, take: 1, artifactId: artifact.Id);
        Assert.Equal(2, result.TotalCount); Assert.Single(result.Items);
        Assert.Equal(first with { OriginArtifactId = artifact.Id }, await f.Service.GetAsync(f.Db, f.Target, first.Id, f.Current, artifactId: artifact.Id));
        Assert.Single((await f.Service.HistoryAsync(f.Db, f.Target, second.Id, f.Current, artifactId: artifact.Id)).Items);
        var other = new Artifact { OwnerOrganizationId = f.Target, CollectionMethod = "Automatic" }; f.Db.Add(other); await f.Db.SaveChangesAsync();
        Assert.Empty((await f.Service.ListAsync(f.Db, f.Target, f.Current, artifactId: other.Id)).Items);
        await Assert.ThrowsAsync<ArtimationNotFoundException>(() => f.Service.GetAsync(f.Db, f.Target, first.Id, f.Current, artifactId: other.Id));
        await Assert.ThrowsAsync<ArtimationNotFoundException>(() => f.Service.HistoryAsync(f.Db, f.Target, first.Id, f.Current, artifactId: other.Id));
    }
    [Theory]
    [InlineData("permission")][InlineData("target")][InlineData("foreign-owner")][InlineData("deleted")][InlineData("manual")][InlineData("missing")][InlineData("empty")]
    public async Task Scoped_schedule_reads_require_actual_Artifact_and_current_target_read_authority(string cause)
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync();
        var created = await f.CreateScheduleAsync(); var artifact = await SeedOriginAsync(f); var current = f.Current;
        if (cause == "permission") current = current with { Permissions = current.Permissions.Where(x => x != ArtyPermissions.Artifact.View).ToHashSet() };
        if (cause == "target") current = current with { TargetOrganizationId = Guid.NewGuid() };
        if (cause == "foreign-owner") artifact.OwnerOrganizationId = Guid.NewGuid();
        if (cause == "deleted") artifact.IsDeleted = true;
        if (cause == "manual") artifact.CollectionMethod = "Manual";
        await f.Db.SaveChangesAsync(); var id = cause == "missing" ? Guid.NewGuid() : cause == "empty" ? Guid.Empty : artifact.Id;
        if (cause is "permission" or "target")
        {
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.Service.ListAsync(f.Db, f.Target, current, artifactId: id));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.Service.GetAsync(f.Db, f.Target, created.Id, current, artifactId: id));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.Service.HistoryAsync(f.Db, f.Target, created.Id, current, artifactId: id));
        }
        else
        {
            await Assert.ThrowsAsync<ArtimationNotFoundException>(() => f.Service.ListAsync(f.Db, f.Target, current, artifactId: id));
            await Assert.ThrowsAsync<ArtimationNotFoundException>(() => f.Service.GetAsync(f.Db, f.Target, created.Id, current, artifactId: id));
            await Assert.ThrowsAsync<ArtimationNotFoundException>(() => f.Service.HistoryAsync(f.Db, f.Target, created.Id, current, artifactId: id));
        }
        Assert.Equal(1, await f.Db.ArtimationRunSchedules.CountAsync()); Assert.Empty(await f.Db.ArtimationJobs.ToArrayAsync());
    }
}