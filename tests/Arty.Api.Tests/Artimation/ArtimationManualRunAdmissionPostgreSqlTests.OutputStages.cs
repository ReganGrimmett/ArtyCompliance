using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation.Evidence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_output_stage_jsonb_microseconds_and_exact_historical_receipt_roundtrip_have_no_artifact_or_io_authority() =>
        RunOutputStageAsync(async (f, ct) =>
        {
            var original = await f.ParentSnapshotAsync(ct);
            var receipt = await f.CompleteAsync(ct);
            var opens = f.Source.ControlPlanes.OpenCount;
            await using var read = f.Open();
            var stage = await read.ArtimationInvocationOutputStages.AsNoTracking().SingleAsync(ct);
            Assert.Equal("jsonb", read.Model.FindEntityType(typeof(ArtimationInvocationOutputStage))!
                .FindProperty(nameof(ArtimationInvocationOutputStage.AdmissionJson))!.GetColumnType());
            using var document = JsonDocument.Parse(stage.AdmissionJson);
            Assert.Equal(f.Target.ToString("D"), document.RootElement.GetProperty("TargetOrganizationId").GetString());
            Assert.Equal(0, stage.AdmittedAtUtc.Ticks % 10); Assert.Equal(0, stage.ExpiresAtUtc.Ticks % 10);
            Assert.Equal(0, receipt.VerifiedAtUtc.Ticks % 10);
            var reference = new ArtimationInvocationOutputReceiptReference(stage.Id, receipt.ReceiptFingerprint);
            var first = await ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(read, f.Target, reference, ct);
            var replay = await ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(read, f.Target, reference, ct);
            Assert.Equal(first, replay);
            Assert.Equal(f.Admission.WorkloadBindingId, first.Admission.WorkloadBindingId);
            Assert.Equal(f.Admission.WorkloadIdentityFingerprint, first.Admission.WorkloadIdentityFingerprint);
            Assert.Equal(f.Admission.RunnerBuildSha256, first.Admission.RunnerBuildSha256);
            Assert.Equal(f.Admission.StorageBindingId, first.Admission.StorageBindingId);
            Assert.Equal(f.Admission.StorageBindingFingerprint, first.Admission.StorageBindingFingerprint);
            Assert.Equal(f.Bytes.Length, first.Object.FileSizeBytes);
            Assert.Equal(f.Source.ControlPlanes.OpenCount, opens);
            Assert.Equal(original, await f.ParentSnapshotAsync(ct));
            Assert.Equal(1, await read.ArtimationInvocationOutputStageReceipts.CountAsync(ct));
            Assert.Empty(await read.Artifacts.AsNoTracking().ToArrayAsync(ct));
            Assert.Empty(await read.ArtifactVersions.AsNoTracking().ToArrayAsync(ct));
            var wrong = await Assert.ThrowsAsync<ArtimationInvocationOutputValidationException>(() =>
                ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(read, f.Source.ForeignTarget, reference, ct));
            Assert.Equal("artimation.output_stage.provenance.invalid", wrong.Code);
        });

    [Fact]
    public Task PostgreSql_output_stage_same_slot_race_and_upload_operation_uniqueness_leave_one_original_admission() =>
        RunOutputStageAsync(async (f, ct) =>
        {
            var original = await f.ParentSnapshotAsync(ct);
            var barrier = new OutputStageSaveBarrier();
            await using var first = f.Open(barrier); await using var second = f.Open(barrier);
            first.ArtimationInvocationOutputStages.Add(ArtimationInvocationOutputStageReader.Create(f.Admission));
            var competing = f.Admission with { StageId = Guid.NewGuid(), UploadOperationId = Guid.NewGuid() };
            second.ArtimationInvocationOutputStages.Add(ArtimationInvocationOutputStageReader.Create(competing));
            var outcomes = await Task.WhenAll(
                Record.ExceptionAsync(() => first.SaveChangesAsync(ct)),
                Record.ExceptionAsync(() => second.SaveChangesAsync(ct))).WaitAsync(TimeSpan.FromSeconds(30), ct);
            Assert.Single(outcomes, value => value is null);
            var failure = Assert.IsType<DbUpdateException>(Assert.Single(outcomes, value => value is not null));
            Assert.Equal(PostgresErrorCodes.UniqueViolation, Assert.IsType<PostgresException>(failure.InnerException).SqlState);
            await using var verify = f.Open();
            var winning = await verify.ArtimationInvocationOutputStages.AsNoTracking().SingleAsync(ct);
            Assert.Contains(winning.Id, new[] { f.Admission.StageId, competing.StageId });
            Assert.Equal("Created", winning.State); Assert.Equal(f.Target, winning.TargetOrganizationId);
            var winner = ArtimationInvocationOutputStageReader.ReadStage(winning);
            var duplicateOperation = winner with { StageId = Guid.NewGuid(),
                Output = winner.Output with { OutputKey = "different-model-slot" } };
            await using var duplicate = f.Open();
            duplicate.ArtimationInvocationOutputStages.Add(ArtimationInvocationOutputStageReader.Create(duplicateOperation));
            var duplicateError = await Assert.ThrowsAsync<DbUpdateException>(() => duplicate.SaveChangesAsync(ct));
            Assert.Equal(PostgresErrorCodes.UniqueViolation, Assert.IsType<PostgresException>(duplicateError.InnerException).SqlState);
            Assert.Equal(original, await f.ParentSnapshotAsync(ct));
            Assert.Equal(1, await verify.ArtimationInvocationOutputStages.CountAsync(ct));
            Assert.Empty(await verify.ArtimationInvocationOutputStageReceipts.ToArrayAsync(ct));
        });

    [Fact]
    public Task PostgreSql_output_stage_scoped_foreign_keys_reject_foreign_target_and_existing_unrelated_execution_parents() =>
        RunOutputStageAsync(async (f, ct) =>
        {
            var stage = await f.AddStageAsync(null, ct);
            var (otherJob, otherLease) = await f.AdmitClaimAsync("output-stage-unrelated-execution", true, ct);
            await using var db = f.Open();
            var original = await f.ParentSnapshotAsync(ct);
            var stageEntity = db.Model.FindEntityType(typeof(ArtimationInvocationOutputStage))!;
            Assert.Contains(stageEntity.GetForeignKeys(), key => key.PrincipalEntityType.ClrType == typeof(ArtimationJob) &&
                key.PrincipalKey.Properties.Select(value => value.Name).SequenceEqual(new[]
                { "Id", "TargetOrganizationId", "ExecutionId", "ExecutionBindingId" }));
            Assert.Contains(stageEntity.GetForeignKeys(), key => key.PrincipalEntityType.ClrType == typeof(ArtimationJobAttempt) &&
                key.PrincipalKey.Properties.Select(value => value.Name).SequenceEqual(new[] { "Id", "JobId", "RunnerInstanceId" }));
            Assert.Contains(stageEntity.GetForeignKeys(), key => key.PrincipalEntityType.ClrType == typeof(ArtimationActionInvocation) &&
                key.PrincipalKey.Properties.Select(value => value.Name).SequenceEqual(new[] { "Id", "JobId", "AttemptId" }));
            foreach (var mutation in new Func<Task<int>>[]
            {
                () => db.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_invocation_output_stages SET \"TargetOrganizationId\" = {f.Source.ForeignTarget} WHERE \"Id\" = {stage.Id}", ct),
                () => db.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_invocation_output_stages SET \"ExecutionBindingId\" = {otherJob.ExecutionBindingId} WHERE \"Id\" = {stage.Id}", ct),
                () => db.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_invocation_output_stages SET \"JobId\" = {otherJob.Id} WHERE \"Id\" = {stage.Id}", ct),
                () => db.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_invocation_output_stages SET \"AttemptId\" = {otherLease.AttemptId} WHERE \"Id\" = {stage.Id}", ct)
            })
                Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, (await Assert.ThrowsAsync<PostgresException>(mutation)).SqlState);
            Assert.Equal(original, await f.ParentSnapshotAsync(ct));
            var persisted = await db.ArtimationInvocationOutputStages.AsNoTracking().SingleAsync(ct);
            Assert.Equal(f.Target, persisted.TargetOrganizationId); Assert.Equal(f.Lease.AttemptId, persisted.AttemptId);
            Assert.Equal(f.Lease.JobId, persisted.JobId); Assert.Equal(f.Admission.ExecutionBindingId, persisted.ExecutionBindingId);
        });

    [Fact]
    public Task PostgreSql_output_parts_receipts_are_target_scoped_unique_and_immutable_after_fresh_reload() =>
        RunOutputStageAsync(async (f, ct) =>
        {
            var stage = await f.AddStageAsync(null, ct); await f.SetStateAsync(stage.Id, "Uploading", ct);
            await using (var upload = f.Open())
            { upload.ArtimationInvocationOutputParts.Add(f.Part(stage.Id)); await upload.SaveChangesAsync(ct); }
            await using (var duplicate = f.Open())
            {
                duplicate.ArtimationInvocationOutputParts.Add(f.Part(stage.Id));
                var failure = await Assert.ThrowsAsync<DbUpdateException>(() => duplicate.SaveChangesAsync(ct));
                Assert.Equal(PostgresErrorCodes.UniqueViolation, Assert.IsType<PostgresException>(failure.InnerException).SqlState);
            }
            await f.SetStateAsync(stage.Id, "Completing", ct);
            ArtimationInvocationOutputStageReceipt receipt;
            await using (var complete = f.Open())
            {
                var row = await complete.ArtimationInvocationOutputStages.SingleAsync(ct);
                receipt = f.StageCompletion(complete, row); await complete.SaveChangesAsync(ct);
            }
            var original = await f.ParentSnapshotAsync(ct);
            await using (var sql = f.Open())
            {
                Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, (await Assert.ThrowsAsync<PostgresException>(() =>
                    sql.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_invocation_output_parts SET \"TargetOrganizationId\" = {f.Source.ForeignTarget} WHERE \"StageId\" = {stage.Id}", ct))).SqlState);
                Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, (await Assert.ThrowsAsync<PostgresException>(() =>
                    sql.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_invocation_output_stage_receipts SET \"TargetOrganizationId\" = {f.Source.ForeignTarget} WHERE \"StageId\" = {stage.Id}", ct))).SqlState);
            }
            foreach (var change in new[] { "stage-delete", "part-integrity", "receipt-object" })
            {
                await using var writer = f.Open();
                if (change == "stage-delete") writer.Remove(await writer.ArtimationInvocationOutputStages.SingleAsync(ct));
                else if (change == "part-integrity") (await writer.ArtimationInvocationOutputParts.SingleAsync(ct)).Sha256Hex = new string('f', 64);
                else (await writer.ArtimationInvocationOutputStageReceipts.SingleAsync(ct)).ObjectKey = "foreign";
                await Assert.ThrowsAsync<InvalidOperationException>(() => writer.SaveChangesAsync(ct));
            }
            await using var read = f.Open();
            Assert.Equal(receipt.ReceiptFingerprint, (await ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(read,
                f.Target, new(receipt.StageId, receipt.ReceiptFingerprint), ct)).ReceiptFingerprint);
            Assert.Equal(original, await f.ParentSnapshotAsync(ct));
            Assert.Equal(1, await read.ArtimationInvocationOutputParts.CountAsync(ct));
            Assert.Equal(1, await read.ArtimationInvocationOutputStageReceipts.CountAsync(ct));
        });

    [Fact]
    public Task PostgreSql_output_historical_reads_and_denials_preserve_caller_transaction_and_pending_audit() =>
        RunOutputStageAsync(async (f, ct) =>
        {
            var receipt = await f.CompleteAsync(ct);
            var original = await f.ParentSnapshotAsync(ct);
            await using var db = f.Open(); await using var caller = await db.Database.BeginTransactionAsync(ct);
            var pendingAudit = f.Source.Audit("model-only.caller.pending");
            db.ArtimationAuditEvents.Add(pendingAudit);
            Assert.Equal(receipt.ReceiptFingerprint, (await ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(
                db, f.Target, new(receipt.StageId, receipt.ReceiptFingerprint), ct)).ReceiptFingerprint);
            Assert.Same(caller, db.Database.CurrentTransaction);
            Assert.Equal(EntityState.Added, db.Entry(pendingAudit).State);
            var denial = await Assert.ThrowsAsync<ArtimationInvocationOutputValidationException>(() =>
                ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(db, f.Target,
                    new(receipt.StageId, new string('f', 64)), ct));
            Assert.Equal("artimation.output_stage.provenance.invalid", denial.Code);
            Assert.Same(caller, db.Database.CurrentTransaction);
            Assert.Equal(EntityState.Added, db.Entry(pendingAudit).State);
            Assert.Equal(original, await f.ParentSnapshotAsync(ct));
            await caller.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            await using var verify = f.Open(); Assert.False(await verify.ArtimationAuditEvents.AnyAsync(value => value.Id == pendingAudit.Id, ct));
        });

    [Fact]
    public Task PostgreSql_output_historical_reader_denies_corrupt_jsonb_or_object_observation_seals_without_live_source_reads() =>
        RunOutputStageAsync(async (f, ct) =>
        {
            var receipt = await f.CompleteAsync(ct);
            await using var sql = f.Open();
            var row = await sql.ArtimationInvocationOutputStages.AsNoTracking().SingleAsync(ct);
            var opens = f.Source.ControlPlanes.OpenCount;
            await sql.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_invocation_output_stages SET \"AdmissionFingerprint\" = {new string('f', 64)} WHERE \"Id\" = {row.Id}", ct);
            await using (var read = f.Open())
                Assert.Equal("artimation.output_stage.provenance.invalid", (await Assert.ThrowsAsync<ArtimationInvocationOutputValidationException>(() =>
                    ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(read, f.Target, new(row.Id, receipt.ReceiptFingerprint), ct))).Code);
            await sql.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_invocation_output_stages SET \"AdmissionFingerprint\" = {row.AdmissionFingerprint} WHERE \"Id\" = {row.Id}", ct);
            var changedJson = row.AdmissionJson[..^1] + ",\"UntrustedAuthority\":\"forbidden\"}";
            await sql.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_invocation_output_stages SET \"AdmissionJson\" = {changedJson}::jsonb WHERE \"Id\" = {row.Id}", ct);
            await using (var read = f.Open())
                Assert.Equal("artimation.output_stage.payload.invalid", (await Assert.ThrowsAsync<ArtimationInvocationOutputValidationException>(() =>
                    ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(read, f.Target, new(row.Id, receipt.ReceiptFingerprint), ct))).Code);
            await sql.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_invocation_output_stages SET \"AdmissionJson\" = {row.AdmissionJson}::jsonb WHERE \"Id\" = {row.Id}", ct);
            await sql.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_invocation_output_stage_receipts SET \"Sha256Hex\" = {new string('f', 64)} WHERE \"StageId\" = {row.Id}", ct);
            await using (var read = f.Open())
                Assert.Equal("artimation.output_stage.receipt.invalid", (await Assert.ThrowsAsync<ArtimationInvocationOutputValidationException>(() =>
                    ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(read, f.Target, new(row.Id, receipt.ReceiptFingerprint), ct))).Code);
            await sql.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_invocation_output_stage_receipts SET \"Sha256Hex\" = {receipt.Sha256Hex} WHERE \"StageId\" = {row.Id}", ct);
            var part = await sql.ArtimationInvocationOutputParts.AsNoTracking().SingleAsync(ct);
            foreach (var change in new[] { "hash", "etag" })
            {
                if (change == "hash")
                    await sql.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_invocation_output_parts SET \"Sha256Hex\" = {new string('a', 64)} WHERE \"Id\" = {part.Id}", ct);
                else
                    await sql.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_invocation_output_parts SET \"ProviderETag\" = {"different-valid-provider-etag"} WHERE \"Id\" = {part.Id}", ct);
                await using (var read = f.Open())
                    Assert.Equal("artimation.output_stage.provenance.invalid", (await Assert.ThrowsAsync<ArtimationInvocationOutputValidationException>(() =>
                        ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(read, f.Target, new(row.Id, receipt.ReceiptFingerprint), ct))).Code);
                await sql.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_invocation_output_parts SET \"Sha256Hex\" = {part.Sha256Hex}, \"ProviderETag\" = {part.ProviderETag} WHERE \"Id\" = {part.Id}", ct);
            }
            Assert.Equal(opens, f.Source.ControlPlanes.OpenCount);
            await using var valid = f.Open();
            Assert.Equal(receipt.ReceiptFingerprint, (await ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(valid,
                f.Target, new(row.Id, receipt.ReceiptFingerprint), ct)).ReceiptFingerprint);
        });

    [Fact]
    public Task PostgreSql_simultaneous_output_completions_commit_one_monotonic_stage_and_one_immutable_receipt() =>
        RunOutputStageAsync(async (f, ct) =>
        {
            var prepared = await f.PrepareCompletingAsync(ct); var original = await f.ParentSnapshotAsync(ct);
            var barrier = new OutputStageSaveBarrier();
            await using var first = f.Open(barrier); await using var second = f.Open(barrier);
            var firstStage = await first.ArtimationInvocationOutputStages.SingleAsync(value => value.Id == prepared.Id, ct);
            var secondStage = await second.ArtimationInvocationOutputStages.SingleAsync(value => value.Id == prepared.Id, ct);
            var firstReceipt = f.StageCompletion(first, firstStage, "first-synthetic-version");
            var secondReceipt = f.StageCompletion(second, secondStage, "second-synthetic-version");
            var outcomes = await Task.WhenAll(
                Record.ExceptionAsync(() => first.SaveChangesAsync(ct)),
                Record.ExceptionAsync(() => second.SaveChangesAsync(ct))).WaitAsync(TimeSpan.FromSeconds(30), ct);
            Assert.Single(outcomes, value => value is null);
            var loser = Assert.Single(outcomes, value => value is not null);
            if (loser is not DbUpdateConcurrencyException)
                Assert.Equal(PostgresErrorCodes.UniqueViolation, Assert.IsType<PostgresException>(Assert.IsType<DbUpdateException>(loser).InnerException).SqlState);
            await using var read = f.Open();
            var stored = await read.ArtimationInvocationOutputStageReceipts.AsNoTracking().SingleAsync(ct);
            Assert.Contains(stored.ReceiptFingerprint, new[] { firstReceipt.ReceiptFingerprint, secondReceipt.ReceiptFingerprint });
            Assert.Equal("Quarantined", (await read.ArtimationInvocationOutputStages.AsNoTracking().SingleAsync(ct)).State);
            Assert.Equal(stored.ReceiptFingerprint, (await ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(read,
                f.Target, new(stored.StageId, stored.ReceiptFingerprint), ct)).ReceiptFingerprint);
            Assert.Equal(original, await f.ParentSnapshotAsync(ct));
        });

    [Fact]
    public Task PostgreSql_actual_output_staging_migration_has_only_new_tables_scoped_keys_and_preserves_original_history_down_up() =>
        RunOutputStageAsync(async (f, ct) =>
        {
            var (_, legacyLease) = await f.AdmitClaimAsync("output-stage-legacy-history", workload: false, ct);
            // This test rolls through the older output-staging migration. Keep its
            // synthetic invocation history compatible with the later deadline
            // migration so that migration's independent preservation guard does
            // not mask the output-staging Down/Up behavior under test.
            await using (var compatibility = f.Open())
                await compatibility.ArtimationActionInvocations.ExecuteUpdateAsync(
                    setters => setters.SetProperty(value => value.AdmittedNotAfterUtc, (DateTime?)null), ct);
            var prior = await f.ParentSnapshotAsync(ct);
            await using var db = f.Open();
            var assembly = db.GetService<IMigrationsAssembly>();
            var migrationEntry = Assert.Single(assembly.Migrations, value => assembly.CreateMigration(value.Value, db.Database.ProviderName!)
                .UpOperations.OfType<CreateTableOperation>().Any(table => table.Name == "artimation_invocation_output_stages"));
            var migration = assembly.CreateMigration(migrationEntry.Value, db.Database.ProviderName!);
            var expectedTables = new HashSet<string>(["artimation_invocation_output_stages", "artimation_invocation_output_parts",
                "artimation_invocation_output_stage_receipts"], StringComparer.Ordinal);
            Assert.Equal(expectedTables.OrderBy(value => value, StringComparer.Ordinal),
                migration.UpOperations.OfType<CreateTableOperation>().Select(value => value.Name).OrderBy(value => value, StringComparer.Ordinal));
            var expectedKeys = new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                ["artimation_jobs"] = ["Id", "TargetOrganizationId", "ExecutionId", "ExecutionBindingId"],
                ["artimation_execution_bindings"] = ["Id", "TargetOrganizationId", "ExecutionId"],
                ["artimation_job_attempts"] = ["Id", "JobId", "RunnerInstanceId"],
                ["artimation_action_invocations"] = ["Id", "JobId", "AttemptId"]
            };
            var keys = migration.UpOperations.OfType<AddUniqueConstraintOperation>().ToArray();
            Assert.Equal(expectedKeys.Count, keys.Length);
            Assert.All(keys, key => { Assert.True(expectedKeys.TryGetValue(key.Table, out var columns)); Assert.Equal(columns!, key.Columns);
                Assert.DoesNotContain("WorkloadBindingId", key.Columns); Assert.DoesNotContain("WorkloadIdentityFingerprint", key.Columns); });
            Assert.True(db.Model.FindEntityType(typeof(ArtimationJobAttempt))!.FindProperty("WorkloadBindingId")!.IsNullable);
            Assert.True(db.Model.FindEntityType(typeof(ArtimationJobAttempt))!.FindProperty("WorkloadIdentityFingerprint")!.IsNullable);
            Assert.Empty(migration.UpOperations.OfType<AddColumnOperation>()); Assert.Empty(migration.UpOperations.OfType<AlterColumnOperation>());
            Assert.Empty(migration.UpOperations.OfType<SqlOperation>()); Assert.Empty(migration.UpOperations.OfType<InsertDataOperation>());
            Assert.Empty(migration.UpOperations.OfType<UpdateDataOperation>()); Assert.Empty(migration.UpOperations.OfType<DeleteDataOperation>());
            Assert.All(migration.UpOperations.OfType<CreateIndexOperation>(), index => Assert.Contains(index.Table, expectedTables));
            Assert.All(migration.DownOperations.OfType<DropTableOperation>(), table => Assert.Contains(table.Name, expectedTables));
            Assert.Equal(expectedKeys.Keys.OrderBy(value => value, StringComparer.Ordinal),
                migration.DownOperations.OfType<DropUniqueConstraintOperation>().Select(value => value.Table)
                    .OrderBy(value => value, StringComparer.Ordinal));
            var stageTable = Assert.Single(migration.UpOperations.OfType<CreateTableOperation>(),
                table => table.Name == "artimation_invocation_output_stages");
            Assert.Contains(stageTable.UniqueConstraints, key => key.Columns.SequenceEqual(new[] { "Id", "TargetOrganizationId" }));
            Assert.Equal(4, stageTable.ForeignKeys.Count);
            foreach (var table in migration.UpOperations.OfType<CreateTableOperation>()
                .Where(table => table.Name != "artimation_invocation_output_stages"))
                Assert.Contains(table.ForeignKeys, key => key.PrincipalTable == "artimation_invocation_output_stages" &&
                    key.Columns.SequenceEqual(new[] { "StageId", "TargetOrganizationId" }) &&
                    key.PrincipalColumns.SequenceEqual(new[] { "Id", "TargetOrganizationId" }));
            var migrations = db.Database.GetMigrations().ToArray(); var index = Array.IndexOf(migrations, migrationEntry.Key);
            Assert.True(index > 0);
            var invocationCount = await db.ArtimationActionInvocations.CountAsync(ct);
            await db.GetService<IMigrator>().MigrateAsync(migrations[index - 1], ct);
            await db.Database.OpenConnectionAsync(ct);
            try
            {
                await using var command = db.Database.GetDbConnection().CreateCommand();
                command.CommandText = "SELECT COUNT(*) FROM artimation_action_invocations";
                Assert.Equal(invocationCount, Convert.ToInt64(await command.ExecuteScalarAsync(ct)));
            }
            finally { await db.Database.CloseConnectionAsync(); }
            await db.GetService<IMigrator>().MigrateAsync(migrations[^1], ct);
            Assert.Equal(prior, await f.ParentSnapshotAsync(ct));
            await using var read = f.Open();
            Assert.Empty(await read.ArtimationInvocationOutputStages.ToArrayAsync(ct));
            Assert.Empty(await read.ArtimationInvocationOutputParts.ToArrayAsync(ct));
            Assert.Empty(await read.ArtimationInvocationOutputStageReceipts.ToArrayAsync(ct));
            var original = await read.ArtimationJobAttempts.AsNoTracking().SingleAsync(value => value.Id == f.Lease.AttemptId, ct);
            Assert.Equal(f.Admission.WorkloadBindingId, original.WorkloadBindingId);
            Assert.Equal(f.Admission.WorkloadIdentityFingerprint, original.WorkloadIdentityFingerprint);
            var legacy = await read.ArtimationJobAttempts.AsNoTracking().SingleAsync(value => value.Id == legacyLease.AttemptId, ct);
            Assert.Null(legacy.WorkloadBindingId); Assert.Null(legacy.WorkloadIdentityFingerprint);
            Assert.False(read.Database.HasPendingModelChanges());
            // Empty-history Down/Up is reversible; once the exact observation is
            // committed, rollback must preserve it rather than dropping its proof.
            var completed = await f.CompleteAsync(ct);
            var priorWithStage = await f.ParentSnapshotAsync(ct);
            var downGuard = Assert.Single(migration.DownOperations.OfType<SqlOperation>());
            Assert.All(expectedTables, table => Assert.Contains(table, downGuard.Sql, StringComparison.Ordinal));
            try
            {
                var denied = await Assert.ThrowsAsync<PostgresException>(() => db.GetService<IMigrator>().MigrateAsync(migrations[index - 1], ct));
                Assert.Equal(PostgresErrorCodes.RaiseException, denied.SqlState);
            }
            finally { await db.GetService<IMigrator>().MigrateAsync(migrations[^1], ct); }
            await using var preserved = f.Open();
            Assert.Equal(priorWithStage, await f.ParentSnapshotAsync(ct));
            Assert.Equal(completed.ReceiptFingerprint, (await ArtimationInvocationOutputStageReader.RequireHistoricalReceiptAsync(preserved,
                f.Target, new(completed.StageId, completed.ReceiptFingerprint), ct)).ReceiptFingerprint);
            Assert.False(preserved.Database.HasPendingModelChanges());
        });
}
