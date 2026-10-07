using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Endpoints;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
namespace Arty.Api.Tests.Artimation;
public sealed class ArtimationArtifactScheduleScopeTests
{
    private static async Task<(Artifact Artifact, OrganizationArtifactConfiguration Configuration)> SeedConfiguredOriginAsync(
        ArtimationRunScheduleManagementFixture f)
    {
        var artifact = new Artifact
        {
            OwnerOrganizationId = f.Target, Name = "Configured schedule origin", CollectionMethod = "Automatic",
            ArtifactDefinitionId = f.Manual.Artifact.ArtifactDefinitionId,
            ArtifactDefinitionVersionId = f.Manual.Artifact.VersionId
        };
        var configuration = new OrganizationArtifactConfiguration
        {
            ArtifactId = artifact.Id, TargetOrganizationId = f.Target, CreatedByUserId = f.Current.UserId,
            ActorOrganizationId = f.Target, AccessPath = "DirectMember",
            ArtimationDefinitionId = f.Manual.Recipe.ArtimationDefinitionId,
            ArtimationVersionId = f.Manual.Recipe.ArtimationVersionId,
            IntegrationConnectionId = f.Manual.Connection.ConnectionId
        };
        f.Db.AddRange(artifact, configuration, new ArtifactArtimationOrigin
        {
            ArtifactId = artifact.Id, ArtifactDefinitionId = f.Manual.Artifact.ArtifactDefinitionId,
            TargetOrganizationId = f.Target, ActorOrganizationId = f.Target, CreatedByUserId = f.Current.UserId
        });
        await f.Db.SaveChangesAsync(); return (artifact, configuration);
    }
    private static ArtimationRunScheduleEndpoints.ScheduleDraftRequest ArtifactDraft(
        ArtimationRunScheduleManagementFixture f, Guid artifactId, Guid? connectionId = null, Guid? connectionVersionId = null) => new(
        "Simple Artifact Schedule", new(f.Manual.Artifact.ArtifactDefinitionId, f.Manual.Artifact.VersionId,
            connectionId, connectionVersionId, artifactId, MaxAttempts: 9, RetryBaseDelaySeconds: 99,
            TimeoutSeconds: 999, InitialVariablesJson: "{\"untrusted\":true}"),
        new(new DateTime(2026, 10, 5, 12, 0, 0, DateTimeKind.Utc), "UTC", "FREQ=DAILY",
            MisfirePolicy: "CatchUpBounded", MaximumCatchUpOccurrences: 3, OverlapPolicy: "AllowBounded",
            MaximumConcurrentRuns: 2, MisfireGraceSeconds: 9));

    [Fact]
    public async Task Artifact_schedule_resolves_saved_compatible_Connection_without_browser_authority_ids()
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync();
        var seeded = await SeedConfiguredOriginAsync(f);
        var draft = await ArtimationRunScheduleEndpoints.ToDraftAsync(f.Db, f.Target, ArtifactDraft(f, seeded.Artifact.Id));
        Assert.Equal(f.Manual.Connection.ConnectionId, draft.Selection.ConnectionId);
        Assert.Equal(f.Manual.Connection.ConnectionVersionId, draft.Selection.ConnectionVersionId);
        Assert.Equal(seeded.Artifact.Id, draft.Selection.SelectionArtifactId);
        Assert.Equal(seeded.Configuration.ConcurrencyToken, draft.Selection.SelectionConfigurationToken);
        Assert.Equal("{}", draft.Selection.InitialVariablesJson);
        Assert.Null(draft.Selection.MaxAttempts);
        Assert.Equal("CoalesceLatest", draft.Recurrence.MisfirePolicy);
        Assert.Equal(1, draft.Recurrence.MaximumCatchUpOccurrences);
        Assert.Equal("SkipWhileActive", draft.Recurrence.OverlapPolicy);
        Assert.Equal(1, draft.Recurrence.MaximumConcurrentRuns);
        Assert.Equal(300, draft.Recurrence.MisfireGraceSeconds);
    }

    [Fact]
    public async Task Artifact_schedule_generates_a_stable_internal_key_and_rejects_browser_key_authority()
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync();
        var seeded = await SeedConfiguredOriginAsync(f);
        var draft = await ArtimationRunScheduleEndpoints.ToDraftAsync(f.Db, f.Target, ArtifactDraft(f, seeded.Artifact.Id));
        var request = new ArtimationRunScheduleEndpoints.CreateScheduleRequest(string.Empty, ArtifactDraft(f, seeded.Artifact.Id));
        var first = ArtimationRunScheduleEndpoints.ResolveCreateKey(request, draft);
        Assert.Equal(first, ArtimationRunScheduleEndpoints.ResolveCreateKey(request, draft));
        Assert.StartsWith($"artifact.{seeded.Artifact.Id:N}.", first);
        var injected = request with { Key = "browser.selected.key" };
        var exception = Assert.Throws<ArtimationRunScheduleException>(() => ArtimationRunScheduleEndpoints.ResolveCreateKey(injected, draft));
        Assert.Equal("artimation.schedule.request.invalid", exception.Code);
    }

    [Fact]
    public async Task Artifact_schedule_rejects_browser_supplied_Connection_and_changed_saved_configuration()
    {
        await using var f = await ArtimationRunScheduleManagementFixture.CreateAsync();
        var seeded = await SeedConfiguredOriginAsync(f);
        var injected = await Assert.ThrowsAsync<ArtimationRunScheduleException>(() => ArtimationRunScheduleEndpoints.ToDraftAsync(
            f.Db, f.Target, ArtifactDraft(f, seeded.Artifact.Id, f.Manual.Connection.ConnectionId, f.Manual.Connection.ConnectionVersionId)));
        Assert.Equal("artimation.schedule.request.invalid", injected.Code);
        var draft = await ArtimationRunScheduleEndpoints.ToDraftAsync(f.Db, f.Target, ArtifactDraft(f, seeded.Artifact.Id));
        seeded.Configuration.ConcurrencyToken = Guid.NewGuid(); await f.Db.SaveChangesAsync();
        var changed = await Assert.ThrowsAsync<ArtimationRunScheduleException>(() => f.CreateScheduleAsync("changed-artifact-schedule", draft));
        Assert.Equal("artimation.schedule.artifact_configuration_changed", changed.Code);
        Assert.Empty(await f.Db.ArtimationRunSchedules.ToArrayAsync());
    }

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
