using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Scheduling;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_schedule_management_full_migrations_jsonb_microsecond_pins_and_pure_preview_survive_restart() => RunAsync(async (f, ct) =>
    {
        var current = ScheduleCurrent(f); var service = ScheduleService(f);
        await using var db = f.OpenTenant();
        await ScheduleMigrationAsync(db, ct);
        var selection = await SeedTypedSchedulePublicationAsync(f, db, f.Target, false, ct);
        db.ChangeTracker.Clear();
        var recurrence = ScheduleDraft(f).Recurrence with { AnchorUtc = ScheduleDraft(f).Recurrence.AnchorUtc.AddTicks(19),
            EndsAtUtc = ScheduleDraft(f).Recurrence.AnchorUtc.AddDays(3).AddTicks(19), MisfirePolicy = "SkipMissed", MisfireGraceSeconds = 600 };
        var draft = new ArtimationRunScheduleDraft("Typed JSONB schedule", selection, recurrence);
        var beforeAudit = await db.ArtimationAuditEvents.CountAsync(ct);
        var preview = await service.PreviewAsync(db, f.Target, draft, current, recurrence.AnchorUtc.AddTicks(-9), 25, ct);
        Assert.Equal(3, preview.OccurrencesUtc.Count); Assert.Equal("ConnectivityNotTested", preview.ConnectivityStatus);
        await AssertScheduleRowsAsync(db, 0, 0, 0, ct); await AssertAtomicCountsAsync(db, 0, ct);
        Assert.Equal(beforeAudit, await db.ArtimationAuditEvents.CountAsync(ct)); Assert.False(db.ChangeTracker.HasChanges());
        var created = await service.CreateAsync(db, f.Target, new("pg-daily-jsonb", draft), current, ct);
        await using var restart = f.OpenTenant();
        var state = await service.GetAsync(restart, f.Target, created.Id, current, ct);
        Assert.Equal(created, state); await AssertScheduleRowsAsync(restart, 1, 1, 1, ct); await AssertAtomicCountsAsync(restart, 0, ct);
        var version = await restart.ArtimationRunScheduleVersions.AsNoTracking().SingleAsync(ct);
        Assert.Equal(ArtimationRunScheduleFingerprint.Compute(version), version.Fingerprint);
        Assert.Equal(ArtimationFingerprint.CanonicalizeJson(selection.InitialVariablesJson), ArtimationFingerprint.CanonicalizeJson(version.InitialVariablesJson));
        Assert.Equal(ArtimationFingerprint.CanonicalizeJson(JsonSerializer.Serialize(selection.SchedulingLimits, new JsonSerializerOptions(JsonSerializerDefaults.Web))),
            ArtimationFingerprint.CanonicalizeJson(version.SchedulingLimitsJson!));
        Assert.Equal(0, version.CreatedAtUtc.Ticks % 10); Assert.Equal(0, version.AnchorUtc.Ticks % 10); Assert.Equal(0, version.EndsAtUtc!.Value.Ticks % 10);
        Assert.Equal(recurrence.AnchorUtc.AddTicks(-9), version.AnchorUtc); Assert.Equal(600, version.MisfireGraceSeconds);
        Assert.Equal(f.UserId, version.RequestedByUserId); Assert.Equal(f.ActorOrganizationId, version.ActorOrganizationId);
        Assert.Equal(f.Target, version.TargetOrganizationId); Assert.Equal(f.AccessGrantId, version.AccessGrantId);
        Assert.DoesNotContain("secretref:", JsonSerializer.Serialize(state), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("InitialVariablesJson", JsonSerializer.Serialize(state), StringComparison.OrdinalIgnoreCase);
        Assert.Null(restart.Database.CurrentTransaction);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_schedule_management_same_key_race_has_one_atomic_winner_and_one_typed_conflict(bool legacy) => RunAsync(async (f, ct) =>
    {
        var barrier = legacy ? new FirstScheduleReadBarrier() : null; var gate = legacy ? null : new CommitGate();
        await using var firstDb = f.OpenTenant((IInterceptor?)barrier ?? gate); await using var secondDb = f.OpenTenant(barrier);
        var service = ScheduleService(f); var current = ScheduleCurrent(f); var command = new CreateArtimationRunScheduleCommand("pg-key-race", ScheduleDraft(f, legacy));
        var first = ObserveScheduleAsync(() => service.CreateAsync(firstDb, f.Target, command, current, ct));
        Task<(ArtimationRunScheduleState? State, Exception? Error)>? second = null;
        try
        {
            if (gate is not null)
            {
                await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct);
                await secondDb.Database.OpenConnectionAsync(ct); var pid = ((NpgsqlConnection)secondDb.Database.GetDbConnection()).ProcessID;
                second = ObserveScheduleAsync(() => service.CreateAsync(secondDb, f.Target, command, current, ct));
                await f.WaitForBlockingAsync(pid, ct); Assert.False(second.IsCompleted);
                await using (var outside = f.OpenTenant()) await AssertScheduleRowsAsync(outside, 0, 0, 0, ct);
                gate.Release();
            }
            else second = ObserveScheduleAsync(() => service.CreateAsync(secondDb, f.Target, command, current, ct));
            var results = await Task.WhenAll(first, second!).WaitAsync(TimeSpan.FromSeconds(30), ct);
            var winner = Assert.Single(results, item => item.State is not null); var loser = Assert.Single(results, item => item.Error is not null);
            var error = Assert.IsType<ArtimationRunScheduleException>(loser.Error);
            Assert.Equal(409, error.StatusCode); Assert.Equal("artimation.schedule.key_conflict", error.Code);
            if (barrier is not null) Assert.Equal(2, barrier.InitialReadCount);
            Assert.Empty((results[0].Error is not null ? firstDb : secondDb).ChangeTracker.Entries());
            await using var restart = f.OpenTenant(); await AssertScheduleRowsAsync(restart, 1, 1, 1, ct); await AssertAtomicCountsAsync(restart, 0, ct);
            Assert.Equal(winner.State, await service.GetAsync(restart, f.Target, winner.State!.Id, current, ct));
            // The losing context remains reusable after actual unique rollback or fresh serialized conflict.
            var loserDb = results[0].Error is not null ? firstDb : secondDb;
            await service.CreateAsync(loserDb, f.Target, command with { Key = "pg-key-race-reuse" }, current, ct);
            await AssertScheduleRowsAsync(restart, 2, 2, 2, ct);
        }
        finally
        {
            gate?.Release(); await first; if (second is not null) await second;
        }
        Assert.Null(firstDb.Database.CurrentTransaction); Assert.Null(secondDb.Database.CurrentTransaction);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_schedule_management_same_token_publications_append_one_version_and_rollback_the_loser(bool legacy) => RunAsync(async (f, ct) =>
    {
        var service = ScheduleService(f); var current = ScheduleCurrent(f); ArtimationRunScheduleState root;
        await using (var seed = f.OpenTenant()) root = await service.CreateAsync(seed, f.Target, new("pg-version-race", ScheduleDraft(f, legacy)), current, ct);
        var gate = new CommitGate(); await using var firstDb = f.OpenTenant(gate); await using var secondDb = f.OpenTenant();
        var first = ObserveScheduleAsync(() => service.PublishVersionAsync(firstDb, f.Target,
            new(root.Id, root.ConcurrencyToken, ScheduleDraft(f, legacy) with { Name = "First immutable version" }), current, ct));
        Task<(ArtimationRunScheduleState? State, Exception? Error)>? second = null;
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct);
            await secondDb.Database.OpenConnectionAsync(ct); var pid = ((NpgsqlConnection)secondDb.Database.GetDbConnection()).ProcessID;
            second = ObserveScheduleAsync(() => service.PublishVersionAsync(secondDb, f.Target,
                new(root.Id, root.ConcurrencyToken, ScheduleDraft(f, legacy) with { Name = "Second immutable version" }), current, ct));
            await f.WaitForBlockingAsync(pid, ct); Assert.False(second.IsCompleted);
            await using (var outside = f.OpenTenant()) await AssertScheduleRowsAsync(outside, 1, 1, 1, ct);
            gate.Release(); var results = await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(30), ct);
            Assert.NotNull(results[0].State); Assert.Null(results[0].Error);
            var conflict = Assert.IsType<ArtimationRunScheduleException>(results[1].Error); Assert.Equal("artimation.schedule.concurrency_conflict", conflict.Code);
            Assert.Empty(secondDb.ChangeTracker.Entries());
            await using var restart = f.OpenTenant(); await AssertScheduleRowsAsync(restart, 1, 2, 2, ct);
            var state = await service.GetAsync(restart, f.Target, root.Id, current, ct); Assert.Equal(2, state.CurrentVersionNumber);
            var history = await service.HistoryAsync(restart, f.Target, root.Id, current, cancellationToken: ct);
            Assert.Equal(new[] { 2, 1 }, history.Items.Select(value => value.VersionNumber)); Assert.Equal(root.Version, history.Items[1]);
            // Stale loser is reusable, but only a newly loaded token can append another version.
            await service.PublishVersionAsync(secondDb, f.Target, new(root.Id, state.ConcurrencyToken, ScheduleDraft(f, legacy)), current, ct);
            await AssertScheduleRowsAsync(restart, 1, 3, 3, ct); await AssertAtomicCountsAsync(restart, 0, ct);
        }
        finally { gate.Release(); await first; if (second is not null) await second; }
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_schedule_management_commit_failure_rolls_back_root_version_audit_and_allows_context_reuse(bool legacy) => RunAsync(async (f, ct) =>
    {
        var failure = new FailingCommit { Armed = true }; await using var db = f.OpenTenant(failure);
        var service = ScheduleService(f); var current = ScheduleCurrent(f); var command = new CreateArtimationRunScheduleCommand("pg-rollback", ScheduleDraft(f, legacy));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync(db, f.Target, command, current, ct));
        Assert.Null(db.Database.CurrentTransaction); Assert.Empty(db.ChangeTracker.Entries());
        await using (var outside = f.OpenTenant()) { await AssertScheduleRowsAsync(outside, 0, 0, 0, ct); await AssertAtomicCountsAsync(outside, 0, ct); }
        failure.Armed = false; var state = await service.CreateAsync(db, f.Target, command, current, ct);
        await using var restart = f.OpenTenant(); await AssertScheduleRowsAsync(restart, 1, 1, 1, ct);
        Assert.Equal(state, await service.GetAsync(restart, f.Target, state.Id, current, ct));
        failure.Armed = true;
        var publication = new PublishArtimationRunScheduleVersionCommand(state.Id, state.ConcurrencyToken,
            ScheduleDraft(f, legacy) with { Name = "Rollback immutable publication" });
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.PublishVersionAsync(db, f.Target, publication, current, ct));
        Assert.Null(db.Database.CurrentTransaction); Assert.Empty(db.ChangeTracker.Entries());
        await AssertScheduleRowsAsync(restart, 1, 1, 1, ct);
        Assert.Equal(state, await service.GetAsync(restart, f.Target, state.Id, current, ct));
        failure.Armed = false;
        var published = await service.PublishVersionAsync(db, f.Target, publication, current, ct);
        Assert.Equal(2, published.CurrentVersionNumber); await AssertScheduleRowsAsync(restart, 1, 2, 2, ct);
        await AssertAtomicCountsAsync(restart, 0, ct);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_schedule_management_rejects_caller_transaction_and_preserves_uncommitted_work(bool legacy) => RunAsync(async (f, ct) =>
    {
        await using var db = f.OpenTenant(); await using var caller = await db.Database.BeginTransactionAsync(ct);
        var pending = f.Audit("acceptance.schedule.caller"); db.ArtimationAuditEvents.Add(pending); await db.SaveChangesAsync(ct);
        var service = ScheduleService(f); var current = ScheduleCurrent(f);
        var error = await Assert.ThrowsAsync<ArtimationRunScheduleException>(() => service.CreateAsync(db, f.Target,
            new("pg-caller-transaction", ScheduleDraft(f, legacy)), current, ct));
        Assert.Equal("artimation.schedule.transaction_conflict", error.Code); Assert.Same(caller, db.Database.CurrentTransaction);
        Assert.Same(pending, Assert.Single(db.ChangeTracker.Entries<ArtimationAuditEvent>()).Entity); Assert.Equal(EntityState.Unchanged, db.Entry(pending).State);
        await using (var outside = f.OpenTenant())
        {
            await AssertScheduleRowsAsync(outside, 0, 0, 0, ct);
            Assert.Empty(await outside.ArtimationAuditEvents.Where(value => value.EventType == pending.EventType).ToArrayAsync(ct));
        }
        await caller.CommitAsync(ct);
        Assert.Equal(pending.Id, (await db.ArtimationAuditEvents.AsNoTracking().SingleAsync(value => value.EventType == pending.EventType, ct)).Id);
        await AssertScheduleRowsAsync(db, 0, 0, 0, ct);
        // Dirty caller state is rejected before clearing as well, including pure preview.
        var dirty = f.Audit("acceptance.schedule.dirty"); db.ArtimationAuditEvents.Add(dirty);
        var dirtyError = await Assert.ThrowsAsync<ArtimationRunScheduleException>(() => service.PreviewAsync(db, f.Target,
            ScheduleDraft(f, legacy), current, ScheduleDraft(f, legacy).Recurrence.AnchorUtc, cancellationToken: ct));
        Assert.Equal("artimation.schedule.unit_of_work_dirty", dirtyError.Code); Assert.Equal(EntityState.Added, db.Entry(dirty).State);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_schedule_management_paused_intent_cannot_resume_after_source_or_legacy_revocation(bool legacy) => RunAsync(async (f, ct) =>
    {
        var service = ScheduleService(f); var current = ScheduleCurrent(f); ArtimationRunScheduleState paused;
        await using (var db = f.OpenTenant())
        {
            var created = await service.CreateAsync(db, f.Target, new("pg-pause-revoke", ScheduleDraft(f, legacy)), current, ct);
            paused = await service.PauseAsync(db, f.Target, new(created.Id, created.ConcurrencyToken), current, ct);
            var published = await service.PublishVersionAsync(db, f.Target, new(paused.Id, paused.ConcurrencyToken,
                ScheduleDraft(f, legacy) with { Name = "New version while paused" }), current, ct);
            Assert.Equal("Paused", published.Status); Assert.Equal(2, published.CurrentVersionNumber);
            var resumed = await service.ResumeAsync(db, f.Target, new(published.Id, published.ConcurrencyToken), current, ct);
            Assert.Equal("Active", resumed.Status); Assert.Equal(published.Version, resumed.Version);
            paused = await service.PauseAsync(db, f.Target, new(resumed.Id, resumed.ConcurrencyToken), current, ct);
            await AssertScheduleRowsAsync(db, 1, 2, 5, ct);
        }
        await using (var connection = await f.OpenConnectionAsync(legacy, ct))
        {
            await using var mutation = connection.CreateCommand();
            mutation.CommandText = legacy
                ? """UPDATE artimation_connections SET "Status" = 'Disabled', "ConcurrencyToken" = @token WHERE "Id" = @id"""
                : """UPDATE application_user_sync_sources SET "ConcurrencyToken" = @token WHERE "Id" = @id""";
            mutation.Parameters.AddWithValue("id", legacy ? f.LegacyId : f.SourceId); mutation.Parameters.AddWithValue("token", Guid.NewGuid());
            Assert.Equal(1, await mutation.ExecuteNonQueryAsync(ct));
        }
        await using var restart = f.OpenTenant();
        var denied = await Assert.ThrowsAsync<ArtimationPolicyException>(() => service.ResumeAsync(restart, f.Target,
            new(paused.Id, paused.ConcurrencyToken), current, ct));
        Assert.Equal(legacy ? "artimation.connection.execution.invalid" : "artimation.connection.source.not_current", denied.Code);
        Assert.Equal(paused, await service.GetAsync(restart, f.Target, paused.Id, current, ct)); await AssertScheduleRowsAsync(restart, 1, 2, 5, ct);
        var retired = await service.RetireAsync(restart, f.Target, new(paused.Id, paused.ConcurrencyToken), current, ct);
        Assert.Equal("Retired", retired.Status); await AssertScheduleRowsAsync(restart, 1, 2, 6, ct); await AssertAtomicCountsAsync(restart, 0, ct);
    });
}