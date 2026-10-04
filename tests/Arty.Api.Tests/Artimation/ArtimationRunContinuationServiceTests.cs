using System.Reflection;
using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunContinuationServiceTests
{
    [Fact]
    public async Task Supported_queued_cancellation_reruns_into_fresh_child_without_rewriting_any_parent_history()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var parent = await CancelledParentAsync(f);
        var snapshot = await ParentSnapshotAsync(f.Db, parent.Id);
        var result = await ContinueAsync(f, f.Db, parent, "Rerun", "rerun-fresh-child");
        await AssertFreshChildAsync(f, parent, result, "Rerun");
        Assert.Equal(snapshot, await ParentSnapshotAsync(f.Db, parent.Id));
    }

    [Fact]
    public async Task User_retry_does_not_revive_a_supported_cancelled_parent()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var parent = await CancelledParentAsync(f);
        await DeniedAsync(f, parent, "Retry", "artimation.run.parent.not_eligible");
    }

    [Fact]
    public async Task Genuine_dispatcher_failure_can_be_user_retried_after_the_automatic_attempt_budget_is_exhausted()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var admitted = await f.Service.AdmitManualAsync(f.Db, f.Target, f.Command with { MaxAttempts = 1 }, f.Current);
        await using var control = f.Source.OpenControl();
        var registry = new ArtimationRunnerRegistryService(control);
        var runner = await registry.RegisterOrUpdateAsync(new(Guid.NewGuid(), ArtimationRunnerTypes.Web,
            ArtimationRunnerScopes.Hosted, null, ["Commercial"], "continuation.tests", new string('c', 64),
            ArtimationProtocol.CurrentVersion, 2));
        var dispatcher = new ArtimationDispatcherTenantService(registry,
            new ArtimationRunnerCapacityLeaseService(control), f.Source.Authority);
        var lease = Assert.IsType<ArtimationDispatchLease>(await dispatcher.ClaimNextAsync(f.Db, f.Target, runner.RunnerInstanceId));
        Assert.Equal(admitted.Job.Id, lease.JobId);
        await dispatcher.StartAsync(f.Db, lease.JobId, lease.AttemptId, lease.RunnerInstanceId, lease.LeaseToken);
        var parent = await dispatcher.CompleteAsync(f.Db, lease.JobId, lease.AttemptId, lease.RunnerInstanceId,
            lease.LeaseToken, new(false, false, "test.failure", "Governed fixture failure."));
        Assert.Equal(ArtimationJobStates.Failed, parent.State);
        Assert.False((await f.Db.ArtimationJobAttempts.AsNoTracking().SingleAsync()).Retryable);
        f.Db.ChangeTracker.Clear();
        var snapshot = await ParentSnapshotAsync(f.Db, parent.Id);
        var child = await ContinueAsync(f, f.Db, parent, "Retry", "retry-exhausted-budget");
        await AssertFreshChildAsync(f, parent, child, "Retry");
        Assert.Equal(snapshot, await ParentSnapshotAsync(f.Db, parent.Id)); Assert.Equal(1, child.Job.MaxAttempts);
    }

    [Fact]
    public async Task Restart_replay_returns_one_child_execution_without_new_parent_or_child_audits()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var parent = await CancelledParentAsync(f);
        var first = await ContinueAsync(f, f.Db, parent, "Rerun", "  rerun-restart-key  ");
        var snapshot = await ParentSnapshotAsync(f.Db, parent.Id);
        var audits = await f.Db.ArtimationAuditEvents.CountAsync();
        await using var restart = f.Source.Open();
        var replay = await ContinueAsync(f, restart, parent, "Rerun", "rerun-restart-key");
        Assert.True(replay.WasReplay); Assert.Equal(first.AdmissionId, replay.AdmissionId);
        Assert.Equal(first.Job.Id, replay.Job.Id); Assert.Equal(first.Job.ExecutionId, replay.Job.ExecutionId);
        Assert.Equal(audits, await restart.ArtimationAuditEvents.CountAsync());
        Assert.Equal(2, await restart.ArtimationJobs.CountAsync()); Assert.Equal(2, await restart.ArtimationRunAdmissions.CountAsync());
        Assert.Equal(2, await restart.ArtimationExecutionBindings.CountAsync());
        Assert.Equal(snapshot, await ParentSnapshotAsync(restart, parent.Id)); Assert.False(restart.ChangeTracker.HasChanges());
    }

    [Fact]
    public async Task Current_delegated_human_authorizes_the_child_without_changing_the_historical_direct_parent_actor()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var parent = await CancelledParentAsync(f);
        var snapshot = await ParentSnapshotAsync(f.Db, parent.Id);
        var current = Current(f) with { UserId = Guid.NewGuid(), ActorOrganizationId = Guid.NewGuid(),
            AccessPath = AccessPath.ProviderDelegated, AccessGrantId = Guid.NewGuid(), Designation = AccessDesignation.Consultant };
        var child = await ContinueAsync(f, f.Db, parent, "Rerun", "rerun-new-human-grant", current);
        var binding = await f.Db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(value => value.Id == child.Job.ExecutionBindingId);
        var receipt = await f.Db.ArtimationRunAdmissions.AsNoTracking().SingleAsync(value => value.Id == child.AdmissionId);
        Assert.Equal(current.UserId, binding.RequestedByUserId); Assert.Equal(current.ActorOrganizationId, binding.ActorOrganizationId);
        Assert.Equal(current.AccessGrantId, binding.AccessGrantId); Assert.Equal(f.Target, binding.TargetOrganizationId);
        Assert.Equal("Consultant", receipt.Designation); Assert.Equal(current.UserId, receipt.RequestedByUserId);
        Assert.Equal(current.AccessGrantId, receipt.AccessGrantId); Assert.Equal(current.ActorOrganizationId, receipt.ActorOrganizationId);
        var audit = await f.Db.ArtimationAuditEvents.AsNoTracking().SingleAsync(value =>
            value.ExecutionBindingId == child.Job.ExecutionBindingId && value.EventType == "artimation.run.admitted");
        Assert.Equal(current.UserId, audit.UserId); Assert.Equal(current.AccessGrantId, audit.AccessGrantId);
        Assert.Equal(snapshot, await ParentSnapshotAsync(f.Db, parent.Id));
    }

    [Theory]
    [InlineData("user")]
    [InlineData("grant")]
    public async Task Same_continuation_key_with_changed_human_authority_conflicts_without_an_orphan_child(string change)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var parent = await CancelledParentAsync(f);
        var current = Current(f) with { ActorOrganizationId = Guid.NewGuid(), AccessPath = AccessPath.ProviderDelegated, AccessGrantId = Guid.NewGuid() };
        await ContinueAsync(f, f.Db, parent, "Rerun", "rerun-authority-key", current);
        var changed = change == "user" ? current with { UserId = Guid.NewGuid() } : current with { AccessGrantId = Guid.NewGuid() };
        await DeniedAsync(f, parent, "Rerun", "artimation.run.idempotency_conflict", "rerun-authority-key", changed);
        Assert.Equal(2, await f.Db.ArtimationJobs.CountAsync());
    }

    [Fact]
    public async Task A_rerun_chain_records_each_immediate_parent_and_never_copies_an_ancestor_attempt()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var original = await CancelledParentAsync(f);
        var first = await ContinueAsync(f, f.Db, original, "Rerun", "rerun-chain-first");
        var firstTerminal = await new ArtimationJobTenantService(f.Source.Authority).CancelAsync(f.Db, f.Target,
            new(first.Job.Id, first.Job.ConcurrencyToken, f.Source.Actor));
        f.Db.ChangeTracker.Clear();
        var firstSnapshot = await ParentSnapshotAsync(f.Db, first.Job.Id);
        var second = await ContinueAsync(f, f.Db, firstTerminal, "Rerun", "rerun-chain-second");
        var receipts = await f.Db.ArtimationRunAdmissions.AsNoTracking().ToArrayAsync();
        Assert.Equal(original.Id, receipts.Single(value => value.Id == first.AdmissionId).ParentJobId);
        Assert.Equal(first.Job.Id, receipts.Single(value => value.Id == second.AdmissionId).ParentJobId);
        Assert.NotEqual(original.ExecutionId, second.Job.ExecutionId); Assert.NotEqual(first.Job.ExecutionId, second.Job.ExecutionId);
        Assert.Equal(firstSnapshot, await ParentSnapshotAsync(f.Db, first.Job.Id));
        Assert.Empty(f.Db.ArtimationJobAttempts); Assert.Equal(3, await f.Db.ArtimationJobs.CountAsync());
        await using var restart = f.Source.Open();
        var replay = await ContinueAsync(f, restart, firstTerminal, "Rerun", "rerun-chain-second");
        Assert.True(replay.WasReplay); Assert.Equal(second.AdmissionId, replay.AdmissionId);
    }

    [Fact]
    public async Task A_manual_admission_key_cannot_be_repurposed_for_a_rerun()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var parent = await CancelledParentAsync(f);
        await DeniedAsync(f, parent, "Rerun", "artimation.run.idempotency_conflict", f.Command.IdempotencyKey);
    }

    [Fact]
    public async Task One_key_cannot_select_two_different_completed_parents()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var firstParent = await CancelledParentAsync(f);
        var secondParent = await CancelledParentAsync(f, "manual-second-parent");
        await ContinueAsync(f, f.Db, firstParent, "Rerun", "rerun-exact-parent");
        await DeniedAsync(f, secondParent, "Rerun", "artimation.run.idempotency_conflict", "rerun-exact-parent");
        Assert.Equal(3, await f.Db.ArtimationJobs.CountAsync());
    }

    [Theory]
    [InlineData("Retry")]
    [InlineData("Rerun")]
    public async Task Unknown_parent_is_a_target_scoped_not_found_without_records(string operation)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var failure = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() =>
            ContinueIdAsync(f, f.Db, Guid.NewGuid(), Guid.NewGuid(), operation, "missing-parent-key", Current(f)));
        Assert.Equal(404, failure.StatusCode); Assert.Equal("artimation.run.parent.not_found", failure.Code);
        Assert.Empty(f.Db.ArtimationJobs); Assert.Empty(f.Db.ArtimationRunAdmissions); Assert.Empty(f.Db.ArtimationExecutionBindings);
    }

    [Theory]
    [InlineData("Retry")]
    [InlineData("Rerun")]
    public async Task A_genuine_parent_in_another_tenant_cannot_be_selected_from_this_target_database(string operation)
    {
        await using var first = await ArtimationManualAdmissionFixture.CreateAsync();
        await using var second = await ArtimationManualAdmissionFixture.CreateAsync();
        var parent = await CancelledParentAsync(first);
        var snapshot = await ParentSnapshotAsync(first.Db, parent.Id);
        var failure = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() =>
            ContinueIdAsync(second, second.Db, parent.Id, parent.ConcurrencyToken, operation, "foreign-parent-key", Current(second)));
        Assert.Equal(404, failure.StatusCode); Assert.Equal("artimation.run.parent.not_found", failure.Code);
        Assert.Empty(second.Db.ArtimationJobs); Assert.Empty(second.Db.ArtimationRunAdmissions); Assert.Empty(second.Db.ArtimationExecutionBindings);
        Assert.Equal(snapshot, await ParentSnapshotAsync(first.Db, parent.Id));
    }

    [Theory]
    [InlineData("Retry", ArtimationJobStates.Queued)]
    [InlineData("Retry", ArtimationJobStates.Dispatching)]
    [InlineData("Retry", ArtimationJobStates.Running)]
    [InlineData("Retry", ArtimationJobStates.ReviewPending)]
    [InlineData("Rerun", ArtimationJobStates.Queued)]
    [InlineData("Rerun", ArtimationJobStates.Dispatching)]
    [InlineData("Rerun", ArtimationJobStates.Running)]
    [InlineData("Rerun", ArtimationJobStates.ReviewPending)]
    public async Task Active_or_review_pending_parent_cannot_create_an_independent_child(string operation, string state)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var parent = await ImportedParentAsync(f, state);
        await DeniedAsync(f, parent, operation, "artimation.run.parent.not_eligible");
    }

    [Theory]
    [InlineData("Retry")]
    [InlineData("Rerun")]
    public async Task A_stale_parent_token_cannot_create_or_replay_a_child(string operation)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var parent = await ImportedParentAsync(f, ArtimationJobStates.Failed);
        var snapshot = await ParentSnapshotAsync(f.Db, parent.Id);
        var failure = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() =>
            ContinueIdAsync(f, f.Db, parent.Id, Guid.NewGuid(), operation, "stale-parent-key", Current(f)));
        Assert.Equal(409, failure.StatusCode); Assert.Equal("artimation.run.parent.concurrency_conflict", failure.Code);
        Assert.Single(f.Db.ArtimationJobs); Assert.Empty(f.Db.ArtimationRunAdmissions);
        Assert.Equal(snapshot, await ParentSnapshotAsync(f.Db, parent.Id));
    }

    [Theory]
    [InlineData("Retry")]
    [InlineData("Rerun")]
    public async Task An_empty_parent_token_is_invalid_before_staging(string operation)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var parent = await CancelledParentAsync(f);
        var failure = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() =>
            ContinueIdAsync(f, f.Db, parent.Id, Guid.Empty, operation, "empty-parent-token", Current(f)));
        Assert.Equal(400, failure.StatusCode); Assert.Equal("artimation.run.request.invalid", failure.Code);
        Assert.Single(f.Db.ArtimationJobs); Assert.Single(f.Db.ArtimationRunAdmissions);
    }

    [Fact]
    public async Task Caller_dirty_work_is_rejected_without_saving_or_discarding_it()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var parent = await CancelledParentAsync(f);
        var caller = new Assessment { Name = "Unsaved caller assessment" }; f.Db.Assessments.Add(caller);
        var failure = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() =>
            ContinueAsync(f, f.Db, parent, "Rerun", "dirty-continuation"));
        Assert.Equal("artimation.run.unit_of_work_dirty", failure.Code); Assert.Equal(EntityState.Added, f.Db.Entry(caller).State);
        await using var independent = f.Source.Open();
        Assert.Empty(independent.Assessments); Assert.Single(independent.ArtimationJobs);
    }

    [Fact]
    public async Task Rerun_preserves_the_server_selected_assessment_and_exact_requirement()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var assessment = await f.AddAssessmentAsync();
        var parent = await CancelledParentAsync(f, assessment: assessment);
        var child = await ContinueAsync(f, f.Db, parent, "Rerun", "assessment-rerun",
            Current(f) with { AssessmentId = assessment });
        Assert.Equal(assessment, child.Job.AssessmentId);
        Assert.Equal(assessment, (await f.Db.ArtimationRunAdmissions.SingleAsync(value => value.Id == child.AdmissionId)).AssessmentId);
        Assert.Equal(assessment, (await f.Db.ArtimationExecutionBindings.SingleAsync(value => value.Id == child.Job.ExecutionBindingId)).AssessmentId);
    }

    [Theory]
    [InlineData("source-token", false, "artimation.connection.source.not_current")]
    [InlineData("source-token", true, "artimation.connection.source.not_current")]
    [InlineData("idp-disabled", false, "artimation.connection.source.not_current")]
    [InlineData("idp-disabled", true, "artimation.connection.source.not_current")]
    [InlineData("anchor-disabled", false, "artimation.connection.execution.invalid")]
    [InlineData("anchor-disabled", true, "artimation.connection.execution.invalid")]
    public async Task New_admission_and_restart_replay_require_live_source_and_identity_authority(string revocation, bool replay, string code)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var parent = await CancelledParentAsync(f);
        ArtimationRunAdmissionResult? original = null;
        if (replay) original = await ContinueAsync(f, f.Db, parent, "Rerun", "live-source-rerun");
        await f.Source.RevokeAsync(revocation);
        var snapshot = await ParentSnapshotAsync(f.Db, parent.Id);
        var jobs = await f.Db.ArtimationJobs.CountAsync(); var bindings = await f.Db.ArtimationExecutionBindings.CountAsync();
        var receipts = await f.Db.ArtimationRunAdmissions.CountAsync(); var audits = await f.Db.ArtimationAuditEvents.CountAsync();
        await using var restart = f.Source.Open();
        var failure = await Assert.ThrowsAsync<ArtimationPolicyException>(() =>
            ContinueAsync(f, restart, parent, "Rerun", "live-source-rerun"));
        Assert.Equal(code, failure.Code);
        Assert.Equal(jobs, await restart.ArtimationJobs.CountAsync()); Assert.Equal(bindings, await restart.ArtimationExecutionBindings.CountAsync());
        Assert.Equal(receipts, await restart.ArtimationRunAdmissions.CountAsync()); Assert.Equal(audits, await restart.ArtimationAuditEvents.CountAsync());
        Assert.Equal(snapshot, await ParentSnapshotAsync(restart, parent.Id));
        if (original is not null)
            Assert.Equal(original.Job.Id, (await restart.ArtimationRunAdmissions.SingleAsync(value => value.Id == original.AdmissionId)).JobId);
    }

    [Theory]
    [InlineData("Retry", ArtimationJobStates.Failed)]
    [InlineData("Retry", ArtimationJobStates.TimedOut)]
    [InlineData("Rerun", ArtimationJobStates.Failed)]
    [InlineData("Rerun", ArtimationJobStates.TimedOut)]
    public async Task Trusted_initial_terminal_parent_without_a_receipt_requires_verified_pins_and_creates_fresh_lineage(string operation, string state)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var parent = await ImportedParentAsync(f, state);
        var snapshot = await ParentSnapshotAsync(f.Db, parent.Id);
        var result = await ContinueAsync(f, f.Db, parent, operation, "legacy-terminal-child");
        await AssertFreshChildAsync(f, parent, result, operation);
        Assert.Single(f.Db.ArtimationRunAdmissions); Assert.Equal(snapshot, await ParentSnapshotAsync(f.Db, parent.Id));
    }

    [Theory]
    [InlineData("Retry", ArtimationInvocationStates.Running)]
    [InlineData("Retry", ArtimationInvocationStates.InDoubt)]
    [InlineData("Rerun", ArtimationInvocationStates.Running)]
    [InlineData("Rerun", ArtimationInvocationStates.InDoubt)]
    public async Task A_terminal_parent_with_unknown_side_effect_outcome_cannot_admit_a_child(string operation, string state)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var parent = await ImportedParentAsync(f, ArtimationJobStates.Failed);
        await AddJournalAsync(f, parent, state);
        await DeniedAsync(f, parent, operation, "artimation.run.parent.unsettled");
    }

    [Fact]
    public async Task Committed_browser_observation_denies_retry_but_fresh_rerun_never_copies_the_parent_journal()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var parent = await ImportedParentAsync(f, ArtimationJobStates.Failed);
        await AddJournalAsync(f, parent, ArtimationInvocationStates.Succeeded);
        var snapshot = await ParentSnapshotAsync(f.Db, parent.Id);
        await DeniedAsync(f, parent, "Retry", "artimation.run.parent.browser_session_committed");
        var child = await ContinueAsync(f, f.Db, parent, "Rerun", "fresh-browser-rerun");
        await AssertFreshChildAsync(f, parent, child, "Rerun");
        Assert.Empty(await f.Db.ArtimationActionInvocations.Where(value => value.JobId == child.Job.Id).ToArrayAsync());
        Assert.Equal(snapshot, await ParentSnapshotAsync(f.Db, parent.Id));
    }

    [Theory]
    [InlineData(ArtimationAttemptStates.Running)]
    [InlineData(ArtimationAttemptStates.Dispatching)]
    [InlineData(ArtimationAttemptStates.ReviewPending)]
    [InlineData("Unknown")]
    public async Task Terminal_parent_with_an_active_suspended_or_unknown_attempt_is_unsettled(string attemptState)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var parent = await ImportedParentAsync(f, ArtimationJobStates.Failed, attemptState: attemptState);
        await DeniedAsync(f, parent, "Rerun", "artimation.run.parent.unsettled");
    }

    [Theory]
    [InlineData("binding")]
    [InlineData("plan")]
    [InlineData("partial-legacy-runtime")]
    public async Task Initially_imported_parent_with_inconsistent_binding_plan_or_runtime_seal_fails_closed(string corruption)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var parent = await ImportedParentAsync(f, ArtimationJobStates.Failed, mutation: job =>
        {
            switch (corruption)
            {
                case "binding": job.BindingFingerprint = new string('f', 64); break;
                case "plan": job.ExecutablePlanFingerprint = new string('e', 64); break;
                case "partial-legacy-runtime": job.InitialVariablesJson = "{}"; break;
            }
        });
        await DeniedAsync(f, parent, "Rerun", "artimation.run.parent.invalid");
    }

    [Fact]
    public async Task Child_parent_receipt_reconstruction_uses_immutable_ancestor_token_provenance_after_ancestor_refresh()
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var ancestor = await CancelledParentAsync(f);
        var first = await ContinueAsync(f, f.Db, ancestor, "Rerun", "ancestor-token-child");
        var parent = await new ArtimationJobTenantService(f.Source.Authority).CancelAsync(f.Db, f.Target,
            new(first.Job.Id, first.Job.ConcurrencyToken, f.Source.Actor));
        f.Db.ChangeTracker.Clear();
        var ancestorEntity = await f.Db.ArtimationJobs.SingleAsync(value => value.Id == ancestor.Id);
        // Terminal state and immutable pins stay fixed; its operational concurrency token may refresh.
        ancestorEntity.ConcurrencyToken = Guid.NewGuid();
        await f.Db.SaveChangesAsync(); f.Db.ChangeTracker.Clear();
        var snapshot = await ParentSnapshotAsync(f.Db, parent.Id);
        var child = await ContinueAsync(f, f.Db, parent, "Rerun", "ancestor-token-grandchild");
        await AssertFreshChildAsync(f, parent, child, "Rerun");
        Assert.Equal(snapshot, await ParentSnapshotAsync(f.Db, parent.Id));
        await using var restart = f.Source.Open();
        var replay = await ContinueAsync(f, restart, parent, "Rerun", "ancestor-token-grandchild");
        Assert.True(replay.WasReplay); Assert.Equal(child.AdmissionId, replay.AdmissionId);
        Assert.NotEqual(ancestor.ConcurrencyToken,
            (await restart.ArtimationJobs.AsNoTracking().SingleAsync(value => value.Id == ancestor.Id)).ConcurrencyToken);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Assessment_scope_denies_foreign_or_unscoped_parent_before_its_stale_token_response(bool hasOtherAssessment)
    {
        await using var f = await ArtimationManualAdmissionFixture.CreateAsync();
        var scopeAssessment = await f.AddAssessmentAsync();
        Guid? parentAssessment = hasOtherAssessment ? await f.AddAssessmentAsync() : null;
        var parent = await CancelledParentAsync(f, assessment: parentAssessment);
        var snapshot = await ParentSnapshotAsync(f.Db, parent.Id);
        var current = Current(f) with { AssessmentId = scopeAssessment };
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => ContinueIdAsync(f, f.Db, parent.Id,
            Guid.NewGuid(), "Rerun", "outside-assessment-scope", current));
        await using var restart = f.Source.Open();
        Assert.Single(restart.ArtimationJobs); Assert.Single(restart.ArtimationExecutionBindings);
        Assert.Single(restart.ArtimationRunAdmissions); Assert.Equal(snapshot, await ParentSnapshotAsync(restart, parent.Id));
        Assert.False(f.Db.ChangeTracker.HasChanges());
    }
    private static ActiveSecurityContext Current(ArtimationManualAdmissionFixture f) => f.Current with
    {
        Permissions = new HashSet<string>(f.Current.Permissions.Concat([P.Runs.View, P.Runs.Retry, P.Runs.Rerun]), StringComparer.Ordinal)
    };
    private static Task<ArtimationRunAdmissionResult> ContinueAsync(ArtimationManualAdmissionFixture f, TenantDbContext db,
        ArtimationJobState parent, string operation, string key, ActiveSecurityContext? current = null) =>
        ContinueIdAsync(f, db, parent.Id, parent.ConcurrencyToken, operation, key, current ?? Current(f));
    private static Task<ArtimationRunAdmissionResult> ContinueIdAsync(ArtimationManualAdmissionFixture f, TenantDbContext db,
        Guid parentId, Guid token, string operation, string key, ActiveSecurityContext current) => operation == "Retry"
        ? f.Service.AdmitRetryAsync(db, f.Target, new(parentId, token, key), current)
        : f.Service.AdmitRerunAsync(db, f.Target, new(parentId, token, key), current);

    private static async Task<ArtimationJobState> CancelledParentAsync(ArtimationManualAdmissionFixture f,
        string? key = null, Guid? assessment = null)
    {
        var parent = await f.Service.AdmitManualAsync(f.Db, f.Target,
            f.Command with { IdempotencyKey = key ?? f.Command.IdempotencyKey, AssessmentId = assessment, MaxAttempts = 1 }, f.Current);
        var cancelled = await new ArtimationJobTenantService(f.Source.Authority).CancelAsync(f.Db, f.Target,
            new(parent.Job.Id, parent.Job.ConcurrencyToken, f.Source.Actor));
        Assert.Equal(ArtimationJobStates.Cancelled, cancelled.State); Assert.NotNull(cancelled.CompletedAtUtc);
        f.Db.ChangeTracker.Clear(); return cancelled;
    }

    private static async Task DeniedAsync(ArtimationManualAdmissionFixture f, ArtimationJobState parent,
        string operation, string code, string key = "denied-continuation", ActiveSecurityContext? current = null)
    {
        var snapshot = await ParentSnapshotAsync(f.Db, parent.Id);
        var jobs = await f.Db.ArtimationJobs.CountAsync(); var bindings = await f.Db.ArtimationExecutionBindings.CountAsync();
        var receipts = await f.Db.ArtimationRunAdmissions.CountAsync(); var audits = await f.Db.ArtimationAuditEvents.CountAsync();
        var failure = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() =>
            ContinueAsync(f, f.Db, parent, operation, key, current));
        Assert.Equal(409, failure.StatusCode); Assert.Equal(code, failure.Code);
        await using var independent = f.Source.Open();
        Assert.Equal(jobs, await independent.ArtimationJobs.CountAsync()); Assert.Equal(bindings, await independent.ArtimationExecutionBindings.CountAsync());
        Assert.Equal(receipts, await independent.ArtimationRunAdmissions.CountAsync()); Assert.Equal(audits, await independent.ArtimationAuditEvents.CountAsync());
        Assert.Equal(snapshot, await ParentSnapshotAsync(independent, parent.Id)); Assert.False(f.Db.ChangeTracker.HasChanges());
    }

    private static async Task AssertFreshChildAsync(ArtimationManualAdmissionFixture f, ArtimationJobState parent,
        ArtimationRunAdmissionResult result, string operation)
    {
        await using var independent = f.Source.Open();
        var parentJob = await independent.ArtimationJobs.AsNoTracking().SingleAsync(value => value.Id == parent.Id);
        var child = await independent.ArtimationJobs.AsNoTracking().SingleAsync(value => value.Id == result.Job.Id);
        var parentBinding = await independent.ArtimationExecutionBindings.AsNoTracking().SingleAsync(value => value.Id == parent.ExecutionBindingId);
        var binding = await independent.ArtimationExecutionBindings.AsNoTracking().SingleAsync(value => value.Id == child.ExecutionBindingId);
        var receipt = await independent.ArtimationRunAdmissions.AsNoTracking().SingleAsync(value => value.Id == result.AdmissionId);
        Assert.False(result.WasReplay); Assert.NotEqual(parent.Id, child.Id);
        Assert.NotEqual(parent.ExecutionId, child.ExecutionId); Assert.NotEqual(parent.CorrelationId, child.CorrelationId);
        Assert.NotEqual(parent.ExecutionBindingId, binding.Id); Assert.NotEqual(parentBinding.BindingFingerprint, binding.BindingFingerprint);
        Assert.Equal(operation, receipt.OperationKind); Assert.Equal(parent.Id, receipt.ParentJobId);
        Assert.Equal(child.Id, receipt.JobId); Assert.Equal(binding.Id, receipt.ExecutionBindingId);
        Assert.Equal(f.Target, receipt.TargetOrganizationId); Assert.Equal(f.Target, child.TargetOrganizationId);
        Assert.Equal(ArtimationJobStates.Queued, child.State); Assert.Equal(0, child.AttemptCount);
        Assert.Null(child.StartedAtUtc); Assert.Null(child.CompletedAtUtc); Assert.Null(child.CancellationRequestedAtUtc);
        Assert.Null(child.CancellationRequestedByUserId); Assert.NotNull(child.NextAttemptAtUtc);
        Assert.Equal(parentJob.MaxAttempts, child.MaxAttempts); Assert.Equal(parentJob.TimeoutSeconds, child.TimeoutSeconds);
        Assert.Equal(parentJob.RetryBaseDelaySeconds, child.RetryBaseDelaySeconds);
        Assert.Equal(parentJob.ExecutablePlanJson, child.ExecutablePlanJson);
        Assert.Equal(parentJob.ExecutablePlanFingerprint, child.ExecutablePlanFingerprint);
        Assert.Equal(parentJob.SchedulingContractVersion, child.SchedulingContractVersion);
        Assert.Equal(parentJob.SchedulingLimitsJson, child.SchedulingLimitsJson);
        Assert.Equal(parentJob.InitialVariablesJson, child.InitialVariablesJson);
        Assert.Equal(parentJob.ExecutionContractFingerprint, child.ExecutionContractFingerprint);
        Assert.Equal(parentJob.RuntimeContextFingerprint, child.RuntimeContextFingerprint);
        Assert.Equal(parentBinding.ArtifactDefinitionId, binding.ArtifactDefinitionId);
        Assert.Equal(parentBinding.ArtifactDefinitionVersionId, binding.ArtifactDefinitionVersionId);
        Assert.Equal(parentBinding.ArtifactDefinitionFingerprint, binding.ArtifactDefinitionFingerprint);
        Assert.Equal(parentBinding.ArtimationDefinitionId, binding.ArtimationDefinitionId);
        Assert.Equal(parentBinding.ArtimationVersionId, binding.ArtimationVersionId);
        Assert.Equal(parentBinding.ConnectionId, binding.ConnectionId); Assert.Equal(parentBinding.ConnectionVersionId, binding.ConnectionVersionId);
        Assert.Equal(parentBinding.ConnectionFingerprint, binding.ConnectionFingerprint);
        Assert.Empty(await independent.ArtimationJobAttempts.Where(value => value.JobId == child.Id).ToArrayAsync());
        Assert.Empty(await independent.ArtimationActionInvocations.Where(value => value.JobId == child.Id).ToArrayAsync());
        Assert.Empty(await independent.ArtimationHumanReviewRequests.Where(value => value.JobId == child.Id).ToArrayAsync());
        Assert.Empty(await independent.ArtimationEvidenceMaterializations.Where(value => value.JobId == child.Id).ToArrayAsync());
        var transition = await independent.ArtimationJobTransitions.SingleAsync(value => value.JobId == child.Id);
        Assert.Null(transition.FromState); Assert.Equal(ArtimationJobStates.Queued, transition.ToState);
        Assert.Equal(1, transition.SequenceNumber); Assert.Null(transition.AttemptId);
        var nodes = await independent.ArtimationJobNodeStates.Where(value => value.JobId == child.Id).ToArrayAsync();
        Assert.NotEmpty(nodes);
        foreach (var node in nodes)
        {
            Assert.Equal(0, node.ExecutionCount); Assert.Equal(0, node.RetryCount); Assert.Equal(0, node.IterationCount);
            Assert.Null(node.LastAttemptId); Assert.Equal("{}", node.CheckpointJson);
        }
        var audit = await independent.ArtimationAuditEvents.SingleAsync(value =>
            value.ExecutionBindingId == child.ExecutionBindingId && value.EventType == "artimation.run.admitted");
        Assert.Contains(parent.Id.ToString(), audit.MetadataJson); Assert.Contains(operation, audit.MetadataJson);
        Assert.DoesNotContain(ArtimationApprovedSourceFixture.Credential, audit.MetadataJson);
    }

    private static async Task<ArtimationJobState> ImportedParentAsync(ArtimationManualAdmissionFixture f,
        string state, Action<ArtimationJob>? mutation = null, string? attemptState = null)
    {
        // Explicit trusted historical import: public binding creation verifies real published authority.
        // All new job/attempt/transition rows are Added in their initial state; old terminal history is never changed.
        var bindingState = await new ArtimationExecutionBindingTenantService(f.Db, f.Source.Authority).CreateAsync(
            new(Guid.NewGuid(), Guid.NewGuid(), f.Target, null, f.Artifact.ArtifactDefinitionId,
                f.Artifact.VersionId, f.Connection.ConnectionId, f.Connection.ConnectionVersionId, f.Recipe, f.Source.Actor));
        var binding = await f.Db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(value => value.Id == bindingState.Id);
        var now = DateTime.UtcNow;
        var terminal = ArtimationJobStates.IsTerminal(state);
        var job = new ArtimationJob
        {
            ExecutionBindingId = binding.Id, ExecutionId = binding.ExecutionId, CorrelationId = binding.CorrelationId,
            TargetOrganizationId = f.Target, BindingFingerprint = binding.BindingFingerprint,
            IdempotencyKey = "trusted-parent-" + Guid.NewGuid().ToString("N"),
            RunnerType = binding.RunnerType, CloudEnvironment = binding.CloudEnvironment,
            ExecutablePlanSchemaVersion = binding.ExecutablePlanSchemaVersion, ExecutablePlanJson = binding.ExecutablePlanJson,
            ExecutablePlanFingerprint = binding.ExecutablePlanFingerprint, WorkflowCompatibilityMode = binding.WorkflowCompatibilityMode,
            MaxAttempts = 1, RetryBaseDelaySeconds = 30, TimeoutSeconds = 120, State = state,
            CreatedAtUtc = now.AddSeconds(-3), QueuedAtUtc = now.AddSeconds(-3),
            StartedAtUtc = terminal ? now.AddSeconds(-2) : null, CompletedAtUtc = terminal ? now : null,
            AttemptCount = terminal ? 1 : 0, NextAttemptAtUtc = terminal ? null : now
        };
        mutation?.Invoke(job);
        f.Db.ArtimationJobs.Add(job);
        f.Db.ArtimationJobTransitions.Add(new() { JobId = job.Id, SequenceNumber = 1,
            ToState = state, ReasonCode = "test.trusted_parent.imported", OccurredAtUtc = now });
        if (terminal)
            f.Db.ArtimationJobAttempts.Add(new()
            {
                JobId = job.Id, AttemptNumber = 1, RunnerInstanceId = Guid.NewGuid(),
                RunnerApplicationVersion = "trusted.fixture", RunnerBuildSha256 = new string('a', 64),
                State = attemptState ?? state, LeaseToken = Guid.NewGuid(), LeaseAcquiredAtUtc = now.AddSeconds(-3),
                LeaseExpiresAtUtc = now.AddSeconds(30), StartedAtUtc = now.AddSeconds(-2),
                CompletedAtUtc = attemptState is ArtimationAttemptStates.Running or ArtimationAttemptStates.Dispatching ? null : now,
                Retryable = false
            });
        Assert.Equal(EntityState.Added, f.Db.Entry(job).State);
        await f.Db.SaveChangesAsync(); f.Db.ChangeTracker.Clear();
        return await new ArtimationJobTenantService(f.Source.Authority).GetAsync(f.Db, f.Target, job.Id, f.Source.Actor);
    }

    private static async Task AddJournalAsync(ArtimationManualAdmissionFixture f, ArtimationJobState parent, string state)
    {
        // Test-owned imported observation follows the actual append-only start/outcome event guard.
        var attempt = await f.Db.ArtimationJobAttempts.AsNoTracking().SingleAsync(value => value.JobId == parent.Id);
        var invocation = new ArtimationActionInvocation
        {
            JobId = parent.Id, AttemptId = attempt.Id, InvocationKey = "imported-browser-observation",
            FramePath = "root", NodeId = "legacy-root", ActionType = "browser.wait", ActionVersion = 1,
            PlanFingerprint = f.Recipe.ExecutablePlanFingerprint!, InputFingerprint = new string('b', 64),
            InputsJson = "{}", StartedAtUtc = DateTime.UtcNow
        };
        f.Db.ArtimationActionInvocations.Add(invocation);
        f.Db.ArtimationInvocationEvents.Add(new() { InvocationId = invocation.Id, AttemptId = attempt.Id,
            SequenceNumber = 1, State = ArtimationInvocationStates.Running, OccurredAtUtc = invocation.StartedAtUtc });
        await f.Db.SaveChangesAsync();
        if (state != ArtimationInvocationStates.Running)
        {
            invocation.State = state; invocation.CompletedAtUtc = DateTime.UtcNow;
            invocation.ConcurrencyToken = Guid.NewGuid();
            if (state == ArtimationInvocationStates.Succeeded)
            {
                invocation.OutputsJson = "{}"; invocation.OutcomeFingerprint = ArtimationFingerprint.ComputeObject(new { Outputs = "{}" });
            }
            f.Db.ArtimationInvocationEvents.Add(new() { InvocationId = invocation.Id, AttemptId = attempt.Id,
                SequenceNumber = 2, State = state, OutcomeFingerprint = invocation.OutcomeFingerprint,
                OccurredAtUtc = invocation.CompletedAtUtc.Value });
            await f.Db.SaveChangesAsync();
        }
        f.Db.ChangeTracker.Clear();
    }

    private static async Task<string> ParentSnapshotAsync(TenantDbContext db, Guid parentId)
    {
        var job = await db.ArtimationJobs.AsNoTracking().SingleAsync(value => value.Id == parentId);
        var invocations = await db.ArtimationActionInvocations.AsNoTracking().Where(value => value.JobId == parentId).OrderBy(value => value.Id).ToArrayAsync();
        var invocationIds = invocations.Select(value => value.Id).ToArray();
        var evidence = await db.ArtimationEvidenceMaterializations.AsNoTracking().Where(value => value.JobId == parentId).OrderBy(value => value.Id).ToArrayAsync();
        var materializationIds = evidence.Select(value => value.Id).ToArray();
        return JsonSerializer.Serialize(new
        {
            Job = Scalars(job),
            Binding = Scalars(await db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(value => value.Id == job.ExecutionBindingId)),
            Receipt = Scalars(await db.ArtimationRunAdmissions.AsNoTracking().SingleOrDefaultAsync(value => value.JobId == parentId)),
            Attempts = (await db.ArtimationJobAttempts.AsNoTracking().Where(value => value.JobId == parentId).OrderBy(value => value.Id).ToArrayAsync()).Select(Scalars),
            Transitions = (await db.ArtimationJobTransitions.AsNoTracking().Where(value => value.JobId == parentId).OrderBy(value => value.Id).ToArrayAsync()).Select(Scalars),
            Nodes = (await db.ArtimationJobNodeStates.AsNoTracking().Where(value => value.JobId == parentId).OrderBy(value => value.Id).ToArrayAsync()).Select(Scalars),
            Invocations = invocations.Select(Scalars),
            InvocationEvents = (await db.ArtimationInvocationEvents.AsNoTracking().Where(value => invocationIds.Contains(value.InvocationId)).OrderBy(value => value.Id).ToArrayAsync()).Select(Scalars),
            Reviews = (await db.ArtimationHumanReviewRequests.AsNoTracking().Where(value => value.JobId == parentId).OrderBy(value => value.Id).ToArrayAsync()).Select(Scalars),
            ReviewDecisions = (await db.ArtimationHumanReviewDecisions.AsNoTracking().Where(value => value.JobId == parentId).OrderBy(value => value.Id).ToArrayAsync()).Select(Scalars),
            Evidence = evidence.Select(Scalars),
            EvidenceOutputs = (await db.ArtimationEvidenceOutputs.AsNoTracking().Where(value => materializationIds.Contains(value.MaterializationId)).OrderBy(value => value.Id).ToArrayAsync()).Select(Scalars),
            EvidenceMappings = (await db.ArtimationEvidenceMappingSnapshots.AsNoTracking().Where(value => materializationIds.Contains(value.MaterializationId)).OrderBy(value => value.Id).ToArrayAsync()).Select(Scalars),
            Audits = (await db.ArtimationAuditEvents.AsNoTracking().Where(value => value.ExecutionBindingId == job.ExecutionBindingId).OrderBy(value => value.Id).ToArrayAsync()).Select(Scalars)
        });
    }

    private static string Scalars(object? value)
    {
        if (value is null) return "null";
        static bool IsScalar(Type type)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            return type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(Guid) ||
                type == typeof(DateTime) || type == typeof(DateTimeOffset) || type == typeof(decimal);
        }
        return JsonSerializer.Serialize(value.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(property => property.CanRead && IsScalar(property.PropertyType))
            .OrderBy(property => property.Name, StringComparer.Ordinal)
            .ToDictionary(property => property.Name, property => property.GetValue(value), StringComparer.Ordinal));
    }
}
