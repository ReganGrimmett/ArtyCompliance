using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;
namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtifactAutomationExperienceTests
{
    [Fact]
    public async Task Runtime_history_uses_immutable_origin_not_current_configuration_shared_template_or_page_counts()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); var other = Artifact(target);
        var root = OriginRoot(artifact); var second = OriginRoot(other); db.AddRange(artifact, other, root, second,
            Origin(artifact, root), Origin(other, second));
        var first = OriginJob(target, root.Id, "Succeeded"); var active = OriginJob(target, root.Id, "ReviewPending");
        first.QueuedAtUtc = DateTime.UtcNow.AddMinutes(-1); first.CompletedAtUtc = first.QueuedAtUtc; active.QueuedAtUtc = DateTime.UtcNow;
        db.AddRange(first, active, OriginJob(target, second.Id, "Running"), OriginJob(Guid.NewGuid(), root.Id, "Running"));
        await db.SaveChangesAsync(); artifact.ArtifactDefinitionId = second.Id; await db.SaveChangesAsync();
        var result = await new ArtifactAutomationExperienceTenantService(db).RuntimeAsync(target, artifact.Id, RunContext(target), take: 1);
        Assert.Equal(target, result.TargetOrganizationId); Assert.Equal(artifact.Id, result.ArtifactId);
        Assert.Equal(2, result.Runs.TotalCount); Assert.Equal(1, result.ActiveRunCount); Assert.Single(result.Runs.Items);
        Assert.Equal(active.Id, result.Runs.Items[0].Id); Assert.Equal(first.Id, result.LastSuccessfulRun!.Id);
        Assert.Equal(0, result.ActiveScheduleCount); Assert.Null(result.NextSchedule); Assert.Null(result.LatestEvidence);
        var all = await new ArtifactAutomationExperienceTenantService(db).RuntimeAsync(target, artifact.Id, RunContext(target));
        Assert.Equal(new[] { first.Id, active.Id }.Order(), all.Runs.Items.Select(x => x.Id).Order());
        Assert.All(all.Runs.Items, x => { Assert.Null(x.EvidenceState); Assert.Equal(0, x.CompletedOutputCount); });
    }
    [Theory]
    [InlineData("runs")][InlineData("artifact")][InlineData("automation")][InlineData("target")][InlineData("assessment")]
    public async Task Runtime_requires_all_contextual_read_authority(string failure)
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); db.Add(artifact); await db.SaveChangesAsync();
        var current = RunContext(target); var permission = failure switch { "runs" => P.Runs.View, "artifact" => ArtyPermissions.Artifact.View, "automation" => P.Automation.View, _ => "" };
        current = current with { Permissions = current.Permissions.Where(x => x != permission).ToHashSet(),
            TargetOrganizationId = failure == "target" ? Guid.NewGuid() : target, AssessmentId = failure == "assessment" ? Guid.NewGuid() : null };
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => new ArtifactAutomationExperienceTenantService(db).RuntimeAsync(target, artifact.Id, current));
    }
    [Theory]
    [InlineData("changed")][InlineData("deleted")]
    public async Task Origin_cannot_be_reassigned_or_deleted(string mutation)
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); var root = OriginRoot(artifact); var origin = Origin(artifact, root);
        db.AddRange(artifact, root, origin); await db.SaveChangesAsync();
        if (mutation == "changed") origin.ArtifactId = Guid.NewGuid(); else db.Remove(origin);
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }
    [Theory]
    [InlineData("foreign-target")][InlineData("foreign-artifact")][InlineData("archived")][InlineData("deleted")]
    [InlineData("manual")][InlineData("foreign-definition")][InlineData("wrong-key")][InlineData("assessment-artifact")]
    public async Task Origin_execution_authority_fails_closed_for_changed_resource_or_target(string failure)
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); var root = OriginRoot(artifact); var origin = Origin(artifact, root);
        var assessment = Guid.NewGuid();
        if (failure == "foreign-target") origin.TargetOrganizationId = origin.ActorOrganizationId = Guid.NewGuid();
        if (failure == "foreign-artifact") artifact.OwnerOrganizationId = Guid.NewGuid();
        if (failure == "archived") artifact.IsArchived = true;
        if (failure == "deleted") artifact.IsDeleted = true;
        if (failure == "manual") artifact.CollectionMethod = "Manual";
        if (failure == "foreign-definition") root.SourceOrganizationId = Guid.NewGuid();
        if (failure == "wrong-key") root.Key = "shared-template";
        if (failure == "assessment-artifact") db.Add(new AssessmentArtifactRequirement { AssessmentId = assessment, ArtifactDefinitionId = root.Id, ArtifactId = Guid.NewGuid() });
        db.AddRange(artifact, root, origin); await db.SaveChangesAsync();
        var error = await Assert.ThrowsAsync<ArtimationPolicyException>(() => ArtifactArtimationOriginAuthority.RequireAsync(db, target, root.Id,
            failure == "assessment-artifact" ? assessment : null, default));
        Assert.Equal("artimation.artifact_origin.invalid", error.Code);
    }
    [Fact]
    public async Task Organization_origin_legacy_assessment_anchor_does_not_exclude_another_assessment_scope()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); var root = OriginRoot(artifact);
        var legacy = new Assessment { Name = "Legacy anchor" }; var selected = new Assessment { Name = "Selected scope" };
        artifact.AssessmentId = legacy.Id;
        db.AddRange(legacy, selected, artifact, root, Origin(artifact, root)); await db.SaveChangesAsync();

        Assert.Equal(artifact.Id, await ArtifactArtimationOriginAuthority.RequireAsync(db, target, root.Id, selected.Id, default));
        Assert.Equal(legacy.Id, artifact.AssessmentId);
    }

    [Fact]
    public async Task Missing_origin_retains_legacy_assessment_authority_and_never_claims_artifact_run_history()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); var root = OriginRoot(artifact);
        db.AddRange(artifact, root, OriginJob(target, root.Id, "Running")); await db.SaveChangesAsync();
        Assert.Null(await ArtifactArtimationOriginAuthority.RequireAsync(db, target, root.Id, null, default));
        var result = await new ArtifactAutomationExperienceTenantService(db).RuntimeAsync(target, artifact.Id, RunContext(target));
        Assert.Empty(result.Runs.Items); Assert.Equal(0, result.ActiveRunCount);
    }
    [Fact]
    public async Task Runtime_evidence_telemetry_requires_its_separate_granular_permission()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); var root = OriginRoot(artifact);
        var job = OriginJob(target, root.Id, "Succeeded"); db.AddRange(artifact, root, Origin(artifact, root), job);
        db.Add(new ArtimationEvidenceMaterialization { JobId = job.Id, TargetOrganizationId = target,
            State = "Preparing", OutputCount = 2, CompletedOutputCount = 1 }); await db.SaveChangesAsync();
        var service = new ArtifactAutomationExperienceTenantService(db); var current = RunContext(target);
        var hidden = Assert.Single((await service.RuntimeAsync(target, artifact.Id, current)).Runs.Items);
        Assert.Null(hidden.EvidenceState); Assert.Equal(0, hidden.OutputCount); Assert.Equal(0, hidden.CompletedOutputCount);
        var permitted = current with { Permissions = current.Permissions.Append(P.Evidence.View).ToHashSet() };
        var visible = Assert.Single((await service.RuntimeAsync(target, artifact.Id, permitted)).Runs.Items);
        Assert.Equal("Preparing", visible.EvidenceState); Assert.Equal(2, visible.OutputCount); Assert.Equal(1, visible.CompletedOutputCount);
    }
    [Fact]
    public async Task Latest_primary_evidence_summary_is_exact_origin_version_and_separately_permission_gated()
    {
        await using var db = Db(); var target = Guid.NewGuid(); var artifact = Artifact(target); var other = Artifact(target);
        var root = OriginRoot(artifact); var job = OriginJob(target, root.Id, "Succeeded");
        var collected = DateTime.UtcNow.AddMinutes(-2);
        var version = new ArtifactVersion { ArtifactId = artifact.Id, VersionNumber = 3, StorageState = "Released", LifecycleState = "Draft", EvidenceObservedAtUtc = collected };
        var materialization = new ArtimationEvidenceMaterialization { JobId = job.Id, TargetOrganizationId = target, OriginArtifactId = artifact.Id, State = "Quarantined", OutputCount = 1, CompletedOutputCount = 1 };
        db.AddRange(artifact, other, root, Origin(artifact, root), job, version, materialization,
            new ArtimationEvidenceOutput { MaterializationId = materialization.Id, ArtifactId = artifact.Id, ArtifactVersionId = version.Id, IsPrimary = true, CompletedAtUtc = collected });
        await db.SaveChangesAsync(); var service = new ArtifactAutomationExperienceTenantService(db); var current = RunContext(target);
        Assert.Null((await service.RuntimeAsync(target, artifact.Id, current)).LatestEvidence);
        var permitted = current with { Permissions = current.Permissions.Append(P.Evidence.View).ToHashSet() };
        var visibleRuntime = await service.RuntimeAsync(target, artifact.Id, permitted);
        Assert.Equal("Released", Assert.Single(visibleRuntime.Runs.Items).EvidenceState);
        var snapshot = (await service.RuntimeAsync(target, artifact.Id, permitted, skip: 1)).LatestEvidence!;
        Assert.Equal(artifact.Id, snapshot.ArtifactId); Assert.Equal(job.Id, snapshot.JobId); Assert.Equal(version.Id, snapshot.ArtifactVersionId);
        Assert.Equal(3, snapshot.VersionNumber); Assert.Equal("Released", snapshot.StorageState); Assert.Equal("Draft", snapshot.LifecycleState); Assert.Equal(collected, snapshot.CollectedAtUtc);
        Assert.Null((await service.RuntimeAsync(target, other.Id, permitted)).LatestEvidence);
    }    private static ActiveSecurityContext RunContext(Guid target) => Context(target) with { Permissions = Context(target).Permissions.Append(P.Runs.View).ToHashSet() };
    private static ArtifactDefinition OriginRoot(Artifact artifact) => new() { Key = "artifact." + artifact.Id.ToString("N") + ".automation",
        SourceType = "Customer", SourceOrganizationId = artifact.OwnerOrganizationId };
    private static ArtifactArtimationOrigin Origin(Artifact artifact, ArtifactDefinition root) => new() { ArtifactId = artifact.Id,
        ArtifactDefinitionId = root.Id, TargetOrganizationId = artifact.OwnerOrganizationId!.Value, ActorOrganizationId = artifact.OwnerOrganizationId.Value,
        CreatedByUserId = Guid.NewGuid(), CreatedAtUtc = DateTime.UtcNow };
    private static ArtimationJob OriginJob(Guid target, Guid definition, string state)
    {
        var binding = new ArtimationExecutionBinding { TargetOrganizationId = target, ArtifactDefinitionId = definition,
            ExecutionId = Guid.NewGuid(), ArtifactDefinitionVersionId = Guid.NewGuid(), ArtimationVersionId = Guid.NewGuid(),
            ConnectionId = Guid.NewGuid(), ConnectionVersionId = Guid.NewGuid() };
        return new() { TargetOrganizationId = target, ExecutionBinding = binding, ExecutionBindingId = binding.Id,
            ExecutionId = binding.ExecutionId, State = state, RunnerType = "Web", IdempotencyKey = Guid.NewGuid().ToString() };
    }
}