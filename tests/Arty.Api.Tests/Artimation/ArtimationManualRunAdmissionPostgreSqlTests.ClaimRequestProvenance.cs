using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation.Orchestration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_earlier_authenticated_and_legacy_claims_keep_null_request_history() => RunAsync(async (f, ct) =>
    {
        await using var central = await f.ControlPlanes.OpenAsync(ct);
        var enrolled = await SeedWorkloadConsumptionAsync(f, central.Db, ct);
        await using var tenant = f.OpenTenant();
        var first = await f.Service().AdmitManualAsync(tenant, f.Target, f.Command("request-prior-workload-history"), f.Current, ct);
        tenant.ChangeTracker.Clear(); var pin = await WorkloadPinAsync(f, central.Db, enrolled.Principal, ct);
        var dispatcher = new ArtimationDispatcherTenantService(new(central.Db), new(central.Db), f.Authority);
        var actual = await dispatcher.ClaimNextForWorkloadAsync(tenant, f.Target, pin, ct);
        Assert.NotNull(actual); Assert.Equal(first.Job.Id, actual!.JobId);
        tenant.ChangeTracker.Clear();
        var second = await f.Service().AdmitManualAsync(tenant, f.Target, f.Command("request-prior-legacy-history"), f.Current, ct);
        tenant.ChangeTracker.Clear();
        var legacy = await dispatcher.ClaimNextAsync(tenant, f.Target, enrolled.Registration.RunnerInstanceId, ct);
        Assert.NotNull(legacy); Assert.Equal(second.Job.Id, legacy!.JobId);
        await using var restart = f.OpenTenant(); var attempts = await restart.ArtimationJobAttempts.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct);
        Assert.Equal(2, attempts.Length); Assert.All(attempts, value => { Assert.Null(value.WorkloadClaimRequestId); Assert.Null(value.WorkloadClaimRequestFingerprint); });
        var workload = Assert.Single(attempts, value => value.Id == actual.AttemptId);
        Assert.Equal(pin.BindingId, workload.WorkloadBindingId); Assert.Equal(pin.IdentityFingerprint, workload.WorkloadIdentityFingerprint);
        Assert.Null(Assert.Single(attempts, value => value.Id == legacy.AttemptId).WorkloadBindingId);
        Assert.Equal(2, await central.Db.ArtimationRunnerCapacityLeases.CountAsync(value => value.ReleasedAtUtc == null, ct));
    });

    [Fact]
    public Task PostgreSql_claim_request_check_rejects_partial_noncanonical_and_unattached_receipts_then_corrupt_seal_denies() => RunAsync(async (f, ct) =>
    {
        await using var tenant = f.OpenTenant();
        var job = (await f.Service().AdmitManualAsync(tenant, f.Target, f.Command("request-complete-check"), f.Current, ct)).Job;
        tenant.ChangeTracker.Clear(); var request = ClaimFoundationRequest(); var original = Guid.NewGuid(); var identity = new string('b', 64);
        var attempt = ClaimFoundationAttempt(job.Id, original, identity, f.Target, request);
        tenant.Add(attempt); await tenant.SaveChangesAsync(ct); tenant.ChangeTracker.Clear();
        var invalidUpdates = new[]
        {
            "\"WorkloadClaimRequestId\" = NULL",
            "\"WorkloadClaimRequestFingerprint\" = NULL",
            "\"WorkloadClaimRequestId\" = '00000000-0000-0000-0000-000000000000'::uuid",
            "\"WorkloadClaimRequestFingerprint\" = 'abc'",
            "\"WorkloadClaimRequestFingerprint\" = repeat('A', 64)",
            "\"WorkloadClaimRequestFingerprint\" = repeat('z', 64)",
            "\"WorkloadBindingId\" = NULL, \"WorkloadIdentityFingerprint\" = NULL"
        };
        foreach (var update in invalidUpdates)
        {
            await using var writer = await f.OpenConnectionAsync(true, ct);
            await using var command = writer.CreateCommand(); command.CommandTimeout = 15;
            command.CommandText = "UPDATE artimation_job_attempts SET " + update + " WHERE \"Id\" = @id";
            command.Parameters.AddWithValue("id", attempt.Id);
            var error = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync(ct));
            Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
            Assert.Equal("CK_artimation_attempt_claim_request_pin", error.ConstraintName);
        }
        await using (var restart = f.OpenTenant())
        {
            var intact = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct);
            ArtimationRunnerClaimRequestFingerprint.RequireReceipt(intact, f.Target, original, identity, request);
            Assert.Equal(attempt.LeaseToken, intact.LeaseToken);
        }
        // Simulate externally corrupted persisted hash without weakening the EF append-only guard.
        var changed = new string('e', 64);
        await tenant.Database.ExecuteSqlInterpolatedAsync($"UPDATE artimation_job_attempts SET \"WorkloadClaimRequestFingerprint\" = {changed} WHERE \"Id\" = {attempt.Id}", ct);
        await using var corruptReload = f.OpenTenant(); var corrupt = await corruptReload.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct);
        var denied = Assert.Throws<ArtimationDispatchException>(() =>
            ArtimationRunnerClaimRequestFingerprint.RequireReceipt(corrupt, f.Target, original, identity, request));
        Assert.Equal("artimation.dispatch.claim_request.conflict", denied.Code);
        Assert.Equal(attempt.LeaseToken, corrupt.LeaseToken); Assert.Equal(job.Id, corrupt.JobId);
    });

    [Fact]
    public Task PostgreSql_same_original_request_unique_race_across_different_jobs_has_one_row_and_other_binding_is_independent() => RunAsync(async (f, ct) =>
    {
        Guid firstJob; Guid secondJob; Guid thirdJob;
        await using (var seed = f.OpenTenant())
        {
            firstJob = (await f.Service().AdmitManualAsync(seed, f.Target, f.Command("request-unique-first"), f.Current, ct)).Job.Id;
            seed.ChangeTracker.Clear();
            secondJob = (await f.Service().AdmitManualAsync(seed, f.Target, f.Command("request-unique-second"), f.Current, ct)).Job.Id;
            seed.ChangeTracker.Clear();
            thirdJob = (await f.Service().AdmitManualAsync(seed, f.Target, f.Command("request-unique-other-binding"), f.Current, ct)).Job.Id;
        }
        var original = Guid.NewGuid(); var identity = new string('b', 64); var request = ClaimFoundationRequest();
        var gate = new ClaimRequestInsertBarrier();
        await using var first = f.OpenTenant(gate); await using var second = f.OpenTenant(gate);
        first.Add(ClaimFoundationAttempt(firstJob, original, identity, f.Target, request));
        second.Add(ClaimFoundationAttempt(secondJob, original, identity, f.Target, request));
        var saves = await Task.WhenAll(SaveInitialRequestRowAsync(first, ct), SaveInitialRequestRowAsync(second, ct));
        Assert.Single(saves, value => value is null);
        var losing = Assert.Single(saves, value => value is not null);
        var conflict = Assert.IsType<DbUpdateException>(losing); var postgres = Assert.IsType<PostgresException>(conflict.InnerException);
        Assert.Equal(PostgresErrorCodes.UniqueViolation, postgres.SqlState);
        Assert.Equal("UX_artimation_attempt_workload_claim_request", postgres.ConstraintName);
        await using var restart = f.OpenTenant(); var winner = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct);
        Assert.Contains(winner.JobId, new[] { firstJob, secondJob }); Assert.Equal(original, winner.WorkloadBindingId);
        ArtimationRunnerClaimRequestFingerprint.RequireReceipt(winner, f.Target, original, identity, request);
        var differentBinding = Guid.NewGuid();
        restart.Add(ClaimFoundationAttempt(thirdJob, differentBinding, new string('c', 64), f.Target, request));
        await restart.SaveChangesAsync(ct);
        Assert.Equal(2, await restart.ArtimationJobAttempts.CountAsync(ct));
        Assert.Equal(1, await restart.ArtimationJobAttempts.CountAsync(value => value.WorkloadBindingId == original && value.WorkloadClaimRequestId == request.RequestId, ct));
        // These are test-owned initial rows: this proves the actual database race/index only.
        // Coordinator capacity cleanup and authenticated handoff races are separate subsequent acceptance.
    });

    [Fact]
    public Task PostgreSql_added_request_receipt_is_immutable_but_operational_heartbeat_can_commit_after_restart() => RunAsync(async (f, ct) =>
    {
        await using var seed = f.OpenTenant(); var job = (await f.Service().AdmitManualAsync(seed, f.Target, f.Command("request-immutable-history"), f.Current, ct)).Job;
        seed.ChangeTracker.Clear(); var request = ClaimFoundationRequest(); var original = Guid.NewGuid(); var identity = new string('b', 64);
        var initial = ClaimFoundationAttempt(job.Id, original, identity, f.Target, request); seed.Add(initial); await seed.SaveChangesAsync(ct);
        await using var restart = f.OpenTenant(); var attempt = await restart.ArtimationJobAttempts.SingleAsync(ct);
        attempt.WorkloadClaimRequestId = Guid.NewGuid();
        await Assert.ThrowsAsync<InvalidOperationException>(() => restart.SaveChangesAsync(ct)); restart.ChangeTracker.Clear();
        attempt = await restart.ArtimationJobAttempts.SingleAsync(ct); attempt.WorkloadClaimRequestFingerprint = null;
        await Assert.ThrowsAsync<InvalidOperationException>(() => restart.SaveChangesAsync(ct)); restart.ChangeTracker.Clear();
        attempt = await restart.ArtimationJobAttempts.SingleAsync(ct);
        attempt.LastHeartbeatAtUtc = DateTime.UtcNow; attempt.LeaseExpiresAtUtc = DateTime.UtcNow.AddMinutes(2); attempt.ConcurrencyToken = Guid.NewGuid();
        await restart.SaveChangesAsync(ct);
        await using var final = f.OpenTenant(); var persisted = await final.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct);
        ArtimationRunnerClaimRequestFingerprint.RequireReceipt(persisted, f.Target, original, identity, request);
        Assert.Equal(initial.Id, persisted.Id); Assert.Equal(initial.LeaseToken, persisted.LeaseToken);
        Assert.Equal(job.Id, persisted.JobId); Assert.NotEqual(initial.ConcurrencyToken, persisted.ConcurrencyToken);
    });

    [Fact]
    public Task PostgreSql_actual_request_migration_is_additive_without_backfill_and_down_up_preserves_prior_history() => RunAsync(async (f, ct) =>
    {
        await using var central = await f.ControlPlanes.OpenAsync(ct);
        var enrolled = await SeedWorkloadConsumptionAsync(f, central.Db, ct);
        await using var tenant = f.OpenTenant();
        await f.Service().AdmitManualAsync(tenant, f.Target, f.Command("request-migration-prior-history"), f.Current, ct); tenant.ChangeTracker.Clear();
        var pin = await WorkloadPinAsync(f, central.Db, enrolled.Principal, ct);
        var dispatcher = new ArtimationDispatcherTenantService(new(central.Db), new(central.Db), f.Authority);
        Assert.NotNull(await dispatcher.ClaimNextForWorkloadAsync(tenant, f.Target, pin, ct));
        var prior = await RequestPriorHistoryAsync(tenant, ct);
        var assembly = tenant.GetService<IMigrationsAssembly>();
        var entry = Assert.Single(assembly.Migrations, value => assembly.CreateMigration(value.Value, tenant.Database.ProviderName!).UpOperations
            .OfType<AddColumnOperation>().Any(operation => operation.Table == "artimation_job_attempts" && operation.Name == "WorkloadClaimRequestId"));
        var migration = assembly.CreateMigration(entry.Value, tenant.Database.ProviderName!);
        Assert.Equal(4, migration.UpOperations.Count);
        Assert.Equal(new[] { "WorkloadClaimRequestFingerprint", "WorkloadClaimRequestId" }, migration.UpOperations.OfType<AddColumnOperation>()
            .Select(value => value.Name).OrderBy(value => value, StringComparer.Ordinal).ToArray());
        Assert.All(migration.UpOperations.OfType<AddColumnOperation>(), value =>
        { Assert.True(value.IsNullable); Assert.Equal("artimation_job_attempts", value.Table); Assert.Null(value.DefaultValue); Assert.Null(value.DefaultValueSql); });
        Assert.Equal("CK_artimation_attempt_claim_request_pin", Assert.Single(migration.UpOperations.OfType<AddCheckConstraintOperation>()).Name);
        var index = Assert.Single(migration.UpOperations.OfType<CreateIndexOperation>());
        Assert.Equal("UX_artimation_attempt_workload_claim_request", index.Name); Assert.True(index.IsUnique);
        Assert.Equal(new[] { "WorkloadBindingId", "WorkloadClaimRequestId" }, index.Columns);
        Assert.Equal("\"WorkloadClaimRequestId\" IS NOT NULL", index.Filter);
        Assert.Empty(migration.UpOperations.OfType<SqlOperation>()); Assert.Empty(migration.UpOperations.OfType<CreateTableOperation>());
        Assert.Empty(migration.UpOperations.OfType<InsertDataOperation>()); Assert.Empty(migration.UpOperations.OfType<UpdateDataOperation>());
        Assert.Empty(migration.UpOperations.OfType<DeleteDataOperation>());
        var migrations = tenant.Database.GetMigrations().ToArray(); var position = Array.IndexOf(migrations, entry.Key); Assert.True(position > 0);
        await tenant.GetService<IMigrator>().MigrateAsync(migrations[position - 1], ct);
        Assert.Equal(prior, await RequestPriorHistoryAsync(tenant, ct));
        await tenant.GetService<IMigrator>().MigrateAsync(migrations[^1], ct); tenant.ChangeTracker.Clear();
        Assert.Equal(prior, await RequestPriorHistoryAsync(tenant, ct));
        var history = await tenant.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct);
        Assert.Equal(pin.BindingId, history.WorkloadBindingId); Assert.Equal(pin.IdentityFingerprint, history.WorkloadIdentityFingerprint);
        Assert.Null(history.WorkloadClaimRequestId); Assert.Null(history.WorkloadClaimRequestFingerprint);
        Assert.False(tenant.Database.HasPendingModelChanges());
    });

    [Fact]
    public Task PostgreSql_request_migration_down_refuses_persisted_request_receipt_before_schema_or_history_removal() => RunAsync(async (f, ct) =>
    {
        await using var tenant = f.OpenTenant();
        var job = (await f.Service().AdmitManualAsync(tenant, f.Target, f.Command("request-migration-retain-receipt"), f.Current, ct)).Job;
        tenant.ChangeTracker.Clear(); var request = ClaimFoundationRequest(); var binding = Guid.NewGuid(); var identity = new string('b', 64);
        var receipt = ClaimFoundationAttempt(job.Id, binding, identity, f.Target, request);
        tenant.Add(receipt); await tenant.SaveChangesAsync(ct); tenant.ChangeTracker.Clear();
        var prior = await RequestPriorHistoryAsync(tenant, ct);
        var assembly = tenant.GetService<IMigrationsAssembly>();
        var entry = Assert.Single(assembly.Migrations, value => assembly.CreateMigration(value.Value, tenant.Database.ProviderName!).UpOperations
            .OfType<AddColumnOperation>().Any(operation => operation.Table == "artimation_job_attempts" && operation.Name == "WorkloadClaimRequestId"));
        var migration = assembly.CreateMigration(entry.Value, tenant.Database.ProviderName!);
        var guard = Assert.IsType<SqlOperation>(migration.DownOperations[0]);
        Assert.Contains("WorkloadClaimRequestId", guard.Sql, StringComparison.Ordinal);
        Assert.Contains("WorkloadClaimRequestFingerprint", guard.Sql, StringComparison.Ordinal);
        Assert.Contains("RAISE EXCEPTION", guard.Sql, StringComparison.OrdinalIgnoreCase);
        var migrations = tenant.Database.GetMigrations().ToArray(); var position = Array.IndexOf(migrations, entry.Key); Assert.True(position > 0);
        var denial = await Assert.ThrowsAsync<PostgresException>(() =>
            tenant.GetService<IMigrator>().MigrateAsync(migrations[position - 1], ct));
        Assert.Equal(PostgresErrorCodes.RaiseException, denial.SqlState);
        tenant.ChangeTracker.Clear();
        Assert.Contains(entry.Key, await tenant.Database.GetAppliedMigrationsAsync(ct));
        Assert.Equal(prior, await RequestPriorHistoryAsync(tenant, ct));
        await using var restart = f.OpenTenant(); var intact = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct);
        ArtimationRunnerClaimRequestFingerprint.RequireReceipt(intact, f.Target, binding, identity, request);
        Assert.Equal(receipt.LeaseToken, intact.LeaseToken); Assert.Equal(receipt.Id, intact.Id);
        Assert.False(restart.Database.HasPendingModelChanges());
    });
    private static ArtimationRunnerClaimRequestEnvelope ClaimFoundationRequest() =>
        new(Guid.NewGuid(), ArtimationProtocol.CurrentVersion, "1.0.0", new string('a', 64));
    private static ArtimationJobAttempt ClaimFoundationAttempt(Guid job, Guid binding, string identity, Guid target, ArtimationRunnerClaimRequestEnvelope request) => new()
    {
        JobId = job, AttemptNumber = 1, RunnerInstanceId = Guid.NewGuid(), RunnerApplicationVersion = request.ApplicationVersion,
        RunnerBuildSha256 = request.BuildSha256, WorkloadBindingId = binding, WorkloadIdentityFingerprint = identity,
        WorkloadClaimRequestId = request.RequestId,
        WorkloadClaimRequestFingerprint = ArtimationRunnerClaimRequestFingerprint.Compute(target, binding, identity, request),
        LeaseAcquiredAtUtc = DateTime.UtcNow, LeaseExpiresAtUtc = DateTime.UtcNow.AddMinutes(1)
    };
    private static async Task<Exception?> SaveInitialRequestRowAsync(TenantDbContext db, CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); return null; }
        catch (DbUpdateException error) { return error; }
    }
    private sealed class ClaimRequestInsertBarrier : SaveChangesInterceptor
    {
        private int _entered; private readonly TaskCompletionSource<bool> _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData data, InterceptionResult<int> result, CancellationToken ct = default)
        {
            if (data.Context is TenantDbContext db && db.ChangeTracker.Entries<ArtimationJobAttempt>()
                .Any(value => value.State == EntityState.Added && value.Entity.WorkloadClaimRequestId.HasValue))
            {
                if (Interlocked.Increment(ref _entered) == 2) _ready.TrySetResult(true);
                await _ready.Task.WaitAsync(TimeSpan.FromSeconds(15), ct);
            }
            return result;
        }
    }
    private static async Task<string> RequestPriorHistoryAsync(TenantDbContext tenant, CancellationToken ct) => JsonSerializer.Serialize(new
    {
        Jobs = await tenant.ArtimationJobs.AsNoTracking().OrderBy(value => value.Id).Select(value => new
        { value.Id, value.TargetOrganizationId, value.ExecutionBindingId, value.ExecutionId, value.State, value.AttemptCount, value.BindingFingerprint, value.ConcurrencyToken }).ToArrayAsync(ct),
        Attempts = await tenant.ArtimationJobAttempts.AsNoTracking().OrderBy(value => value.Id).Select(value => new
        { value.Id, value.JobId, value.AttemptNumber, value.RunnerInstanceId, value.RunnerApplicationVersion, value.RunnerBuildSha256,
            value.WorkloadBindingId, value.WorkloadIdentityFingerprint, value.LeaseToken, value.LeaseAcquiredAtUtc,
            value.LeaseExpiresAtUtc, value.LastHeartbeatAtUtc, value.StartedAtUtc, value.CompletedAtUtc, value.FailureCode,
            value.FailureMessage, value.Retryable, value.State, value.ConcurrencyToken }).ToArrayAsync(ct),
        Transitions = await tenant.ArtimationJobTransitions.AsNoTracking().OrderBy(value => value.Id).Select(value => new
        { value.Id, value.JobId, value.AttemptId, value.SequenceNumber, value.ReasonCode, value.ToState, value.RunnerInstanceId }).ToArrayAsync(ct)
    });
}