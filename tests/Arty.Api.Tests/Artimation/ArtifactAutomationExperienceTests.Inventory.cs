using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;
namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtifactAutomationExperienceTests
{
    private static OrganizationArtifactConfiguration InventoryConfig(Artifact artifact, ArtimationDefinition recipe, ArtimationVersion? version = null) => new() {
        ArtifactId = artifact.Id, TargetOrganizationId = artifact.OwnerOrganizationId!.Value, ArtimationDefinitionId = recipe.Id,
        ArtimationVersionId = version?.Id, ScheduleExpression = "LEGACY MUST NOT SUPPLY RUNTIME", AutomationConfigurationJson = "{\"artifactAutomationUi\":{\"recipeId\":\"" + recipe.Id + "\",\"wizardStep\":1}}" };
    [Fact]
    public async Task Inventory_preserves_bound_recipe_version_pair_when_authoring_checkpoint_selects_another_draft()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); var bound = Recipe(target, artifact.Id); var pending = Recipe(target, Guid.NewGuid()); pending.Key = "pending.draft";
        var version = new ArtimationVersion { ArtimationDefinitionId = bound.Id, Definition = bound, VersionNumber = 2, Name = "Immutable bound recipe" };
        var config = InventoryConfig(artifact, bound, version); config.AutomationConfigurationJson = "{\"artifactAutomationUi\":{\"recipeId\":\"" + pending.Id + "\",\"wizardStep\":1}}";
        db.AddRange(artifact, bound, pending, version, config); await db.SaveChangesAsync();
        var item = Assert.Single((await new ArtifactAutomationExperienceTenantService(db).InventoryAsync(target, Context(target))).Items);
        Assert.Equal(bound.Id, item.RecipeId); Assert.Equal(version.Id, item.RecipeVersionId); Assert.Equal(2, item.RecipeVersionNumber); Assert.Equal(version.Name, item.RecipeName);
        Assert.Null(item.ScheduleExpression); Assert.Equal(0, item.ScheduleCount); Assert.Equal(0, item.ActiveScheduleCount); Assert.Null(item.NextSchedule); Assert.Null(item.ActiveRunCount);
    }
    [Fact]
    public async Task Inventory_run_summary_uses_immutable_origin_and_page_scope_not_mutable_binding_or_foreign_jobs()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); artifact.Name = "A"; var other = Artifact(target); other.Name = "B";
        var recipe = Recipe(target, artifact.Id); var root = OriginRoot(artifact); var otherRoot = OriginRoot(other);
        var older = OriginJob(target, root.Id, "Succeeded"); older.QueuedAtUtc = DateTime.UtcNow.AddHours(-1); var latest = OriginJob(target, root.Id, "Running"); latest.AttemptCount = 2;
        artifact.ArtifactDefinitionId = otherRoot.Id;
        db.AddRange(artifact, other, recipe, root, otherRoot, Origin(artifact, root), Origin(other, otherRoot), InventoryConfig(artifact, recipe), InventoryConfig(other, recipe), older, latest,
            OriginJob(target, otherRoot.Id, "Running"), OriginJob(Guid.NewGuid(), root.Id, "Running")); await db.SaveChangesAsync();
        var page = await new ArtifactAutomationExperienceTenantService(db).InventoryAsync(target, RunContext(target), take: 1);
        Assert.Equal(2, page.TotalCount); var item = Assert.Single(page.Items); Assert.Equal(artifact.Id, item.ArtifactId); Assert.Equal(1, item.ActiveRunCount); Assert.Equal(latest.Id, item.LatestRun!.Id); Assert.Equal(2, item.LatestRun.AttemptCount);
        var next = Assert.Single((await new ArtifactAutomationExperienceTenantService(db).InventoryAsync(target, RunContext(target), skip: 1, take: 1)).Items);
        Assert.Equal(other.Id, next.ArtifactId); Assert.NotEqual(latest.Id, next.LatestRun!.Id);
    }
    [Theory]
    [InlineData(false, false)][InlineData(false, true)][InlineData(true, false)]
    public async Task Inventory_runtime_and_evidence_never_bypass_separate_permissions(bool runs, bool evidence)
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); var recipe = Recipe(target, artifact.Id); var root = OriginRoot(artifact); var job = OriginJob(target, root.Id, "Succeeded");
        var version = new ArtifactVersion { ArtifactId = artifact.Id, VersionNumber = 1, StorageState = "Quarantined" };
        var materialization = new ArtimationEvidenceMaterialization { JobId = job.Id, TargetOrganizationId = target, OriginArtifactId = artifact.Id, State = "Quarantined" };
        db.AddRange(artifact, recipe, root, Origin(artifact, root), InventoryConfig(artifact, recipe), job, version, materialization,
            new ArtimationEvidenceOutput { MaterializationId = materialization.Id, ArtifactId = artifact.Id, ArtifactVersionId = version.Id, IsPrimary = true, CompletedAtUtc = DateTime.UtcNow }); await db.SaveChangesAsync();
        var current = Context(target); current = current with { Permissions = current.Permissions.Concat(runs ? new[] { P.Runs.View } : Array.Empty<string>()).Concat(evidence ? new[] { P.Evidence.View } : Array.Empty<string>()).ToHashSet() };
        var item = Assert.Single((await new ArtifactAutomationExperienceTenantService(db).InventoryAsync(target, current)).Items);
        Assert.Null(item.LatestEvidence); Assert.Null(item.EvidenceFreshnessState); if (!runs) { Assert.Null(item.ActiveRunCount); Assert.Null(item.LatestRun); } else Assert.Equal(job.Id, item.LatestRun!.Id);
    }
    [Fact]
    public async Task Inventory_schedule_summary_uses_current_persisted_cursor_and_immutable_artifact_origin()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); var recipe = Recipe(target, artifact.Id); var root = OriginRoot(artifact);
        var now = new DateTime(DateTime.UtcNow.Ticks / 10 * 10, DateTimeKind.Utc);
        var schedule = new ArtimationRunSchedule { TargetOrganizationId = target, Key = "inventory.actual", CreatedAtUtc = now, UpdatedAtUtc = now, CursorInitialized = true, CursorVersionNumber = 1, NextOccurrenceUtc = now.AddDays(1), NextEvaluationAtUtc = now.AddDays(1) };
        var historical = new ArtimationRunScheduleVersion { ScheduleId = schedule.Id, TargetOrganizationId = target, VersionNumber = 1, ArtifactDefinitionId = root.Id, Name = "Historical", TimeZoneId = "UTC", AnchorUtc = now.AddDays(1), Fingerprint = new string('a', 64) };
        db.AddRange(artifact, recipe, root, Origin(artifact, root), InventoryConfig(artifact, recipe), schedule, historical,
            new ArtimationRunScheduleAudit { ScheduleId = schedule.Id, TargetOrganizationId = target, ScheduleVersionId = historical.Id, Fingerprint = historical.Fingerprint, EventType = "Created", OccurredAtUtc = now });
        await db.SaveChangesAsync();
        var version = new ArtimationRunScheduleVersion { ScheduleId = schedule.Id, TargetOrganizationId = target, VersionNumber = 2, ArtifactDefinitionId = root.Id, Name = "Actual recurrence", TimeZoneId = "UTC", AnchorUtc = now.AddDays(1), Fingerprint = new string('b', 64) };
        schedule.CurrentVersionNumber = 2; schedule.ConcurrencyToken = Guid.NewGuid();
        schedule.CursorInitialized = true; schedule.CursorVersionNumber = 2; schedule.NextOccurrenceUtc = now.AddDays(1); schedule.NextEvaluationAtUtc = now.AddDays(1);
        db.AddRange(version, new ArtimationRunScheduleAudit { ScheduleId = schedule.Id, TargetOrganizationId = target, ScheduleVersionId = version.Id, Fingerprint = version.Fingerprint, EventType = "VersionPublished", OccurredAtUtc = now });
        await db.SaveChangesAsync();
        var service = new ArtifactAutomationExperienceTenantService(db); var item = Assert.Single((await service.InventoryAsync(target, Context(target))).Items);
        Assert.Equal(1, item.ScheduleCount); Assert.Equal(1, item.ActiveScheduleCount); Assert.Equal(schedule.Id, item.NextSchedule!.ScheduleId); Assert.Equal(schedule.NextOccurrenceUtc, item.NextSchedule.ScheduledForUtc);
        schedule.Status = "Paused"; schedule.NextEvaluationAtUtc = null; schedule.ConcurrencyToken = Guid.NewGuid(); db.Add(new ArtimationRunScheduleAudit { ScheduleId = schedule.Id, TargetOrganizationId = target, ScheduleVersionId = version.Id, Fingerprint = version.Fingerprint, EventType = "Paused", OccurredAtUtc = now }); await db.SaveChangesAsync(); item = Assert.Single((await service.InventoryAsync(target, Context(target))).Items);
        Assert.Equal(1, item.ScheduleCount); Assert.Equal(0, item.ActiveScheduleCount); Assert.Null(item.NextSchedule);
    }
    [Fact]
    public async Task Inventory_never_exposes_foreign_recipe_name_and_primary_evidence_version()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); var other = Artifact(target); var recipe = Recipe(target, artifact.Id); var foreignRecipe = Recipe(Guid.NewGuid(), artifact.Id);
        var recipeVersion = new ArtimationVersion { ArtimationDefinitionId = foreignRecipe.Id, Definition = foreignRecipe, VersionNumber = 1, Name = "Foreign private name" };
        var config = InventoryConfig(artifact, recipe, recipeVersion); var root = OriginRoot(artifact); var job = OriginJob(target, root.Id, "Succeeded");
        var version = new ArtifactVersion { ArtifactId = artifact.Id, VersionNumber = 3, StorageState = "Quarantined", LifecycleState = "Draft", EvidenceObservedAtUtc = DateTime.UtcNow, FreshUntilUtc = DateTime.UtcNow.AddDays(1) };
        var foreignVersion = new ArtifactVersion { ArtifactId = other.Id, VersionNumber = 9, StorageState = "Released" };
        var materialization = new ArtimationEvidenceMaterialization { JobId = job.Id, TargetOrganizationId = target, OriginArtifactId = artifact.Id, State = "Quarantined" };
        db.AddRange(artifact, other, recipe, foreignRecipe, recipeVersion, config, root, Origin(artifact, root), job, version, foreignVersion, materialization,
            new ArtimationEvidenceOutput { MaterializationId = materialization.Id, ArtifactId = artifact.Id, ArtifactVersionId = version.Id, IsPrimary = true, CompletedAtUtc = DateTime.UtcNow.AddMinutes(-1) },
            new ArtimationEvidenceOutput { MaterializationId = materialization.Id, ArtifactId = artifact.Id, ArtifactVersionId = foreignVersion.Id, IsPrimary = true, CompletedAtUtc = DateTime.UtcNow }); await db.SaveChangesAsync();
        var current = RunContext(target); current = current with { Permissions = current.Permissions.Append(P.Evidence.View).ToHashSet() };
        var item = Assert.Single((await new ArtifactAutomationExperienceTenantService(db).InventoryAsync(target, current)).Items);
        Assert.Null(item.RecipeName); Assert.Null(item.RecipeVersionNumber); Assert.Equal(version.Id, item.LatestEvidence!.ArtifactVersionId); Assert.Equal("Quarantined", item.LatestEvidence.StorageState);
        Assert.DoesNotContain("Foreign private name", System.Text.Json.JsonSerializer.Serialize(item));
    }
}
