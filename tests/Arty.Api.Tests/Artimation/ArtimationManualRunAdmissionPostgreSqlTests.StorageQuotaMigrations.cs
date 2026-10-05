using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artifacts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_storage_quota_migration_empty_budget_down_up_is_reversible_and_settled_history_blocks_down() =>
        RunStorageQuotaAsync(async (f, ct) =>
        {
            await using var db = f.Open();
            var assembly = db.GetService<IMigrationsAssembly>();
            var entry = Assert.Single(assembly.Migrations, value => assembly.CreateMigration(value.Value, db.Database.ProviderName!)
                .UpOperations.OfType<CreateTableOperation>().Any(table => table.Name == "artifact_storage_admission_reservations"));
            var migration = assembly.CreateMigration(entry.Value, db.Database.ProviderName!);
            Assert.Equal(new[] { "artifact_storage_admission_budgets", "artifact_storage_admission_reservations", "artifact_storage_admission_settlements" },
                migration.UpOperations.OfType<CreateTableOperation>().Select(value => value.Name).Order());
            var columns = migration.UpOperations.OfType<AddColumnOperation>().ToArray();
            Assert.Equal(2, columns.Length); Assert.All(columns, column => { Assert.Equal("artifact_upload_sessions", column.Table); Assert.True(column.IsNullable); Assert.Null(column.DefaultValue); });
            Assert.Equal(new[] { "StorageBindingFingerprint", "StorageBindingId" }, columns.Select(value => value.Name).Order());
            Assert.Empty(migration.UpOperations.OfType<AlterColumnOperation>());
            Assert.Empty(migration.UpOperations.OfType<SqlOperation>());
            Assert.Empty(migration.UpOperations.OfType<UpdateDataOperation>());
            var key = Assert.Single(migration.UpOperations.OfType<AddUniqueConstraintOperation>());
            Assert.Equal("artifact_upload_sessions", key.Table); Assert.Equal(new[] { "Id", "OrganizationId" }, key.Columns);
            Assert.IsType<SqlOperation>(migration.DownOperations[0]);
            var migrations = db.Database.GetMigrations().ToArray(); var index = Array.IndexOf(migrations, entry.Key); Assert.True(index > 0);
            var original = await RunnerOperationHistoryAsync(f.Source, ct);
            db.ArtifactStorageAdmissionBudgets.Add(new() { TargetOrganizationId = f.Source.Target }); await db.SaveChangesAsync(ct);
            await db.GetService<IMigrator>().MigrateAsync(migrations[index - 1], ct);
            await db.GetService<IMigrator>().MigrateAsync(migrations[^1], ct);
            Assert.Equal(original, await RunnerOperationHistoryAsync(f.Source, ct)); Assert.False(db.Database.HasPendingModelChanges());
            db.ChangeTracker.Clear(); var service = f.Service(db); var session = await service.StartAsync(f.Command(10), ct);
            session = await service.RecordPartAsync(new(f.Source.Target, null, f.Artifact.Id, session.UploadSessionId, 1, 10,
                new string('a', 64), "synthetic-migration-part", f.Actor), ct);
            var completed = await service.CompleteAsync(new(f.Source.Target, null, f.Artifact.Id, session.UploadSessionId, session.ConcurrencyToken, f.Actor), ct);
            var before = await f.SnapshotAsync(ct);
            var denied = await Assert.ThrowsAsync<PostgresException>(() => db.GetService<IMigrator>().MigrateAsync(migrations[index - 1], ct));
            Assert.Equal(PostgresErrorCodes.RaiseException, denied.SqlState);
            Assert.Equal(before, await f.SnapshotAsync(ct)); Assert.Equal(original, await RunnerOperationHistoryAsync(f.Source, ct));
            await using var read = f.Open(); Assert.Equal(completed.ArtifactVersionId, (await read.ArtifactVersions.AsNoTracking().SingleAsync(ct)).Id);
            Assert.Single(await read.ArtifactStorageAdmissionSettlements.AsNoTracking().ToArrayAsync(ct)); Assert.False(read.Database.HasPendingModelChanges());
        });

    [Fact]
    public Task PostgreSql_storage_pin_constraint_and_down_guard_preserve_even_unledgered_pinned_history() =>
        RunStorageQuotaAsync(async (f, ct) =>
        {
            await using var db = f.Open();
            var old = new ArtifactUploadSession { OrganizationId = f.Source.Target, ArtifactId = f.Artifact.Id, OperationId = Guid.NewGuid(),
                Status = ArtifactUploadSessionStates.Failed, OriginalFileName = "legacy.pdf", NormalizedExtension = ".pdf", ContentType = "application/pdf",
                ExpectedBytes = 10, ExpectedSha256 = new string('a', 64), PartSizeBytes = 10, PartCount = 1,
                StorageObjectKey = "synthetic/legacy/" + Guid.NewGuid().ToString("N"), CreatedAtUtc = DateTime.UtcNow.AddDays(-2), ExpiresAtUtc = DateTime.UtcNow.AddDays(-1) };
            db.ArtifactUploadSessions.Add(old); await db.SaveChangesAsync(ct);
            // Deliberate synthetic SQL corruption bypasses the production immutable-history
            // hook to verify independent database constraints and conservative Down protection.
            var invalid = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE artifact_upload_sessions SET \"StorageBindingId\"={f.StorageId} WHERE \"Id\"={old.Id}", ct));
            Assert.Equal(PostgresErrorCodes.CheckViolation, invalid.SqlState);
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE artifact_upload_sessions SET \"StorageBindingId\"={f.StorageId}, \"StorageBindingFingerprint\"={f.StorageHash} WHERE \"Id\"={old.Id}", ct);
            Assert.Empty(await db.ArtifactStorageAdmissionReservations.AsNoTracking().ToArrayAsync(ct));
            var before = await f.SnapshotAsync(ct); var migrations = db.Database.GetMigrations().ToArray();
            var quotaIndex = Array.FindIndex(migrations, value => value.EndsWith("_Step241HAtomicArtifactStorageAdmission", StringComparison.Ordinal));
            var denied = await Assert.ThrowsAsync<PostgresException>(() => db.GetService<IMigrator>().MigrateAsync(migrations[quotaIndex - 1], ct));
            Assert.Equal(PostgresErrorCodes.RaiseException, denied.SqlState); Assert.Equal(before, await f.SnapshotAsync(ct));
            Assert.False(db.Database.HasPendingModelChanges()); Assert.Equal(0, f.Provider.BeginCalls);
        });
}