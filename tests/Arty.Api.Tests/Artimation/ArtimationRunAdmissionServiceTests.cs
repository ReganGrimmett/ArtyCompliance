using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunAdmissionServiceTests
{
    [Fact]
    public async Task Customer_publication_admits_one_sealed_binding_job_receipt_and_redacted_audit()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var result = await f.Service.AdmitManualAsync(f.Db, f.Target, f.Command, f.Current);
        Assert.False(result.WasReplay);
        var receipt = await f.Db.ArtimationRunAdmissions.AsNoTracking().SingleAsync();
        var binding = await f.Db.ArtimationExecutionBindings.AsNoTracking().SingleAsync();
        var job = await f.Db.ArtimationJobs.AsNoTracking().SingleAsync();
        Assert.Equal(result.AdmissionId, receipt.Id); Assert.Equal(result.Job.Id, job.Id);
        Assert.Equal(f.Target, receipt.TargetOrganizationId); Assert.Equal(f.Target, binding.TargetOrganizationId);
        Assert.Equal(f.Artifact.VersionId, binding.ArtifactDefinitionVersionId);
        Assert.Equal(f.Recipe.ArtimationVersionId, binding.ArtimationVersionId);
        Assert.Equal(f.Recipe.Fingerprint, binding.RecipeFingerprint);
        Assert.Equal(f.Recipe.ExecutablePlanFingerprint, job.ExecutablePlanFingerprint);
        Assert.Equal(f.Connection.Fingerprint, binding.ConnectionFingerprint);
        Assert.Equal(binding.Id, receipt.ExecutionBindingId); Assert.Equal(binding.Id, job.ExecutionBindingId);
        Assert.Equal(binding.ExecutionId, job.ExecutionId); Assert.Equal(binding.CorrelationId, job.CorrelationId);
        Assert.Equal(binding.BindingFingerprint, job.BindingFingerprint); Assert.NotEqual(Guid.Empty, binding.ExecutionId);
        Assert.Equal("Manual", receipt.OperationKind); Assert.Null(receipt.ParentJobId);
        var audit = await f.Db.ArtimationAuditEvents.AsNoTracking().SingleAsync(value => value.EventType == "artimation.run.admitted");
        Assert.Equal(f.Target, audit.TargetOrganizationId); Assert.Equal(f.Current.UserId, audit.UserId);
        Assert.Contains(receipt.Id.ToString(), audit.MetadataJson);
        Assert.DoesNotContain(ArtimationApprovedSourceFixture.Credential, audit.MetadataJson);
    }

    [Fact]
    public async Task Provider_recipe_is_resolved_in_its_owner_database_without_changing_target_connection_or_execution()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync(provider: true);
        var result = await f.Service.AdmitManualAsync(f.Db, f.Target, f.Command, f.Current);
        var binding = await f.Db.ArtimationExecutionBindings.SingleAsync();
        Assert.Equal(new[] { f.Owner }, f.RecipeScopeTargets);
        Assert.Equal(f.Owner, binding.RecipeOwnerOrganizationId); Assert.Equal("Provider", binding.RecipeSourceType);
        Assert.Equal(f.Target, binding.TargetOrganizationId); Assert.Equal(f.Connection.ConnectionId, binding.ConnectionId);
        Assert.Equal(f.Target, result.Job.TargetOrganizationId); Assert.Empty(f.RecipeDb.ArtimationJobs);
        Assert.Empty(f.RecipeDb.ArtimationRunAdmissions);
    }

    [Fact]
    public async Task Delegated_admission_preserves_actor_target_and_grant_in_receipt_binding_and_audit()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var current = f.Current with { ActorOrganizationId = Guid.NewGuid(), AccessPath = AccessPath.ProviderDelegated,
            AccessGrantId = Guid.NewGuid(), Designation = AccessDesignation.Consultant };
        await f.Service.AdmitManualAsync(f.Db, f.Target, f.Command, current);
        var receipt = await f.Db.ArtimationRunAdmissions.SingleAsync();
        var binding = await f.Db.ArtimationExecutionBindings.SingleAsync();
        Assert.Equal(current.ActorOrganizationId, receipt.ActorOrganizationId); Assert.Equal(f.Target, receipt.TargetOrganizationId);
        Assert.Equal(current.AccessGrantId, receipt.AccessGrantId); Assert.Equal("Consultant", receipt.Designation);
        Assert.Equal(current.AccessGrantId, binding.AccessGrantId); Assert.Equal(current.ActorOrganizationId, binding.ActorOrganizationId);
    }

    [Fact]
    public async Task Restart_replay_normalizes_key_and_default_policy_without_new_execution_or_audit()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var first = await f.Service.AdmitManualAsync(f.Db, f.Target, f.Command with { IdempotencyKey = "  replay-key  " }, f.Current);
        var auditCount = await f.Db.ArtimationAuditEvents.CountAsync();
        await using var restart = f.Source.Open();
        var replay = await f.Service.AdmitManualAsync(restart, f.Target, f.Command with { IdempotencyKey = "replay-key" }, f.Current);
        Assert.True(replay.WasReplay); Assert.Equal(first.AdmissionId, replay.AdmissionId);
        Assert.Equal(first.Job.Id, replay.Job.Id); Assert.Equal(first.Job.ExecutionId, replay.Job.ExecutionId);
        Assert.Equal(auditCount, await restart.ArtimationAuditEvents.CountAsync());
        Assert.Single(restart.ArtimationRunAdmissions); Assert.Single(restart.ArtimationExecutionBindings);
        Assert.Single(restart.ArtimationJobs); Assert.False(restart.ChangeTracker.HasChanges());
    }

    [Theory]
    [InlineData("user")]
    [InlineData("actor-grant")]
    [InlineData("timeout")]
    [InlineData("attempts")]
    public async Task Same_key_with_changed_authority_or_normalized_policy_conflicts_without_orphans(string change)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        await f.Service.AdmitManualAsync(f.Db, f.Target, f.Command, f.Current);
        var auditCount = await f.Db.ArtimationAuditEvents.CountAsync();
        var current = change == "user" ? f.Current with { UserId = Guid.NewGuid() } : change == "actor-grant"
            ? f.Current with { ActorOrganizationId = Guid.NewGuid(), AccessPath = AccessPath.ProviderDelegated, AccessGrantId = Guid.NewGuid() } : f.Current;
        var command = change == "timeout" ? f.Command with { TimeoutSeconds = 121 } : change == "attempts"
            ? f.Command with { MaxAttempts = 4 } : f.Command;
        var failure = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => f.Service.AdmitManualAsync(f.Db, f.Target, command, current));
        Assert.Equal(409, failure.StatusCode); Assert.Equal("artimation.run.idempotency_conflict", failure.Code);
        Assert.Single(f.Db.ArtimationJobs); Assert.Single(f.Db.ArtimationExecutionBindings); Assert.Single(f.Db.ArtimationRunAdmissions);
        Assert.Equal(auditCount, await f.Db.ArtimationAuditEvents.CountAsync()); Assert.False(f.Db.ChangeTracker.HasChanges());
    }

    [Theory]
    [InlineData("source-token")]
    [InlineData("source-disabled")]
    [InlineData("idp-disabled")]
    [InlineData("anchor-disabled")]
    public async Task Replay_requires_fresh_live_source_authority_and_preserves_old_history_after_revocation(string change)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var first = await f.Service.AdmitManualAsync(f.Db, f.Target, f.Command, f.Current);
        var auditCount = await f.Db.ArtimationAuditEvents.CountAsync();
        await f.Source.RevokeAsync(change);
        auditCount = await f.Db.ArtimationAuditEvents.CountAsync();
        await Assert.ThrowsAnyAsync<ArtimationPolicyException>(() => f.Service.AdmitManualAsync(f.Db, f.Target, f.Command, f.Current));
        var receipt = await f.Db.ArtimationRunAdmissions.AsNoTracking().SingleAsync();
        Assert.Equal(first.AdmissionId, receipt.Id); Assert.Single(f.Db.ArtimationJobs);
        Assert.Equal(auditCount, await f.Db.ArtimationAuditEvents.CountAsync());
    }

    [Theory]
    [InlineData("artifact")]
    [InlineData("artifact-version")]
    [InlineData("connection")]
    [InlineData("connection-version")]
    public async Task Unknown_or_foreign_selection_cannot_create_target_records(string selection)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var command = selection switch
        {
            "artifact" => f.Command with { ArtifactDefinitionId = Guid.NewGuid() },
            "artifact-version" => f.Command with { ArtifactDefinitionVersionId = Guid.NewGuid() },
            "connection" => f.Command with { ConnectionId = Guid.NewGuid() },
            _ => f.Command with { ConnectionVersionId = Guid.NewGuid() }
        };
        await Assert.ThrowsAsync<ArtimationNotFoundException>(() => f.Service.AdmitManualAsync(f.Db, f.Target, command, f.Current));
        Assert.Empty(f.Db.ArtimationRunAdmissions); Assert.Empty(f.Db.ArtimationExecutionBindings); Assert.Empty(f.Db.ArtimationJobs);
    }

    [Theory]
    [InlineData("artifact")]
    [InlineData("recipe")]
    public async Task Retired_publication_denies_new_admission_without_target_records(string publication)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        if (publication == "artifact")
            (await f.Db.Set<ArtifactDefinition>().SingleAsync()).Status = "Retired";
        else (await f.RecipeDb.ArtimationDefinitions.SingleAsync()).Status = "Retired";
        await f.Db.SaveChangesAsync(); f.Db.ChangeTracker.Clear();
        if (publication == "artifact")
        {
            var failure = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => f.Service.AdmitManualAsync(f.Db, f.Target, f.Command, f.Current));
            Assert.Equal(409, failure.StatusCode); Assert.Equal("artimation.run.artifact.invalid", failure.Code);
        }
        else
        {
            var failure = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => f.Service.AdmitManualAsync(f.Db, f.Target, f.Command, f.Current));
            Assert.Equal(409, failure.StatusCode); Assert.Equal("artimation.run.recipe.invalid", failure.Code);
        }
        Assert.Empty(f.Db.ArtimationRunAdmissions); Assert.Empty(f.Db.ArtimationExecutionBindings); Assert.Empty(f.Db.ArtimationJobs);
    }

    [Fact]
    public async Task Existing_published_recipe_remains_usable_while_a_new_draft_exists()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var definition = await f.RecipeDb.ArtimationDefinitions.SingleAsync();
        await new ArtimationRecipeTenantService(f.RecipeDb).SaveDraftAsync(new(definition.Id, definition.ConcurrencyToken,
            f.RecipeDraft with { Name = "Unpublished edit" }, f.RecipeActor));
        f.Db.ChangeTracker.Clear();
        var result = await f.Service.AdmitManualAsync(f.Db, f.Target, f.Command, f.Current);
        Assert.False(result.WasReplay); Assert.Equal(f.Recipe.ArtimationVersionId, (await f.Db.ArtimationExecutionBindings.SingleAsync()).ArtimationVersionId);
    }

    [Fact]
    public async Task Dirty_caller_unit_of_work_is_rejected_without_clearing_or_saving_caller_changes()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var caller = new Assessment { Name = "Unsaved caller work" }; f.Db.Assessments.Add(caller);
        var failure = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => f.Service.AdmitManualAsync(f.Db, f.Target, f.Command, f.Current));
        Assert.Equal("artimation.run.unit_of_work_dirty", failure.Code); Assert.Equal(EntityState.Added, f.Db.Entry(caller).State);
        await using var independent = f.Source.Open(); Assert.Empty(independent.Assessments);
        Assert.Empty(independent.ArtimationRunAdmissions); Assert.Empty(independent.ArtimationJobs);
    }

    [Theory]
    [InlineData("update")]
    [InlineData("delete")]
    public async Task Admission_receipts_are_append_only(string mutation)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        await f.Service.AdmitManualAsync(f.Db, f.Target, f.Command, f.Current);
        var receipt = await f.Db.ArtimationRunAdmissions.SingleAsync();
        if (mutation == "delete") f.Db.ArtimationRunAdmissions.Remove(receipt); else receipt.RequestFingerprint = new string('f', 64);
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Db.SaveChangesAsync());
        await using var independent = f.Source.Open(); Assert.Single(independent.ArtimationRunAdmissions);
    }

    [Fact]
    public async Task Assessment_scoped_admission_pins_exact_requirement_and_context_in_all_records()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var assessment = await f.AddAssessmentAsync();
        await f.Service.AdmitManualAsync(f.Db, f.Target, f.Command with { AssessmentId = assessment }, f.Current with { AssessmentId = assessment });
        Assert.Equal(assessment, (await f.Db.ArtimationRunAdmissions.SingleAsync()).AssessmentId);
        Assert.Equal(assessment, (await f.Db.ArtimationExecutionBindings.SingleAsync()).AssessmentId);
        Assert.Equal(assessment, (await f.Db.ArtimationJobs.SingleAsync()).AssessmentId);
    }

    [Theory]
    [InlineData("foreign")]
    [InlineData("finalized")]
    [InlineData("artifact-version")]
    [InlineData("recipe-version")]
    public async Task Missing_read_only_or_changed_assessment_requirement_denies_without_orphans(string change)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var assessment = await f.AddAssessmentAsync(change);
        if (change == "foreign") assessment = Guid.NewGuid();
        if (change == "foreign")
            await Assert.ThrowsAsync<ArtimationNotFoundException>(() => f.Service.AdmitManualAsync(f.Db, f.Target, f.Command with { AssessmentId = assessment }, f.Current));
        else
        {
            var failure = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => f.Service.AdmitManualAsync(f.Db, f.Target, f.Command with { AssessmentId = assessment }, f.Current));
            Assert.Equal(409, failure.StatusCode);
            Assert.Equal(change == "finalized" ? "artimation.run.assessment.read_only" : "artimation.run.assessment.requirement_mismatch", failure.Code);
        }
        Assert.Empty(f.Db.ArtimationRunAdmissions); Assert.Empty(f.Db.ArtimationExecutionBindings); Assert.Empty(f.Db.ArtimationJobs);
    }
}