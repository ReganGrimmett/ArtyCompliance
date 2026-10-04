using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_schedule_management_source_or_legacy_revocation_waits_for_atomic_commit(bool legacy) => RunAsync(async (f, ct) =>
    {
        var gate = new CommitGate(); await using var db = f.OpenTenant(gate);
        var service = ScheduleService(f); var current = ScheduleCurrent(f); var command = new CreateArtimationRunScheduleCommand("pg-source-fence", ScheduleDraft(f, legacy));
        var creation = service.CreateAsync(db, f.Target, command, current, ct);
        await using var revoker = await f.OpenConnectionAsync(legacy, ct); await using var mutation = revoker.CreateCommand();
        mutation.CommandTimeout = 30;
        mutation.CommandText = legacy
            ? """UPDATE artimation_connections SET "Status" = 'Disabled', "ConcurrencyToken" = @token WHERE "Id" = @id"""
            : """UPDATE application_user_sync_sources SET "ConcurrencyToken" = @token WHERE "Id" = @id""";
        mutation.Parameters.AddWithValue("id", legacy ? f.LegacyId : f.SourceId); mutation.Parameters.AddWithValue("token", Guid.NewGuid());
        Task<int>? revocation = null; ArtimationRunScheduleState? committed = null;
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct);
            await using (var outside = f.OpenTenant()) await AssertScheduleRowsAsync(outside, 0, 0, 0, ct);
            revocation = mutation.ExecuteNonQueryAsync(ct); await f.WaitForBlockingAsync(revoker.ProcessID, ct); Assert.False(revocation.IsCompleted);
            gate.Release(); committed = await creation.WaitAsync(TimeSpan.FromSeconds(20), ct);
            Assert.Equal(1, await revocation.WaitAsync(TimeSpan.FromSeconds(15), ct));
        }
        finally { gate.Release(); try { await creation; } finally { if (revocation is not null) await revocation; } }
        Assert.Null(db.Database.CurrentTransaction);
        await using var restart = f.OpenTenant(); await AssertScheduleRowsAsync(restart, 1, 1, 1, ct); await AssertAtomicCountsAsync(restart, 0, ct);
        Assert.Equal(committed, await service.GetAsync(restart, f.Target, committed!.Id, current, ct));
        var denied = await Assert.ThrowsAsync<ArtimationPolicyException>(() => service.CreateAsync(restart, f.Target,
            command with { Key = "pg-source-fence-denied" }, current, ct));
        Assert.Equal(legacy ? "artimation.connection.execution.invalid" : "artimation.connection.source.not_current", denied.Code);
        await AssertScheduleRowsAsync(restart, 1, 1, 1, ct); Assert.False(restart.ChangeTracker.HasChanges());
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task PostgreSql_schedule_management_queued_organization_writer_cannot_deadlock_or_pass_held_authority(bool legacy) => RunAsync(async (f, ct) =>
    {
        var production = new ArtimationPublishedRecipeAdmissionResolver(f.ControlPlanes, f.RuntimeTenants);
        // Source: pause before publication while Connection owns Target SHARE. Legacy: pause after publication owns the only Target SHARE.
        var gate = new SchedulePublicationGate(production, afterAcquire: legacy);
        var service = ScheduleService(f, gate); var current = ScheduleCurrent(f);
        await using var db = f.OpenTenant(); using var operationDeadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var creation = service.CreateAsync(db, f.Target, new("pg-organization-fence", ScheduleDraft(f, legacy)), current, operationDeadline.Token);
        await using var revoker = await f.OpenConnectionAsync(false, ct); await using var disable = revoker.CreateCommand();
        disable.CommandTimeout = 30; disable.CommandText = """UPDATE organizations SET "IsActive" = FALSE WHERE "Id" = @id""";
        disable.Parameters.AddWithValue("id", f.Target); Task<int>? revocation = null;
        try
        {
            await gate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct);
            var held = Assert.IsType<ArtimationConnectionAuthorityLease>(gate.Connection);
            Assert.False(held.IsCommitted); Assert.Equal(!legacy, held.OwnsTenantTransaction);
            Assert.Equal(f.Target, held.State.Descriptor.TargetOrganizationId);
            revocation = disable.ExecuteNonQueryAsync(ct); await f.WaitForBlockingAsync(revoker.ProcessID, ct); Assert.False(revocation.IsCompleted);
            await using (var outside = f.OpenTenant()) await AssertScheduleRowsAsync(outside, 0, 0, 0, ct);
            gate.Release();
            // A second independent SHARE behind the queued UPDATE self-waits here. The real service must finish and release first.
            await creation.WaitAsync(TimeSpan.FromSeconds(15), ct);
            Assert.Equal(1, await revocation.WaitAsync(TimeSpan.FromSeconds(15), ct)); Assert.True(held.IsCommitted);
        }
        finally
        {
            gate.Release(); if (!creation.IsCompleted) operationDeadline.Cancel();
            try { await creation; } catch (OperationCanceledException) when (operationDeadline.IsCancellationRequested) { }
            finally { if (revocation is not null) await revocation.WaitAsync(TimeSpan.FromSeconds(15), ct); }
        }
        await using var restart = f.OpenTenant(); await AssertScheduleRowsAsync(restart, 1, 1, 1, ct); await AssertAtomicCountsAsync(restart, 0, ct);
        var error = await Record.ExceptionAsync(() => ScheduleService(f).CreateAsync(restart, f.Target,
            new("pg-organization-denied", ScheduleDraft(f, legacy)), current, ct));
        Assert.True(error is ArtimationPolicyException or ArtimationRunAdmissionException);
        await AssertScheduleRowsAsync(restart, 1, 1, 1, ct);
    });

    [Fact]
    public Task PostgreSql_schedule_management_provider_recipe_uses_a_distinct_canonical_owner_without_target_or_history_leakage() => RunScheduleOwnerAsync(async (f, ownerDatabase, ct) =>
    {
        await using var ownerDb = new TenantDbContext(ownerDatabase.Options<TenantDbContext>());
        Assert.False(ownerDb.Database.HasPendingModelChanges());
        var owner = Guid.NewGuid();
        await using (var centralConnection = await f.OpenConnectionAsync(false, ct))
        await using (var central = new ArtyDbContext(new DbContextOptionsBuilder<ArtyDbContext>().UseNpgsql(centralConnection).Options))
        {
            central.Organizations.Add(new Organization { Id = owner, Name = "Synthetic canonical Provider", Slug = "sched-owner-" + owner.ToString("N") });
            await central.SaveChangesAsync(ct);
        }
        var selection = await SeedTypedSchedulePublicationAsync(f, ownerDb, owner, true, ct); ownerDb.ChangeTracker.Clear();
        var scopes = new ScheduleOwnerScopes(owner, ownerDatabase);
        var service = ScheduleService(f, new ArtimationPublishedRecipeAdmissionResolver(f.ControlPlanes, scopes)); var current = ScheduleCurrent(f);
        var draft = ScheduleDraft(f) with { Selection = selection }; ArtimationRunScheduleState created;
        await using (var targetDb = f.OpenTenant()) created = await service.CreateAsync(targetDb, f.Target, new("pg-provider-owner", draft), current, ct);
        Assert.Equal(new[] { owner }, scopes.Requested); Assert.Equal(owner, created.Version.RecipeOwnerOrganizationId);
        Assert.NotEqual(owner, created.TargetOrganizationId); Assert.Equal(f.Target, created.TargetOrganizationId);
        await AssertScheduleRowsAsync(ownerDb, 0, 0, 0, ct); Assert.Empty(await ownerDb.ArtimationJobs.ToArrayAsync(ct));
        Assert.Empty(await ownerDb.ArtimationExecutionBindings.ToArrayAsync(ct)); Assert.Empty(await ownerDb.ArtimationRunAdmissions.ToArrayAsync(ct));
        await using var restart = f.OpenTenant();
        var audit = Assert.Single((await service.AuditAsync(restart, f.Target, created.Id, current, cancellationToken: ct)).Items);
        Assert.Equal(f.ActorOrganizationId, audit.ActorOrganizationId); Assert.Equal(f.Target, audit.TargetOrganizationId); Assert.Equal(f.AccessGrantId, audit.AccessGrantId);
        var foreign = current with { TargetOrganizationId = f.ForeignTarget, ActorOrganizationId = f.ForeignTarget,
            AccessPath = AccessPath.DirectMember, Designation = null, AccessGrantId = null };
        await Assert.ThrowsAsync<ArtimationNotFoundException>(() => service.GetAsync(restart, f.ForeignTarget, created.Id, foreign, ct));
        await Assert.ThrowsAsync<ArtimationNotFoundException>(() => service.GetVersionAsync(restart, f.Target, created.Id, Guid.NewGuid(), current, ct));
        // A complete imported Artifact deliberately pins the wrong canonical owner; its own hash is valid, but the exact Recipe is absent in that owner.
        var wrongOwnerSelection = await SeedTypedSchedulePublicationAsync(f, ownerDb, owner, true, ct, artifactOwner: f.Target);
        await Assert.ThrowsAsync<ArtimationNotFoundException>(() => service.CreateAsync(restart, f.Target,
            new("pg-provider-wrong-owner", draft with { Selection = wrongOwnerSelection }), current, ct));
        Assert.Equal(new[] { owner }, scopes.Requested);
        await AssertScheduleRowsAsync(restart, 1, 1, 1, ct); await AssertAtomicCountsAsync(restart, 0, ct);
        await using (var centralConnection = await f.OpenConnectionAsync(false, ct))
        {
            await using var retireOwner = centralConnection.CreateCommand();
            retireOwner.CommandText = """UPDATE organizations SET "IsActive" = FALSE WHERE "Id" = @id"""; retireOwner.Parameters.AddWithValue("id", owner);
            Assert.Equal(1, await retireOwner.ExecuteNonQueryAsync(ct));
        }
        var ownerDenied = await Assert.ThrowsAsync<ArtimationRunAdmissionException>(() => service.CreateAsync(restart, f.Target,
            new("pg-provider-disabled-owner", draft), current, ct));
        Assert.Equal(409, ownerDenied.StatusCode); Assert.Equal(created.Version, await service.GetVersionAsync(restart, f.Target, created.Id, created.Version.Id, current, ct));
        await AssertScheduleRowsAsync(restart, 1, 1, 1, ct);
    });

    [Fact]
    public Task PostgreSql_schedule_management_database_enforces_scoped_references_unique_versions_policy_bounds_and_immutable_history() => RunAsync(async (f, ct) =>
    {
        var service = ScheduleService(f); var current = ScheduleCurrent(f); ArtimationRunScheduleState first; ArtimationRunScheduleState other;
        await using (var db = f.OpenTenant())
        {
            first = await service.CreateAsync(db, f.Target, new("pg-scope-one", ScheduleDraft(f)), current, ct);
            other = await service.CreateAsync(db, f.Target, new("pg-scope-two", ScheduleDraft(f)), current, ct);
            db.ChangeTracker.Clear();
            (await db.ArtimationRunScheduleVersions.SingleAsync(value => value.Id == first.Version.Id, ct)).Name = "Mutated published history";
            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync(ct)); db.ChangeTracker.Clear();
            db.ArtimationRunScheduleAudits.Remove(await db.ArtimationRunScheduleAudits.SingleAsync(value => value.ScheduleId == first.Id, ct));
            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync(ct)); db.ChangeTracker.Clear();
        }
        await using var sql = await f.OpenConnectionAsync(true, ct);
        async Task RejectAsync(string statement, string code, params (string Name, object Value)[] parameters)
        {
            await using var command = sql.CreateCommand(); command.CommandText = statement;
            foreach (var parameter in parameters) command.Parameters.AddWithValue(parameter.Name, parameter.Value);
            var error = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync(ct)); Assert.Equal(code, error.SqlState);
        }
        await RejectAsync("""UPDATE artimation_run_schedule_versions SET "TargetOrganizationId" = @foreign WHERE "Id" = @id""",
            PostgresErrorCodes.ForeignKeyViolation, ("foreign", f.ForeignTarget), ("id", first.Version.Id));
        await RejectAsync("""UPDATE artimation_run_schedule_versions SET "ConnectionVersionId" = @version WHERE "Id" = @id""",
            PostgresErrorCodes.ForeignKeyViolation, ("version", f.LegacyVersionId), ("id", first.Version.Id));
        await RejectAsync("""UPDATE artimation_run_schedule_audit SET "ScheduleId" = @other WHERE "ScheduleId" = @id""",
            PostgresErrorCodes.ForeignKeyViolation, ("other", other.Id), ("id", first.Id));
        await RejectAsync("""UPDATE artimation_run_schedule_versions SET "AuthorizerAssessmentId" = @assessment WHERE "Id" = @id""",
            PostgresErrorCodes.CheckViolation, ("assessment", Guid.NewGuid()), ("id", first.Version.Id));
        await RejectAsync("""UPDATE artimation_run_schedule_versions SET "MisfireGraceSeconds" = 86401 WHERE "Id" = @id""",
            PostgresErrorCodes.CheckViolation, ("id", first.Version.Id));
        await RejectAsync("""UPDATE artimation_run_schedules SET "Key" = @key WHERE "Id" = @id""",
            PostgresErrorCodes.UniqueViolation, ("key", other.Key), ("id", first.Id));
        await RejectAsync("""DELETE FROM artimation_run_schedules WHERE "Id" = @id""",
            PostgresErrorCodes.ForeignKeyViolation, ("id", first.Id));
        await RejectAsync("""DELETE FROM artimation_connection_versions WHERE "Id" = @id""",
            PostgresErrorCodes.ForeignKeyViolation, ("id", f.RuntimeVersionId));
        await using var metadata = f.OpenTenant();
        var entity = metadata.Model.FindEntityType(typeof(ArtimationRunScheduleVersion))!;
        var store = StoreObjectIdentifier.Table(entity.GetTableName()!, entity.GetSchema());
        static string QuoteSchedule(string name) => "\"" + name.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        var columns = entity.GetProperties().OrderBy(property => property.Name).ToArray();
        // Only quoted trusted model metadata is interpolated; all row identities remain bound SQL parameters.
        var duplicate = "INSERT INTO artimation_run_schedule_versions (" + string.Join(",", columns.Select(property => QuoteSchedule(property.GetColumnName(store)!))) +
            ") SELECT " + string.Join(",", columns.Select(property => property.IsPrimaryKey() ? "@newId" : QuoteSchedule(property.GetColumnName(store)!))) +
            " FROM artimation_run_schedule_versions WHERE \"Id\" = @id";
        await RejectAsync(duplicate, PostgresErrorCodes.UniqueViolation, ("newId", Guid.NewGuid()), ("id", first.Version.Id));
        await AssertScheduleRowsAsync(metadata, 2, 2, 2, ct); Assert.Equal(first, await service.GetAsync(metadata, f.Target, first.Id, current, ct));
    });

    [Fact]
    public Task PostgreSql_schedule_management_down_up_drops_only_new_intent_and_preserves_full_manual_execution_history() => RunAsync(async (f, ct) =>
    {
        await using var db = f.OpenTenant();
        var manual = await f.Service().AdmitManualAsync(db, f.Target, f.Command("pg-schedule-down-manual"), f.Current, ct);
        var service = ScheduleService(f); var current = ScheduleCurrent(f);
        await service.CreateAsync(db, f.Target, new("pg-down-up-intent", ScheduleDraft(f)), current, ct); db.ChangeTracker.Clear();
        var migration = await ScheduleMigrationAsync(db, ct);
        async Task<string> ReleasedScheduleReceiptsAsync()
        {
            await using var connection = await f.OpenConnectionAsync(true, ct);
            await using var sql = connection.CreateCommand();
            sql.CommandText = """
                SELECT EXISTS(SELECT 1 FROM artimation_run_admissions r WHERE
                    r."OperationKind"='Bulk' OR (to_jsonb(r)->>'BatchId') IS NOT NULL OR
                    (to_jsonb(r)->>'BatchItemId') IS NOT NULL OR (to_jsonb(r)->>'BatchFingerprint') IS NOT NULL OR
                    (to_jsonb(r)->>'BatchItemFingerprint') IS NOT NULL)
                """;
            Assert.False((bool)(await sql.ExecuteScalarAsync(ct))!);
            sql.CommandText = """
                SELECT COALESCE(jsonb_agg(to_jsonb(r) - ARRAY['ScheduleId','ScheduleVersionId','ScheduleFingerprint','ScheduledForUtc','BatchId','BatchItemId','BatchFingerprint','BatchItemFingerprint']::text[] ORDER BY r."Id"),'[]'::jsonb)::text
                FROM artimation_run_admissions r
                """;
            return ArtimationFingerprint.CanonicalizeJson((string)(await sql.ExecuteScalarAsync(ct))!);
        }
        async Task<string> ExistingHistoryAsync() => JsonSerializer.Serialize(new
        {
            Jobs = await db.ArtimationJobs.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Bindings = await db.ArtimationExecutionBindings.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Receipts = await ReleasedScheduleReceiptsAsync(),
            RecipeDefinitions = await db.ArtimationDefinitions.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Recipes = await db.ArtimationVersions.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            ConnectionDefinitions = await db.ArtimationConnections.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Connections = await db.ArtimationConnectionVersions.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            ArtifactDefinitions = await db.Set<ArtifactDefinition>().AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Artifacts = await db.Set<ArtifactDefinitionVersion>().AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Applicability = await db.Set<ArtifactDefinitionApplicabilityRule>().AsNoTracking().OrderBy(value => value.ArtifactDefinitionVersionId).ToArrayAsync(ct),
            Audits = await db.ArtimationAuditEvents.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Nodes = await db.ArtimationJobNodeStates.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct),
            Transitions = await db.ArtimationJobTransitions.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct)
        });
        // Both baselines and comparisons come from fresh PostgreSQL JSONB reads, never tracked pre-save CLR JSON.
        var baseline = await ExistingHistoryAsync();
        await db.GetService<IMigrator>().MigrateAsync(migration.Previous, ct); db.ChangeTracker.Clear();
        Assert.Equal(baseline, await ExistingHistoryAsync());
        await using (var sql = await f.OpenConnectionAsync(true, ct))
        {
            await using var absent = sql.CreateCommand(); absent.CommandText = "SELECT to_regclass('artimation_run_schedules') IS NULL AND to_regclass('artimation_run_schedule_versions') IS NULL AND to_regclass('artimation_run_schedule_audit') IS NULL";
            Assert.True((bool)(await absent.ExecuteScalarAsync(ct))!);
        }
        await db.GetService<IMigrator>().MigrateAsync(migration.Latest, ct); db.ChangeTracker.Clear();
        Assert.Equal(baseline, await ExistingHistoryAsync()); await AssertScheduleRowsAsync(db, 0, 0, 0, ct);
        await AssertAtomicCountsAsync(db, 1, ct); Assert.False(db.Database.HasPendingModelChanges());
        var replay = await f.Service().AdmitManualAsync(db, f.Target, f.Command("pg-schedule-down-manual"), f.Current, ct);
        Assert.True(replay.WasReplay); Assert.Equal(manual.AdmissionId, replay.AdmissionId); Assert.Equal(manual.Job.Id, replay.Job.Id);
        var fresh = await service.CreateAsync(db, f.Target, new("pg-down-up-intent", ScheduleDraft(f)), current, ct);
        Assert.Equal("Active", fresh.Status); await AssertScheduleRowsAsync(db, 1, 1, 1, ct); await AssertAtomicCountsAsync(db, 1, ct);
    });
}