using System.Data.Common;
using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scheduling;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Theory]
    [InlineData(300, 300, "Queued")]
    [InlineData(300, 301, "SkippedMisfire")]
    public Task PostgreSql_scheduled_occurrence_exact_grace_boundary_and_skip_decision_are_durable_without_an_orphan_run(int grace, int lateness, string outcome) =>
        RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct,
            recurrence: value => value with { MisfirePolicy = "SkipMissed", MisfireGraceSeconds = grace });
        var command = OccurrenceCommand(schedule); clock.Now = clock.Now.AddSeconds(lateness);
        await using var db = f.OpenTenant(); var service = OccurrenceService(f, clock);
        var first = await service.AdmitScheduledAsync(db, f.Target, command, ct); Assert.Equal(outcome, first.Outcome);
        await using var restart = f.OpenTenant(); await AssertOccurrenceRowsAsync(restart, 1, outcome == "Queued" ? 1 : 0, ct);
        var row = await restart.ArtimationRunScheduleOccurrences.AsNoTracking().SingleAsync(ct);
        Assert.Equal(outcome == "Queued" ? "None" : "Missed", row.RangeDisposition);
        Assert.Equal(outcome == "Queued", row.RunAdmissionId.HasValue); Assert.Equal(command.ScheduledForUtc.AddDays(1), row.NextOccurrenceUtc);
        Assert.Equal(ArtimationRunScheduleOccurrenceFingerprint.Compute(row), row.Fingerprint);
        var replay = await service.AdmitScheduledAsync(restart, f.Target, command, ct); Assert.True(replay.WasReplay);
        Assert.Equal(first.OccurrenceId, replay.OccurrenceId); await AssertOccurrenceRowsAsync(restart, 1, outcome == "Queued" ? 1 : 0, ct);
    });

    [Fact]
    public Task PostgreSql_scheduled_occurrence_coalesces_long_range_and_overlap_then_exhaustion_without_fabricated_missed_rows() =>
        RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        var initial = clock.Now; var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct,
            recurrence: value => value with { AnchorUtc = value.AnchorUtc.AddYears(-20), EndsAtUtc = initial.AddDays(2) });
        await using var db = f.OpenTenant(); var service = OccurrenceService(f, clock); var command = OccurrenceCommand(schedule);
        var first = await service.AdmitScheduledAsync(db, f.Target, command, ct); Assert.Equal(initial, first.ScheduledForUtc);
        Assert.Equal(initial.AddDays(-1), first.SkippedThroughUtc); Assert.Equal(initial.AddDays(1), first.NextOccurrenceUtc);
        Assert.Equal("Queued", first.Outcome); await AssertOccurrenceRowsAsync(db, 1, 1, ct);
        clock.Now = initial.AddDays(1); var overlap = await service.AdmitScheduledAsync(db, f.Target,
            command with { ScheduledForUtc = first.NextOccurrenceUtc!.Value }, ct);
        Assert.Equal("SkippedOverlap", overlap.Outcome); Assert.Null(overlap.Admission); Assert.Null(overlap.NextOccurrenceUtc);
        await using var restart = f.OpenTenant(); await AssertOccurrenceRowsAsync(restart, 2, 1, ct);
        var root = await restart.ArtimationRunSchedules.AsNoTracking().SingleAsync(ct); Assert.True(root.CursorInitialized);
        Assert.Null(root.NextOccurrenceUtc); Assert.Null(root.NextEvaluationAtUtc);
        Assert.Equal(new[] { "Coalesced", "None" }, await restart.ArtimationRunScheduleOccurrences.AsNoTracking()
            .OrderBy(value => value.EvaluationFromUtc).Select(value => value.RangeDisposition).ToArrayAsync(ct));
    }, direct: true);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_scheduled_occurrence_canceled_response_after_actual_commit_replays_one_saved_identity(bool legacy) =>
        RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct, legacy); var command = OccurrenceCommand(schedule);
        var gate = new OccurrenceCommittedGate(); using var canceled = CancellationTokenSource.CreateLinkedTokenSource(ct);
        await using var db = f.OpenTenant(gate); var service = OccurrenceService(f, clock);
        var pending = ObserveOccurrenceAsync(() => service.AdmitScheduledAsync(db, f.Target, command, canceled.Token));
        Guid receiptId; Guid jobId; Guid occurrenceId;
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct);
            // This callback runs after the actual PostgreSQL COMMIT. Losing its response cannot roll committed history back.
            await using (var committed = f.OpenTenant())
            {
                await AssertOccurrenceRowsAsync(committed, 1, 1, ct);
                var row = await committed.ArtimationRunScheduleOccurrences.AsNoTracking().SingleAsync(ct);
                receiptId = row.RunAdmissionId!.Value; jobId = row.JobId!.Value; occurrenceId = row.Id;
            }
            canceled.Cancel(); var response = await pending.WaitAsync(TimeSpan.FromSeconds(20), ct); Assert.Null(response.Value); Assert.NotNull(response.Error);
        }
        finally { canceled.Cancel(); gate.Release(); await pending; }
        await using var restart = f.OpenTenant(); var replay = await service.AdmitScheduledAsync(restart, f.Target, command, ct);
        Assert.True(replay.WasReplay); Assert.Equal(occurrenceId, replay.OccurrenceId); Assert.Equal(receiptId, replay.Admission!.AdmissionId); Assert.Equal(jobId, replay.Admission.Job.Id);
        await AssertOccurrenceRowsAsync(restart, 1, 1, ct); Assert.Null(db.Database.CurrentTransaction);
    });

    [Fact]
    public Task PostgreSql_scheduled_occurrence_down_rejects_committed_scheduled_lineage_without_losing_any_history() =>
        RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct); await using var db = f.OpenTenant();
        await OccurrenceService(f, clock).AdmitScheduledAsync(db, f.Target, OccurrenceCommand(schedule), ct);
        var migration = await OccurrenceMigrationAsync(db, ct); var baseline = await OccurrenceDurableHistoryAsync(f, ct);
        var error = await Assert.ThrowsAsync<PostgresException>(() => db.GetService<IMigrator>().MigrateAsync(migration.Previous, ct));
        Assert.Equal(PostgresErrorCodes.RaiseException, error.SqlState); db.ChangeTracker.Clear();
        Assert.Equal(baseline, await OccurrenceDurableHistoryAsync(f, ct)); await AssertOccurrenceRowsAsync(db, 1, 1, ct);
        Assert.Contains(migration.Migration, await db.Database.GetAppliedMigrationsAsync(ct)); Assert.False(db.Database.HasPendingModelChanges());
    });

    [Fact]
    public Task PostgreSql_scheduled_occurrence_empty_down_up_preserves_released_run_and_management_history_then_initializes_real_weekly_due() =>
        RunOccurrenceAsync(async (f, subject, clock, ct) =>
    {
        await using var db = f.OpenTenant(); var manualCommand = f.Command("occurrence-down-manual");
        var manualCurrent = OccurrenceCurrent(subject);
        var manual = await f.Service().AdmitManualAsync(db, f.Target, manualCommand, manualCurrent, ct);
        var schedule = await CreateOccurrenceScheduleAsync(f, subject, clock, ct,
            recurrence: value => value with { RecurrenceRule = "FREQ=WEEKLY;BYDAY=MO", AnchorUtc = value.AnchorUtc.AddDays(-2) });
        var migration = await OccurrenceMigrationAsync(db, ct); var baseline = await OccurrenceDurableHistoryAsync(f, ct, excludeNewSchema: true);
        db.ChangeTracker.Clear(); await db.GetService<IMigrator>().MigrateAsync(migration.Previous, ct);
        Assert.Equal(baseline, await OccurrenceDurableHistoryAsync(f, ct, excludeNewSchema: true));
        await db.GetService<IMigrator>().MigrateAsync(migration.Latest, ct); db.ChangeTracker.Clear();
        Assert.Equal(baseline, await OccurrenceDurableHistoryAsync(f, ct, excludeNewSchema: true));
        var root = await db.ArtimationRunSchedules.AsNoTracking().SingleAsync(ct); Assert.False(root.CursorInitialized);
        Assert.Equal(root.CurrentVersionNumber, root.CursorVersionNumber); Assert.Null(root.NextOccurrenceUtc); Assert.Null(root.NextEvaluationAtUtc);
        var canonical = ArtimationRunOccurrenceRules.FirstAtOrAfter(schedule.Version.Recurrence, schedule.Version.Recurrence.AnchorUtc)!.Value;
        Assert.Equal(DayOfWeek.Monday, canonical.DayOfWeek); clock.Now = canonical;
        var result = await OccurrenceService(f, clock).AdmitScheduledAsync(db, f.Target,
            new(schedule.Id, schedule.Version.Id, schedule.Version.Fingerprint, canonical), ct);
        Assert.Equal("Queued", result.Outcome); Assert.Equal(canonical, result.ScheduledForUtc); await AssertOccurrenceRowsAsync(db, 1, 2, ct);
        db.ChangeTracker.Clear(); var replay = await f.Service().AdmitManualAsync(db, f.Target, manualCommand, manualCurrent, ct);
        Assert.True(replay.WasReplay); Assert.Equal(manual.AdmissionId, replay.AdmissionId); Assert.Equal(manual.Job.Id, replay.Job.Id);
        root = await db.ArtimationRunSchedules.AsNoTracking().SingleAsync(ct); Assert.True(root.CursorInitialized); Assert.Equal(canonical.AddDays(7), root.NextOccurrenceUtc);
        Assert.False(db.Database.HasPendingModelChanges());
    }, direct: true);

    private sealed class OccurrenceCommittedGate : DbTransactionInterceptor
    {
        private readonly TaskCompletionSource<bool> _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task Entered => _entered.Task;
        public void Release() => _release.TrySetResult(true);
        public override async Task TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData eventData,
            CancellationToken cancellationToken = default)
        { _entered.TrySetResult(true); await _release.Task.WaitAsync(cancellationToken); }
    }
    private static async Task<string> OccurrenceDurableHistoryAsync(Fixture f, CancellationToken ct, bool excludeNewSchema = false, bool excludeBatchSchema = false)
    {
        await using var sql = await f.OpenConnectionAsync(true, ct); await using var command = sql.CreateCommand();
        var receipt = excludeNewSchema ? "to_jsonb(r) - ARRAY['ScheduleId','ScheduleVersionId','ScheduleFingerprint','ScheduledForUtc']::text[]" : "to_jsonb(r)";
        if (excludeNewSchema || excludeBatchSchema)
        {
            // Later additive Bulk pins are absent during this older migration rollback.
            // Omit their shape only after proving that no actual Bulk provenance is hidden.
            command.CommandText = "SELECT EXISTS(SELECT 1 FROM artimation_run_admissions r WHERE " +
                "r.\"OperationKind\"='Bulk' OR (to_jsonb(r)->>'BatchId') IS NOT NULL OR (to_jsonb(r)->>'BatchItemId') IS NOT NULL OR " +
                "(to_jsonb(r)->>'BatchFingerprint') IS NOT NULL OR (to_jsonb(r)->>'BatchItemFingerprint') IS NOT NULL)";
            Assert.False((bool)(await command.ExecuteScalarAsync(ct))!);
            receipt += " - ARRAY['BatchId','BatchItemId','BatchFingerprint','BatchItemFingerprint']::text[]";
        }
        var root = excludeNewSchema ? "to_jsonb(s) - ARRAY['CursorVersionNumber','CursorInitialized','NextOccurrenceUtc','NextEvaluationAtUtc']::text[]" : "to_jsonb(s)";
        var occurrences = excludeNewSchema ? "'[]'::jsonb" : "COALESCE((SELECT jsonb_agg(to_jsonb(o) ORDER BY o.\"Id\") FROM artimation_run_schedule_occurrences o),'[]'::jsonb)";
        // Only fixed known SQL expressions are composed. Both baselines/comparisons are fresh PostgreSQL JSONB reads;
        // legacy projections deliberately exclude only columns absent while reversing this new migration.
        command.CommandText = "SELECT jsonb_build_object('receipts',COALESCE((SELECT jsonb_agg(" + receipt + " ORDER BY r.\"Id\") FROM artimation_run_admissions r),'[]'::jsonb)," +
            "'schedules',COALESCE((SELECT jsonb_agg(" + root + " ORDER BY s.\"Id\") FROM artimation_run_schedules s),'[]'::jsonb)," +
            "'versions',COALESCE((SELECT jsonb_agg(to_jsonb(v) ORDER BY v.\"Id\") FROM artimation_run_schedule_versions v),'[]'::jsonb)," +
            "'scheduleAudit',COALESCE((SELECT jsonb_agg(to_jsonb(a) ORDER BY a.\"Id\") FROM artimation_run_schedule_audit a),'[]'::jsonb)," +
            "'jobs',COALESCE((SELECT jsonb_agg(to_jsonb(j) ORDER BY j.\"Id\") FROM artimation_jobs j),'[]'::jsonb)," +
            "'bindings',COALESCE((SELECT jsonb_agg(to_jsonb(b) ORDER BY b.\"Id\") FROM artimation_execution_bindings b),'[]'::jsonb)," +
            "'audit',COALESCE((SELECT jsonb_agg(to_jsonb(a) ORDER BY a.\"Id\") FROM artimation_audit_events a),'[]'::jsonb)," +
            "'nodes',COALESCE((SELECT jsonb_agg(to_jsonb(n) ORDER BY n.\"Id\") FROM artimation_job_node_states n),'[]'::jsonb)," +
            "'transitions',COALESCE((SELECT jsonb_agg(to_jsonb(t) ORDER BY t.\"Id\") FROM artimation_job_transitions t),'[]'::jsonb)," +
            "'occurrences'," + occurrences + ")::text";
        return ArtimationFingerprint.CanonicalizeJson((string)(await command.ExecuteScalarAsync(ct))!);
    }
}