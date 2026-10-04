using System.Text.Json;
using System.Text.Json.Nodes;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Scheduling;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Metadata;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_scheduled_occurrence_jsonb_and_microsecond_policy_pins_restart_as_one_atomic_run() => RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        await using var setup = f.OpenTenant(); await OccurrenceMigrationAsync(setup, ct);
        var selection = await SeedTypedSchedulePublicationAsync(f, setup, f.Target, false, ct);
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct, selection: selection,
            recurrence: value => value with { AnchorUtc = value.AnchorUtc.AddTicks(17) });
        clock.Now = clock.Now.AddSeconds(1);
        var command = OccurrenceCommand(schedule); var service = OccurrenceService(f, clock);
        ArtimationScheduledRunAdmissionResult first;
        await using (var db = f.OpenTenant()) first = await service.AdmitScheduledAsync(db, f.Target, command, ct);
        Assert.Equal("Queued", first.Outcome); Assert.NotNull(first.Admission); Assert.False(first.WasReplay);
        await using var restart = f.OpenTenant(); await AssertOccurrenceRowsAsync(restart, 1, 1, ct);
        var receipt = await restart.ArtimationRunAdmissions.AsNoTracking().SingleAsync(ct);
        var occurrence = await restart.ArtimationRunScheduleOccurrences.AsNoTracking().SingleAsync(ct);
        var binding = await restart.ArtimationExecutionBindings.AsNoTracking().SingleAsync(ct);
        var job = await restart.ArtimationJobs.AsNoTracking().SingleAsync(ct);
        var version = await restart.ArtimationRunScheduleVersions.AsNoTracking().SingleAsync(ct);
        var root = await restart.ArtimationRunSchedules.AsNoTracking().SingleAsync(ct);
        Assert.Equal(ArtimationRunScheduleFingerprint.Compute(version), version.Fingerprint);
        Assert.Equal(ArtimationRunScheduleOccurrenceFingerprint.Compute(occurrence), occurrence.Fingerprint);
        Assert.Equal(ArtimationExecutionBindingFingerprint.Compute(binding), binding.BindingFingerprint);
        Assert.Equal(ArtimationFingerprint.CanonicalizeJson(selection.InitialVariablesJson), ArtimationFingerprint.CanonicalizeJson(version.InitialVariablesJson));
        Assert.Equal(ArtimationFingerprint.CanonicalizeJson(version.InitialVariablesJson), ArtimationFingerprint.CanonicalizeJson(job.InitialVariablesJson!));
        Assert.Equal(version.RuntimeContextFingerprint, job.RuntimeContextFingerprint); Assert.NotNull(job.RuntimeContextFingerprint);
        Assert.Equal("Scheduled", receipt.OperationKind); Assert.Null(receipt.ParentJobId); Assert.Equal(schedule.Id, receipt.ScheduleId);
        Assert.Equal(version.Id, receipt.ScheduleVersionId); Assert.Equal(version.Fingerprint, receipt.ScheduleFingerprint);
        Assert.Equal(first.Admission!.AdmissionId, occurrence.RunAdmissionId); Assert.Equal(job.Id, occurrence.JobId); Assert.Equal(binding.Id, occurrence.ExecutionBindingId);
        Assert.Equal(subject.Current.UserId, receipt.RequestedByUserId); Assert.Equal(subject.Current.ActorOrganizationId, binding.ActorOrganizationId);
        Assert.Equal(f.Target, binding.TargetOrganizationId); Assert.Equal(subject.Current.AccessGrantId, receipt.AccessGrantId);
        foreach (var instant in new[] { version.AnchorUtc, occurrence.EvaluationFromUtc, occurrence.ScheduledForUtc, occurrence.CreatedAtUtc, receipt.CreatedAtUtc })
        { Assert.Equal(DateTimeKind.Utc, instant.Kind); Assert.Equal(0, instant.Ticks % 10); }
        Assert.True(root.CursorInitialized); Assert.Equal(version.VersionNumber, root.CursorVersionNumber);
        Assert.Equal(command.ScheduledForUtc.AddDays(1), root.NextOccurrenceUtc); Assert.Equal(root.NextOccurrenceUtc, root.NextEvaluationAtUtc);
        var repeated = await service.AdmitScheduledAsync(restart, f.Target, command, ct);
        Assert.True(repeated.WasReplay); Assert.True(repeated.Admission!.WasReplay); Assert.Equal(first.OccurrenceId, repeated.OccurrenceId);
        Assert.Equal(first.Admission.AdmissionId, repeated.Admission.AdmissionId);
        // Preserve exact whole-state equality at PostgreSQL's documented microsecond storage precision.
        var initial = first.Admission.Job;
        Assert.InRange(initial.CreatedAtUtc.Ticks - job.CreatedAtUtc.Ticks, 0, 9);
        Assert.InRange(initial.QueuedAtUtc.Ticks - job.QueuedAtUtc.Ticks, 0, 9);
        Assert.Equal(initial with { CreatedAtUtc = ArtimationRunScheduleRules.Microseconds(initial.CreatedAtUtc),
            QueuedAtUtc = ArtimationRunScheduleRules.Microseconds(initial.QueuedAtUtc),
            NextAttemptAtUtc = initial.NextAttemptAtUtc is DateTime next ? ArtimationRunScheduleRules.Microseconds(next) : null }, repeated.Admission.Job);
        await AssertOccurrenceRowsAsync(restart, 1, 1, ct); Assert.Null(restart.Database.CurrentTransaction);
        Assert.DoesNotContain("secretref:", JsonSerializer.Serialize(repeated), StringComparison.OrdinalIgnoreCase);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_scheduled_occurrence_two_instances_wait_on_real_fences_and_replay_one_winner(bool legacy) => RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct, legacy);
        clock.Now = clock.Now.AddSeconds(1);
        var command = OccurrenceCommand(schedule); var service = OccurrenceService(f, clock); var gate = new CommitGate();
        await using var firstDb = f.OpenTenant(gate); await using var secondDb = f.OpenTenant();
        var first = ObserveOccurrenceAsync(() => service.AdmitScheduledAsync(firstDb, f.Target, command, ct));
        Task<(ArtimationScheduledRunAdmissionResult? Value, Exception? Error)>? second = null;
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct);
            await secondDb.Database.OpenConnectionAsync(ct); var pid = ((NpgsqlConnection)secondDb.Database.GetDbConnection()).ProcessID;
            second = ObserveOccurrenceAsync(() => service.AdmitScheduledAsync(secondDb, f.Target, command, ct));
            await f.WaitForBlockingAsync(pid, ct); Assert.False(second.IsCompleted);
            await using (var outside = f.OpenTenant())
            {
                await AssertOccurrenceRowsAsync(outside, 0, 0, ct);
                Assert.Equal(schedule.ConcurrencyToken, (await outside.ArtimationRunSchedules.AsNoTracking().SingleAsync(ct)).ConcurrencyToken);
            }
            gate.Release(); var results = await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(30), ct);
            Assert.All(results, result => Assert.Null(result.Error));
            Assert.Single(results, result => result.Value!.WasReplay); Assert.Single(results, result => !result.Value!.WasReplay);
            Assert.Equal(results[0].Value!.OccurrenceId, results[1].Value!.OccurrenceId);
            Assert.Equal(results[0].Value.Admission!.AdmissionId, results[1].Value.Admission!.AdmissionId);
            Assert.Equal(results[0].Value.Admission.Job.ExecutionId, results[1].Value.Admission.Job.ExecutionId);
            Assert.Equal(results[0].Value.Admission.Job.CorrelationId, results[1].Value.Admission.Job.CorrelationId);
            await using var restart = f.OpenTenant(); await AssertOccurrenceRowsAsync(restart, 1, 1, ct);
            Assert.False(firstDb.ChangeTracker.HasChanges()); Assert.False(secondDb.ChangeTracker.HasChanges());
            Assert.Null(firstDb.Database.CurrentTransaction); Assert.Null(secondDb.Database.CurrentTransaction);
        }
        finally { gate.Release(); await first; if (second is not null) await second; }
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_scheduled_occurrence_commit_failure_rolls_back_cursor_occurrence_and_every_run_row(bool legacy) => RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct, legacy);
        var gate = new FailingCommit { Armed = true }; await using var db = f.OpenTenant(gate);
        var service = OccurrenceService(f, clock); var command = OccurrenceCommand(schedule);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.AdmitScheduledAsync(db, f.Target, command, ct));
        Assert.Empty(db.ChangeTracker.Entries()); Assert.Null(db.Database.CurrentTransaction);
        await using (var restart = f.OpenTenant())
        {
            await AssertOccurrenceRowsAsync(restart, 0, 0, ct); var root = await restart.ArtimationRunSchedules.AsNoTracking().SingleAsync(ct);
            Assert.Equal(schedule.ConcurrencyToken, root.ConcurrencyToken); Assert.Equal(command.ScheduledForUtc, root.NextOccurrenceUtc);
        }
        gate.Armed = false; var recovered = await service.AdmitScheduledAsync(db, f.Target, command, ct);
        Assert.Equal("Queued", recovered.Outcome); Assert.False(recovered.WasReplay); await AssertOccurrenceRowsAsync(db, 1, 1, ct);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_scheduled_occurrence_rejects_caller_transaction_and_preserves_its_saved_work_and_tracking(bool legacy) => RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct, legacy);
        await using var db = f.OpenTenant(); await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var caller = f.Audit("acceptance.occurrence.caller-work"); db.ArtimationAuditEvents.Add(caller); await db.SaveChangesAsync(ct);
        Assert.False(db.ChangeTracker.HasChanges()); var openCount = f.ControlPlanes.OpenCount;
        var denied = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => OccurrenceService(f, clock).AdmitScheduledAsync(db, f.Target, OccurrenceCommand(schedule), ct));
        Assert.Equal("artimation.run.transaction_conflict", denied.Code); Assert.Same(transaction, db.Database.CurrentTransaction);
        Assert.Equal(openCount, f.ControlPlanes.OpenCount); Assert.Same(caller, Assert.Single(db.ChangeTracker.Entries()).Entity);
        Assert.Equal(EntityState.Unchanged, db.Entry(caller).State);
        await using (var outside = f.OpenTenant())
        { await AssertOccurrenceRowsAsync(outside, 0, 0, ct); Assert.False(await outside.ArtimationAuditEvents.AnyAsync(value => value.Id == caller.Id, ct)); }
        await transaction.CommitAsync(ct); Assert.True(await db.ArtimationAuditEvents.AsNoTracking().AnyAsync(value => value.Id == caller.Id, ct));
        var pending = f.Audit("acceptance.occurrence.unsaved"); db.ArtimationAuditEvents.Add(pending);
        var dirty = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => OccurrenceService(f, clock).AdmitScheduledAsync(db, f.Target, OccurrenceCommand(schedule), ct));
        Assert.Equal("artimation.run.unit_of_work_dirty", dirty.Code); Assert.Equal(EntityState.Added, db.Entry(pending).State);
    });

    [Theory]
    [InlineData("pause")]
    [InlineData("publish")]
    public Task PostgreSql_scheduled_occurrence_waits_for_management_commit_and_cannot_admit_the_old_state(string operation) => RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct); var gate = new CommitGate();
        await using var managerDb = f.OpenTenant(gate); await using var admissionDb = f.OpenTenant();
        var manager = OccurrenceManagement(f, clock); var current = OccurrenceCurrent(subject);
        var changing = operation == "pause"
            ? manager.PauseAsync(managerDb, f.Target, new(schedule.Id, schedule.ConcurrencyToken), current, ct)
            : manager.PublishVersionAsync(managerDb, f.Target, new(schedule.Id, schedule.ConcurrencyToken,
                ScheduleDraft(f) with { Recurrence = schedule.Version.Recurrence, Name = "New immutable timer authorizer" }), current, ct);
        Task<(ArtimationScheduledRunAdmissionResult? Value, Exception? Error)>? admission = null;
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct); await admissionDb.Database.OpenConnectionAsync(ct);
            admission = ObserveOccurrenceAsync(() => OccurrenceService(f, clock).AdmitScheduledAsync(admissionDb, f.Target, OccurrenceCommand(schedule), ct));
            await f.WaitForBlockingAsync(((NpgsqlConnection)admissionDb.Database.GetDbConnection()).ProcessID, ct); Assert.False(admission.IsCompleted);
            gate.Release(); var changed = await changing.WaitAsync(TimeSpan.FromSeconds(20), ct);
            var rejected = await admission.WaitAsync(TimeSpan.FromSeconds(15), ct);
            var error = Assert.IsType<ArtimationRunScheduleException>(rejected.Error); Assert.Equal("artimation.schedule.occurrence.state_conflict", error.Code);
            await using var restart = f.OpenTenant(); await AssertOccurrenceRowsAsync(restart, 0, 0, ct);
            Assert.Equal(changed, await manager.GetAsync(restart, f.Target, schedule.Id, current, ct));
            Assert.Empty(admissionDb.ChangeTracker.Entries()); Assert.Null(admissionDb.Database.CurrentTransaction);
        }
        finally { gate.Release(); await changing; if (admission is not null) await admission; }
    });

    [Fact]
    public Task PostgreSql_scheduled_occurrence_constraints_reject_scoped_rebinding_and_immutable_history_mutation() => RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct); var another = await CreateOccurrenceScheduleAsync(f, subject, clock, ct);
        await using var db = f.OpenTenant(); var admitted = await OccurrenceService(f, clock).AdmitScheduledAsync(db, f.Target, OccurrenceCommand(schedule), ct);
        var occurrence = await db.ArtimationRunScheduleOccurrences.SingleAsync(ct); occurrence.Outcome = "SkippedOverlap";
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync(ct)); db.ChangeTracker.Clear();
        db.ArtimationRunScheduleOccurrences.Remove(await db.ArtimationRunScheduleOccurrences.SingleAsync(ct));
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync(ct)); db.ChangeTracker.Clear();
        await using var sql = await f.OpenConnectionAsync(true, ct);
        async Task Reject(string statement, string state, params (string Name, object Value)[] parameters)
        {
            await using var command = sql.CreateCommand(); command.CommandText = statement;
            foreach (var parameter in parameters) command.Parameters.AddWithValue(parameter.Name, parameter.Value);
            Assert.Equal(state, (await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync(ct))).SqlState);
        }
        await Reject("UPDATE artimation_run_schedule_occurrences SET \"TargetOrganizationId\" = @foreign WHERE \"Id\" = @id", PostgresErrorCodes.ForeignKeyViolation,
            ("foreign", f.ForeignTarget), ("id", admitted.OccurrenceId));
        await Reject("UPDATE artimation_run_schedule_occurrences SET \"RunAdmissionId\" = NULL WHERE \"Id\" = @id", PostgresErrorCodes.CheckViolation, ("id", admitted.OccurrenceId));
        await Reject("UPDATE artimation_run_schedule_occurrences SET \"RangeDisposition\" = 'Coalesced', \"SkippedThroughUtc\" = NULL WHERE \"Id\" = @id",
            PostgresErrorCodes.CheckViolation, ("id", admitted.OccurrenceId));
        await Reject("UPDATE artimation_run_admissions SET \"OperationKind\" = 'Manual' WHERE \"Id\" = @id", PostgresErrorCodes.CheckViolation, ("id", admitted.Admission!.AdmissionId));
        await Reject("UPDATE artimation_run_admissions SET \"ScheduleVersionId\" = @version WHERE \"Id\" = @id", PostgresErrorCodes.ForeignKeyViolation,
            ("version", another.Version.Id), ("id", admitted.Admission.AdmissionId));
        await Reject("UPDATE artimation_run_schedules SET \"CursorVersionNumber\" = 99 WHERE \"Id\" = @id", PostgresErrorCodes.CheckViolation, ("id", schedule.Id));
        await Reject("DELETE FROM artimation_run_schedule_versions WHERE \"Id\" = @id", PostgresErrorCodes.ForeignKeyViolation, ("id", schedule.Version.Id));
        var entity = db.Model.FindEntityType(typeof(ArtimationRunScheduleOccurrence))!;
        var store = StoreObjectIdentifier.Table(entity.GetTableName()!, entity.GetSchema());
        static string Q(string name) => "\"" + name.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        var columns = entity.GetProperties().OrderBy(value => value.Name).ToArray();
        var duplicate = "INSERT INTO artimation_run_schedule_occurrences (" + string.Join(",", columns.Select(value => Q(value.GetColumnName(store)!))) +
            ") SELECT " + string.Join(",", columns.Select(value => value.IsPrimaryKey() ? "@newId" : Q(value.GetColumnName(store)!))) +
            " FROM artimation_run_schedule_occurrences WHERE \"Id\" = @id";
        await Reject(duplicate, PostgresErrorCodes.UniqueViolation, ("newId", Guid.NewGuid()), ("id", admitted.OccurrenceId));
        await AssertOccurrenceRowsAsync(db, 1, 1, ct);
    });
    [Fact]
    public Task PostgreSql_scheduled_occurrence_rejects_ambient_transaction_and_preserves_its_single_connection_caller_commit() => RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct);
        var baseline = await OccurrenceDurableHistoryAsync(f, ct);
        await using var db = f.OpenTenant(); var caller = f.Audit("acceptance.occurrence.ambient-caller-work");
        var opens = f.ControlPlanes.OpenCount;
        // Only this already-selected Target connection opens inside the ambient
        // transaction; central authority and fresh comparison scopes stay outside.
        using (var scope = new System.Transactions.TransactionScope(System.Transactions.TransactionScopeOption.RequiresNew,
            new System.Transactions.TransactionOptions { IsolationLevel = System.Transactions.IsolationLevel.ReadCommitted,
                Timeout = TimeSpan.FromSeconds(30) }, System.Transactions.TransactionScopeAsyncFlowOption.Enabled))
        {
            var ambient = System.Transactions.Transaction.Current; Assert.NotNull(ambient);
            await db.Database.OpenConnectionAsync(ct); db.ArtimationAuditEvents.Add(caller); await db.SaveChangesAsync(ct);
            var denied = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() =>
                OccurrenceService(f, clock).AdmitScheduledAsync(db, f.Target, OccurrenceCommand(schedule), ct));
            Assert.Equal(409, denied.StatusCode); Assert.Equal("artimation.run.transaction_conflict", denied.Code);
            Assert.Same(ambient, System.Transactions.Transaction.Current); Assert.Equal(opens, f.ControlPlanes.OpenCount);
            Assert.Null(db.Database.CurrentTransaction); Assert.Same(caller, Assert.Single(db.ChangeTracker.Entries()).Entity);
            Assert.Equal(EntityState.Unchanged, db.Entry(caller).State); await AssertOccurrenceRowsAsync(db, 0, 0, ct);
            var root = await db.ArtimationRunSchedules.AsNoTracking().SingleAsync(ct);
            Assert.Equal(schedule.ConcurrencyToken, root.ConcurrencyToken); Assert.Equal(OccurrenceCommand(schedule).ScheduledForUtc, root.NextOccurrenceUtc);
            scope.Complete();
        }
        await db.Database.CloseConnectionAsync();
        await using (var restart = f.OpenTenant())
        {
            Assert.True(await restart.ArtimationAuditEvents.AsNoTracking().AnyAsync(value => value.Id == caller.Id, ct));
            await AssertOccurrenceRowsAsync(restart, 0, 0, ct);
        }
        var after = JsonNode.Parse(await OccurrenceDurableHistoryAsync(f, ct))!.AsObject();
        var audit = after["audit"]!.AsArray();
        var savedCaller = Assert.Single(audit.Where(value => value!["Id"]!.GetValue<Guid>() == caller.Id)); audit.Remove(savedCaller);
        Assert.Equal(baseline, ArtimationFingerprint.CanonicalizeJson(after.ToJsonString()));
    });

    [Fact]
    public Task PostgreSql_scheduled_occurrence_treats_imported_terminal_job_without_completion_as_overlap() => RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct); var service = OccurrenceService(f, clock);
        ArtimationScheduledRunAdmissionResult first;
        await using (var db = f.OpenTenant()) first = await service.AdmitScheduledAsync(db, f.Target, OccurrenceCommand(schedule), ct);
        // Unsupported SQL intentionally simulates malformed imported history; no
        // production terminal transition or successful runner execution is claimed.
        await using (var sql = await f.OpenConnectionAsync(true, ct))
        {
            await using var command = sql.CreateCommand();
            command.CommandText = "UPDATE artimation_jobs SET \"State\" = 'Succeeded', \"CompletedAtUtc\" = NULL WHERE \"Id\" = @id";
            command.Parameters.AddWithValue("id", first.Admission!.Job.Id); Assert.Equal(1, await command.ExecuteNonQueryAsync(ct));
        }
        var importedHistory = await OccurrenceDurableHistoryAsync(f, ct);
        clock.Now = clock.Now.AddDays(1);
        await using var nextDb = f.OpenTenant(); var second = await service.AdmitScheduledAsync(nextDb, f.Target,
            OccurrenceCommand(schedule) with { ScheduledForUtc = OccurrenceCommand(schedule).ScheduledForUtc.AddDays(1) }, ct);
        Assert.Equal("SkippedOverlap", second.Outcome); Assert.Null(second.Admission); Assert.False(second.WasReplay);
        await AssertOccurrenceRowsAsync(nextDb, 2, 1, ct);
        Assert.Empty(await nextDb.ArtimationActionInvocations.ToArrayAsync(ct)); Assert.Empty(await nextDb.ArtimationHumanReviewRequests.ToArrayAsync(ct));
        var original = JsonNode.Parse(importedHistory)!.AsObject(); var after = JsonNode.Parse(await OccurrenceDurableHistoryAsync(f, ct))!.AsObject();
        foreach (var name in new[] { "receipts", "jobs", "bindings", "audit", "nodes", "transitions", "versions", "scheduleAudit" })
            Assert.Equal(ArtimationFingerprint.CanonicalizeJson(original[name]!.ToJsonString()),
                ArtimationFingerprint.CanonicalizeJson(after[name]!.ToJsonString()));
    }, direct: true);
}