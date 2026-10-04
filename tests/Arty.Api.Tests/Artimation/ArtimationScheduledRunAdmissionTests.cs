using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using P = Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationScheduledRunAdmissionTests
{
    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, false)]
    [InlineData(false, false, true)]
    [InlineData(true, true, true)]
    public async Task GenuineExactSourceOrNoneAndCanonicalProviderCreateOneImmutableRunAndRestartReplay(bool delegated, bool provider, bool legacy)
    {
        await using var f = await ArtimationScheduledAdmissionFixture.CreateAsync(delegated, provider, legacy);
        var result = await f.AdmitAsync(); Assert.Equal("Queued", result.Outcome); Assert.False(result.WasReplay); Assert.NotNull(result.Admission);
        await f.AssertCountsAsync(1, 1);
        await using (var db = f.Source.Open())
        {
            var receipt = await db.ArtimationRunAdmissions.AsNoTracking().SingleAsync(); var occurrence = await db.ArtimationRunScheduleOccurrences.AsNoTracking().SingleAsync();
            var binding = await db.ArtimationExecutionBindings.AsNoTracking().SingleAsync(); var root = await db.ArtimationRunSchedules.AsNoTracking().SingleAsync();
            Assert.Equal("Scheduled", receipt.OperationKind); Assert.Null(receipt.ParentJobId); Assert.Equal(f.Schedule.Id, receipt.ScheduleId);
            Assert.Equal(f.Schedule.Version.Id, receipt.ScheduleVersionId); Assert.Equal(f.Schedule.Version.Fingerprint, receipt.ScheduleFingerprint);
            Assert.Equal(f.Command.ScheduledForUtc, receipt.ScheduledForUtc); Assert.Equal(result.Admission.AdmissionId, occurrence.RunAdmissionId);
            Assert.Equal(result.Admission.Job.Id, occurrence.JobId); Assert.Equal(binding.Id, occurrence.ExecutionBindingId);
            Assert.Equal(f.Creator.Current.ActorOrganizationId, binding.ActorOrganizationId); Assert.Equal(f.Source.Target, binding.TargetOrganizationId);
            Assert.Equal(f.Creator.Current.AccessGrantId, receipt.AccessGrantId); Assert.Equal(f.Creator.Current.UserId, receipt.RequestedByUserId);
            Assert.True(root.CursorInitialized); Assert.Equal(2, root.CursorVersionNumber); Assert.Equal(f.Command.ScheduledForUtc.AddDays(1), root.NextOccurrenceUtc);
            Assert.Equal(occurrence.Fingerprint, ArtimationRunScheduleOccurrenceFingerprint.Compute(occurrence));
        }
        var repeated = await f.AdmitAsync(); Assert.True(repeated.WasReplay); Assert.Equal(result.OccurrenceId, repeated.OccurrenceId);
        Assert.Equal(result.Admission.AdmissionId, repeated.Admission!.AdmissionId); Assert.Equal(result.Admission.Job, repeated.Admission.Job);
        await f.AssertCountsAsync(1, 1);
        if (provider)
        {
            Assert.All(f.Creator.Management.OwnerScopes, owner => Assert.Equal(f.Creator.Management.Manual.Owner, owner));
            Assert.Empty(await f.Creator.Management.Manual.RecipeDb.ArtimationJobs.ToArrayAsync());
        }
    }
    [Theory]
    [InlineData("source")]
    [InlineData("identity")]
    [InlineData("owner")]
    [InlineData("role")]
    public async Task CurrentSourceOwnerAndPersistedRoleRevocationCannotMintOccurrenceOrMoveCursor(string revoke)
    {
        await using var f = await ArtimationScheduledAdmissionFixture.CreateAsync(true, true);
        if (revoke == "role") await f.Creator.RemovePermissionAsync(P.Collection.Collect);
        else
        {
            await using var central = f.Source.OpenControl();
            if (revoke == "source") (await central.ApplicationUserSyncSources.SingleAsync()).ConcurrencyToken = Guid.NewGuid();
            if (revoke == "identity") (await central.OrganizationIdentityProviders.SingleAsync()).IsEnabled = false;
            if (revoke == "owner") (await central.Organizations.SingleAsync(value => value.Id == f.Creator.Management.Manual.Owner)).IsActive = false;
            await central.SaveChangesAsync();
        }
        if (revoke is "source" or "identity")
        {
            var error = await Assert.ThrowsAsync<ArtimationPolicyException>(() => f.AdmitAsync()); Assert.Equal("artimation.connection.source.not_current", error.Code);
        }
        else if (revoke == "role")
        {
            var error = await Assert.ThrowsAsync<ArtimationStoredActorAuthorityException>(() => f.AdmitAsync()); Assert.Equal(409, error.StatusCode);
        }
        else
        {
            var error = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => f.AdmitAsync()); Assert.Equal("artimation.run.organization.inactive", error.Code);
        }
        await f.AssertCountsAsync(0, 0); await using var db = f.Source.Open();
        var root = await db.ArtimationRunSchedules.SingleAsync(); Assert.Equal(f.Schedule.ConcurrencyToken, root.ConcurrencyToken);
        Assert.Equal(f.Command.ScheduledForUtc, root.NextOccurrenceUtc);
    }
    [Theory]
    [InlineData("target")]
    [InlineData("version")]
    [InlineData("seal")]
    [InlineData("cursor")]
    public async Task ArbitraryTargetVersionSealOrDueCannotReplaceImmutableServerSelection(string changed)
    {
        await using var f = await ArtimationScheduledAdmissionFixture.CreateAsync(); await using var db = f.Source.Open();
        var command = f.Command with { ScheduleVersionId = changed == "version" ? Guid.NewGuid() : f.Command.ScheduleVersionId,
            ExpectedScheduleFingerprint = changed == "seal" ? new string('a', 64) : f.Command.ExpectedScheduleFingerprint,
            ScheduledForUtc = changed == "cursor" ? f.Command.ScheduledForUtc.AddDays(1) : f.Command.ScheduledForUtc };
        if (changed is "target" or "version")
            await Assert.ThrowsAsync<ArtimationNotFoundException>(() => f.Service.AdmitScheduledAsync(db,
                changed == "target" ? f.Source.ForeignTarget : f.Source.Target, command));
        else if (changed == "seal") await Assert.ThrowsAsync<ArtimationRunScheduleException>(() => f.AdmitAsync(command));
        else
        {
            var error = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => f.AdmitAsync(command)); Assert.Equal("artimation.schedule.occurrence.cursor_conflict", error.Code);
        }
        Assert.False(db.ChangeTracker.HasChanges()); await f.AssertCountsAsync(0, 0);
    }
    [Theory]
    [InlineData(300, 300, "Queued")]
    [InlineData(300, 301, "SkippedMisfire")]
    public async Task GraceBoundaryWritesExactlyOneQueuedOrImmutableSkippedDecision(int grace, int late, string outcome)
    {
        await using var f = await ArtimationScheduledAdmissionFixture.CreateAsync(recurrence: value => value with
            { MisfirePolicy = "SkipMissed", MisfireGraceSeconds = grace });
        f.Clock.Now = f.Clock.Now.AddSeconds(late); var result = await f.AdmitAsync(); Assert.Equal(outcome, result.Outcome);
        Assert.Equal(outcome == "Queued", result.Admission is not null); await f.AssertCountsAsync(1, outcome == "Queued" ? 1 : 0);
        var repeated = await f.AdmitAsync(); Assert.True(repeated.WasReplay); Assert.Equal(result.OccurrenceId, repeated.OccurrenceId);
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OccurrenceOutcomeCannotBeEditedOrDeleted(bool delete)
    {
        await using var f = await ArtimationScheduledAdmissionFixture.CreateAsync(); await f.AdmitAsync(); await using var db = f.Source.Open();
        var occurrence = await db.ArtimationRunScheduleOccurrences.SingleAsync();
        if (delete) db.ArtimationRunScheduleOccurrences.Remove(occurrence); else occurrence.Outcome = "SkippedOverlap";
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync()); await f.AssertCountsAsync(1, 1);
    }
    [Fact]
    public async Task CallerDirtyWorkIsRejectedBeforeAnyClearOrOwnedOperation()
    {
        await using var f = await ArtimationScheduledAdmissionFixture.CreateAsync(); await using var db = f.Source.Open();
        var caller = new Arty.Api.Data.Tenant.Entities.ArtimationAuditEvent { EventType = "caller-work", ActorOrganizationId = f.Source.Target,
            TargetOrganizationId = f.Source.Target, AccessPath = "DirectMember", OccurredAtUtc = f.Clock.Now.UtcDateTime, MetadataJson = "{}" };
        db.ArtimationAuditEvents.Add(caller);
        var error = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => f.Service.AdmitScheduledAsync(db, f.Source.Target, f.Command));
        Assert.Equal("artimation.run.unit_of_work_dirty", error.Code); Assert.Same(caller, Assert.Single(db.ChangeTracker.Entries()).Entity);
        Assert.Equal(EntityState.Added, db.Entry(caller).State); await f.AssertCountsAsync(0, 0);
    }
    [Fact]
    public async Task ThreeArgumentServiceFailsClosedForSavedAuthorizerWithoutAuthorityRegistration()
    {
        await using var f = await ArtimationScheduledAdmissionFixture.CreateAsync();
        var error = await Assert.ThrowsAsync<ArtimationStoredActorAuthorityException>(() => f.AdmitAsync(service:
            new(f.Source.Authority, f.Publications, new ArtimationJobTenantService(f.Source.Authority))));
        Assert.Equal(503, error.StatusCode); Assert.Equal("artimation.schedule.actor.authority_unavailable", error.Code); await f.AssertCountsAsync(0, 0);
    }
    [Fact]
    public async Task FutureDueAndCanceledAdmissionProduceNoCursorOrRunMutation()
    {
        await using var f = await ArtimationScheduledAdmissionFixture.CreateAsync(); f.Clock.Now = f.Clock.Now.AddSeconds(-1);
        var early = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => f.AdmitAsync()); Assert.Equal("artimation.schedule.occurrence.not_due", early.Code);
        await using var db = f.Source.Open(); using var canceled = new CancellationTokenSource(); canceled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => f.Service.AdmitScheduledAsync(db, f.Source.Target, f.Command, canceled.Token)); await f.AssertCountsAsync(0, 0);
    }
    [Fact]
    public async Task LongDowntimeCoalescesExactBoundsIntoOneLatestRunWithoutInventedSkippedRows()
    {
        await using var f = await ArtimationScheduledAdmissionFixture.CreateAsync(recurrence: value => value with { AnchorUtc = value.AnchorUtc.AddYears(-10) });
        var result = await f.AdmitAsync(); Assert.Equal("Queued", result.Outcome); Assert.Equal(f.Clock.Now.UtcDateTime, result.ScheduledForUtc);
        Assert.Equal(f.Clock.Now.UtcDateTime.AddDays(-1), result.SkippedThroughUtc); await f.AssertCountsAsync(1, 1);
        await using var db = f.Source.Open(); var occurrence = await db.ArtimationRunScheduleOccurrences.SingleAsync(); Assert.Equal("Coalesced", occurrence.RangeDisposition);
        Assert.Equal(f.Command.ScheduledForUtc, occurrence.EvaluationFromUtc); Assert.Equal(result.ScheduledForUtc, result.Admission is null ? null :
            (await db.ArtimationRunAdmissions.SingleAsync()).ScheduledForUtc);
    }
    [Fact]
    public async Task ExistingUnsettledAutomaticRunCausesOneSkippedOverlapAcrossVersionCursor()
    {
        await using var f = await ArtimationScheduledAdmissionFixture.CreateAsync(true); var first = await f.AdmitAsync();
        Assert.Equal("Queued", first.Outcome); f.Clock.Now = f.Clock.Now.AddDays(1);
        var next = await f.AdmitAsync(f.Command with { ScheduledForUtc = first.NextOccurrenceUtc!.Value });
        Assert.Equal("SkippedOverlap", next.Outcome); Assert.Null(next.Admission); await f.AssertCountsAsync(2, 1);
        var repeated = await f.AdmitAsync(f.Command with { ScheduledForUtc = first.NextOccurrenceUtc.Value }); Assert.True(repeated.WasReplay);
    }
    [Fact]
    public async Task OneShotExhaustionIsDistinctFromUninitializedAndReplayDoesNotCreateAnotherExecution()
    {
        await using var f = await ArtimationScheduledAdmissionFixture.CreateAsync(recurrence: value => value with { RecurrenceRule = null });
        var first = await f.AdmitAsync(); Assert.Null(first.NextOccurrenceUtc); var repeated = await f.AdmitAsync(); Assert.True(repeated.WasReplay);
        await using var db = f.Source.Open(); var root = await db.ArtimationRunSchedules.SingleAsync(); Assert.True(root.CursorInitialized);
        Assert.Null(root.NextOccurrenceUtc); Assert.Null(root.NextEvaluationAtUtc); await f.AssertCountsAsync(1, 1);
    }
    [Fact]
    public async Task ReplayRequiresCurrentSourceAuthorityButPreservesTheCommittedHistoricalOccurrence()
    {
        await using var f = await ArtimationScheduledAdmissionFixture.CreateAsync(); var first = await f.AdmitAsync();
        Guid token; await using (var snapshot = f.Source.Open()) token = (await snapshot.ArtimationRunSchedules.SingleAsync()).ConcurrencyToken;
        await using (var central = f.Source.OpenControl())
        {
            (await central.ApplicationUserSyncSources.SingleAsync()).ConcurrencyToken = Guid.NewGuid(); await central.SaveChangesAsync();
        }
        var denied = await Assert.ThrowsAsync<ArtimationPolicyException>(() => f.AdmitAsync()); Assert.Equal("artimation.connection.source.not_current", denied.Code);
        await f.AssertCountsAsync(1, 1); await using var db = f.Source.Open();
        Assert.Equal(token, (await db.ArtimationRunSchedules.SingleAsync()).ConcurrencyToken);
        Assert.Equal(first.OccurrenceId, (await db.ArtimationRunScheduleOccurrences.SingleAsync()).Id);
    }
    [Fact]
    public async Task FreshUserRerunOfSettledScheduledParentKeepsOriginalOccurrenceAndCreatesNormalContinuationLineage()
    {
        await using var f = await ArtimationScheduledAdmissionFixture.CreateAsync(); var admitted = await f.AdmitAsync();
        await using (var central = f.Source.OpenControl())
        {
            foreach (var name in new[] { P.Runs.View, P.Runs.Rerun })
            {
                var permission = new Permission { Name = name, Module = "Artimation", Description = "Current continuation role" };
                central.Permissions.Add(permission); central.RolePermissions.Add(new RolePermission { RoleId = f.Creator.RoleId, PermissionId = permission.Id });
            }
            await central.SaveChangesAsync();
        }
        ActiveSecurityContext current;
        await using (var central = f.Source.OpenControl())
            current = await ArtimationPersistedActorAuthorityReader.ReadAtAsync(central,
                new(f.Creator.Current.UserId, f.Creator.Current.ActorOrganizationId!.Value, f.Source.Target, null,
                    f.Creator.Current.AccessPath.ToString(), f.Creator.Current.Designation?.ToString(), f.Creator.Current.AccessGrantId), f.Clock.Now.UtcDateTime)
                ?? throw new InvalidOperationException("The genuine current human role must authorize this continuation.");
        Assert.True(current.HasPermission(P.Runs.Rerun));
        var actor = ArtimationRunAdmissionAuthority.Require(current, f.Source.Target, null);
        await using var db = f.Source.Open();
        var cancelled = await new ArtimationJobTenantService(f.Source.Authority).CancelAsync(db, f.Source.Target,
            new(admitted.Admission!.Job.Id, admitted.Admission.Job.ConcurrencyToken, actor));
        Assert.Equal(ArtimationJobStates.Cancelled, cancelled.State); Assert.NotNull(cancelled.CompletedAtUtc);
        var child = await f.Service.AdmitRerunAsync(db, f.Source.Target, new(cancelled.Id, cancelled.ConcurrencyToken, "scheduled-parent-rerun"), current);
        Assert.NotEqual(cancelled.Id, child.Job.Id); Assert.NotEqual(admitted.Admission.Job.ExecutionBindingId, child.Job.ExecutionBindingId);
        var receipt = await db.ArtimationRunAdmissions.AsNoTracking().SingleAsync(value => value.Id == child.AdmissionId);
        Assert.Equal("Rerun", receipt.OperationKind); Assert.Equal(cancelled.Id, receipt.ParentJobId);
        Assert.Null(receipt.ScheduleId); Assert.Null(receipt.ScheduleVersionId); Assert.Null(receipt.ScheduleFingerprint); Assert.Null(receipt.ScheduledForUtc);
        Assert.Equal(admitted.OccurrenceId, (await db.ArtimationRunScheduleOccurrences.AsNoTracking().SingleAsync()).Id);
        await f.AssertCountsAsync(1, 2);
    }
    [Fact]
    public async Task BareCursorMutationCannotForgeAnOccurrenceAudit()
    {
        await using var f = await ArtimationScheduledAdmissionFixture.CreateAsync(); await using var db = f.Source.Open();
        var root = await db.ArtimationRunSchedules.SingleAsync(); root.NextOccurrenceUtc = root.NextOccurrenceUtc!.Value.AddDays(1);
        root.NextEvaluationAtUtc = root.NextOccurrenceUtc; root.ConcurrencyToken = Guid.NewGuid(); root.UpdatedAtUtc = f.Clock.Now.UtcDateTime;
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync()); await f.AssertCountsAsync(0, 0);
    }
    [Fact]
    public async Task AmbientTransactionIsRejectedBeforeDirtyCallerWorkOrAuthorityAcquisition()
    {
        await using var f = await ArtimationScheduledAdmissionFixture.CreateAsync();
        await using var db = f.Source.Open();
        var caller = new Arty.Api.Data.Tenant.Entities.ArtimationAuditEvent
        { EventType = "caller-ambient-pending", ActorOrganizationId = f.Source.Target, TargetOrganizationId = f.Source.Target,
            AccessPath = "DirectMember", OccurredAtUtc = f.Clock.Now.UtcDateTime, MetadataJson = "{}" };
        db.ArtimationAuditEvents.Add(caller);
        using var scope = new System.Transactions.TransactionScope(System.Transactions.TransactionScopeOption.RequiresNew,
            System.Transactions.TransactionScopeAsyncFlowOption.Enabled);
        var ambient = System.Transactions.Transaction.Current;
        Assert.NotNull(ambient);
        var denied = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() =>
            f.Service.AdmitScheduledAsync(db, f.Source.Target, f.Command));
        Assert.Equal(409, denied.StatusCode); Assert.Equal("artimation.run.transaction_conflict", denied.Code);
        Assert.Same(ambient, System.Transactions.Transaction.Current);
        Assert.Same(caller, Assert.Single(db.ChangeTracker.Entries()).Entity);
        Assert.Equal(EntityState.Added, db.Entry(caller).State);
        var root = await db.ArtimationRunSchedules.AsNoTracking().SingleAsync();
        Assert.Equal(f.Schedule.ConcurrencyToken, root.ConcurrencyToken); Assert.Equal(f.Command.ScheduledForUtc, root.NextOccurrenceUtc);
        await f.AssertCountsAsync(0, 0); scope.Complete();
    }
    [Fact]
    public async Task ImportedTerminalJobWithoutCompletionTimestampRemainsAnOverlapWithoutUnsettledChildren()
    {
        await using var f = await ArtimationScheduledAdmissionFixture.CreateAsync();
        var first = await f.AdmitAsync(); Assert.NotNull(first.Admission);
        await using (var import = f.Source.Open())
        {
            var job = await import.ArtimationJobs.SingleAsync();
            // Deliberately simulate malformed historical/imported state. This is not
            // a genuine runner terminal transition or execution completion claim.
            job.State = ArtimationJobStates.Succeeded; job.CompletedAtUtc = null;
            await import.SaveChangesAsync();
            Assert.Empty(await import.ArtimationJobAttempts.ToArrayAsync());
            Assert.Empty(await import.ArtimationActionInvocations.ToArrayAsync());
            Assert.Empty(await import.ArtimationHumanReviewRequests.ToArrayAsync());
        }
        f.Clock.Now = f.Clock.Now.AddDays(1);
        var second = await f.AdmitAsync(f.Command with { ScheduledForUtc = f.Command.ScheduledForUtc.AddDays(1) });
        Assert.Equal("SkippedOverlap", second.Outcome); Assert.Null(second.Admission); Assert.False(second.WasReplay);
        await f.AssertCountsAsync(2, 1);
        await using var restart = f.Source.Open();
        Assert.Equal(first.Admission!.Job.Id, (await restart.ArtimationJobs.SingleAsync()).Id);
        Assert.Equal(first.Admission.AdmissionId, (await restart.ArtimationRunAdmissions.SingleAsync()).Id);
        Assert.Equal(first.Admission.Job.ExecutionBindingId, (await restart.ArtimationExecutionBindings.SingleAsync()).Id);
    }
}