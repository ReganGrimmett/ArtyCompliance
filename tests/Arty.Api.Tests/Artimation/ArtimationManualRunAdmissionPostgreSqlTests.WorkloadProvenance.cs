using System.Data.Common;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationManualRunAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_workload_claim_commits_exact_original_provenance_and_capacity_then_reloads() => RunAsync(async (f, ct) =>
    {
        await using var central = (await f.ControlPlanes.OpenAsync(ct));
        var enrolled = await SeedWorkloadConsumptionAsync(f, central.Db, ct);
        await using var tenant = f.OpenTenant();
        var admitted = await f.Service().AdmitManualAsync(tenant, f.Target, f.Command("workload-provenance-claim"), f.Current, ct);
        tenant.ChangeTracker.Clear();
        var pin = await WorkloadPinAsync(f, central.Db, enrolled.Principal, ct);
        var dispatcher = new ArtimationDispatcherTenantService(new(central.Db), new(central.Db), f.Authority);
        var lease = await dispatcher.ClaimNextForWorkloadAsync(tenant, f.Target, pin, ct);
        Assert.NotNull(lease);
        Assert.Equal(admitted.Job.Id, lease!.JobId);
        await using var restart = f.OpenTenant();
        var attempt = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct);
        Assert.Equal(enrolled.Binding.Id, attempt.WorkloadBindingId); Assert.Equal(pin.IdentityFingerprint, attempt.WorkloadIdentityFingerprint);
        Assert.Equal(lease.LeaseToken, attempt.LeaseToken); Assert.Equal(lease.AttemptId, attempt.Id);
        Assert.Equal(enrolled.Registration.RunnerInstanceId, attempt.RunnerInstanceId);
        Assert.Equal(enrolled.Registration.BuildSha256, attempt.RunnerBuildSha256);
        Assert.Equal(ArtimationAttemptStates.Dispatching, attempt.State);
        var reservation = await central.Db.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync(ct);
        Assert.Equal(f.Target, reservation.TargetOrganizationId); Assert.Equal(attempt.Id, reservation.AttemptId);
        Assert.Equal(attempt.LeaseToken, reservation.LeaseToken); Assert.Null(reservation.ReleasedAtUtc);
        Assert.Single(await restart.ArtimationJobTransitions.AsNoTracking().Where(value => value.ReasonCode == "dispatch.lease.acquired").ToArrayAsync(ct));
        Assert.False(tenant.ChangeTracker.HasChanges()); Assert.Null(tenant.Database.CurrentTransaction);
    });

    [Fact]
    public Task PostgreSql_original_binding_disable_waits_through_owned_claim_commit_then_fresh_authority_denies() => RunAsync(async (f, ct) =>
    {
        await using var central = await f.ControlPlanes.OpenAsync(ct);
        var enrolled = await SeedWorkloadConsumptionAsync(f, central.Db, ct);
        await using (var admission = f.OpenTenant())
            await f.Service().AdmitManualAsync(admission, f.Target, f.Command("workload-binding-commit-fence"), f.Current, ct);
        var gate = new WorkloadAttemptSaveGate();
        await using var tenant = f.OpenTenant(gate);
        var pin = await WorkloadPinAsync(f, central.Db, enrolled.Principal, ct);
        var dispatcher = new ArtimationDispatcherTenantService(new(central.Db), new(central.Db), f.Authority);
        var claim = dispatcher.ClaimNextForWorkloadAsync(tenant, f.Target, pin, ct);
        Task<int>? disable = null;
        try
        {
            await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(15), ct);
            await using var writer = await f.OpenConnectionAsync(false, ct);
            await using var command = writer.CreateCommand(); command.CommandTimeout = 15;
            command.CommandText = "UPDATE artimation_runner_workload_bindings SET \"IsEnabled\" = FALSE, \"DisabledAtUtc\" = now(), \"ConcurrencyToken\" = @token WHERE \"Id\" = @id";
            command.Parameters.AddWithValue("token", Guid.NewGuid()); command.Parameters.AddWithValue("id", enrolled.Binding.Id);
            disable = command.ExecuteNonQueryAsync(ct);
            await f.WaitForBlockingAsync(writer.ProcessID, ct);
            Assert.False(disable.IsCompleted);
            gate.Release.TrySetResult(true);
            Assert.NotNull(await claim);
            Assert.Equal(1, await disable);
        }
        finally { gate.Release.TrySetResult(true); if (!claim.IsCompleted) await claim; }
        await using var restart = f.OpenTenant(); var attempt = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct);
        Assert.Equal(pin.BindingId, attempt.WorkloadBindingId); Assert.Equal(pin.IdentityFingerprint, attempt.WorkloadIdentityFingerprint);
        var denial = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() =>
            WorkloadPinAsync(f, central.Db, enrolled.Principal, ct));
        Assert.Equal(403, denial.StatusCode);
    });

    [Fact]
    public Task PostgreSql_registration_change_during_transition_await_denies_claim_and_releases_provisional_capacity() => RunAsync(async (f, ct) =>
    {
        await using var central = await f.ControlPlanes.OpenAsync(ct);
        var enrolled = await SeedWorkloadConsumptionAsync(f, central.Db, ct);
        ArtimationJobState original;
        await using (var admission = f.OpenTenant())
            original = (await f.Service().AdmitManualAsync(admission, f.Target, f.Command("workload-final-registration-check"), f.Current, ct)).Job;
        var gate = new WorkloadTransitionReadGate();
        await using var tenant = f.OpenTenant(gate);
        var pin = await WorkloadPinAsync(f, central.Db, enrolled.Principal, ct);
        var dispatcher = new ArtimationDispatcherTenantService(new(central.Db), new(central.Db), f.Authority);
        var claim = dispatcher.ClaimNextForWorkloadAsync(tenant, f.Target, pin, ct);
        try
        {
            await gate.Entered.Task.WaitAsync(TimeSpan.FromSeconds(15), ct);
            await using var writer = await f.ControlPlanes.OpenAsync(ct);
            var registry = new ArtimationRunnerRegistryService(writer.Db);
            var before = await registry.GetAsync(enrolled.Registration.RunnerInstanceId, ct);
            Assert.NotNull(before);
            Assert.Single(await writer.Db.ArtimationRunnerCapacityLeases.AsNoTracking().Where(value => value.ReleasedAtUtc == null).ToArrayAsync(ct));
            await registry.RegisterOrUpdateAsync(new(before!.RunnerInstanceId, before.RunnerType, before.ScopeType,
                before.ScopeOrganizationId, before.AllowedCloudEnvironments, before.ApplicationVersion, new string('b', 64),
                before.ProtocolVersion, before.MaxConcurrentJobs), before.ConcurrencyToken, ct);
            gate.Release.TrySetResult(true);
            var denial = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => claim);
            Assert.Equal(403, denial.StatusCode);
        }
        finally { gate.Release.TrySetResult(true); }
        Assert.False(tenant.ChangeTracker.HasChanges()); Assert.Null(tenant.Database.CurrentTransaction);
        await using var restart = f.OpenTenant();
        var job = await restart.ArtimationJobs.AsNoTracking().SingleAsync(ct);
        Assert.Equal(original.Id, job.Id); Assert.Equal(original.ConcurrencyToken, job.ConcurrencyToken);
        Assert.Equal(ArtimationJobStates.Queued, job.State); Assert.Equal(0, job.AttemptCount);
        Assert.Empty(await restart.ArtimationJobAttempts.AsNoTracking().ToArrayAsync(ct));
        Assert.Empty(await restart.ArtimationJobTransitions.AsNoTracking().Where(value => value.ReasonCode == "dispatch.lease.acquired").ToArrayAsync(ct));
        await using var verify = await f.ControlPlanes.OpenAsync(ct);
        var capacity = await verify.Db.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync(ct);
        Assert.NotNull(capacity.ReleasedAtUtc); Assert.Equal("dispatch.tenant_commit_failed", capacity.ReleaseReason);
        Assert.True((await verify.Db.ArtimationRunnerWorkloadBindings.AsNoTracking().SingleAsync(ct)).IsEnabled);
        Assert.Equal(new string('b', 64), (await new ArtimationRunnerRegistryService(verify.Db).GetAsync(enrolled.Registration.RunnerInstanceId, ct))!.BuildSha256);
    });
    [Fact]
    public Task PostgreSql_attempt_workload_constraint_and_caller_transaction_are_fail_closed() => RunAsync(async (f, ct) =>
    {
        await using var central = await f.ControlPlanes.OpenAsync(ct);
        var enrolled = await SeedWorkloadConsumptionAsync(f, central.Db, ct);
        await using var tenant = f.OpenTenant();
        var admitted = await f.Service().AdmitManualAsync(tenant, f.Target, f.Command("workload-caller-owned-scope"), f.Current, ct);
        tenant.ChangeTracker.Clear();
        var pin = await WorkloadPinAsync(f, central.Db, enrolled.Principal, ct);
        var dispatcher = new ArtimationDispatcherTenantService(new(central.Db), new(central.Db), f.Authority);
        await using (var caller = await tenant.Database.BeginTransactionAsync(ct))
        {
            var error = await Assert.ThrowsAsync<ArtimationDispatchException>(() =>
                dispatcher.ClaimNextForWorkloadAsync(tenant, f.Target, pin, ct));
            Assert.Equal("artimation.dispatch.unit_of_work.invalid", error.Code);
            Assert.Same(caller, tenant.Database.CurrentTransaction);
            Assert.Empty(await tenant.ArtimationJobAttempts.AsNoTracking().ToArrayAsync(ct));
            await caller.RollbackAsync(ct);
        }
        Assert.NotNull(await dispatcher.ClaimNextForWorkloadAsync(tenant, f.Target, pin, ct));
        tenant.ChangeTracker.Clear(); var attempt = await tenant.ArtimationJobAttempts.SingleAsync(ct);
        var old = JsonSerializer.Serialize(attempt, new JsonSerializerOptions { ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles });
        attempt.WorkloadBindingId = Guid.NewGuid();
        await Assert.ThrowsAsync<InvalidOperationException>(() => tenant.SaveChangesAsync(ct)); tenant.ChangeTracker.Clear();
        var invalid = await Assert.ThrowsAsync<PostgresException>(() => tenant.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE artimation_job_attempts SET \"WorkloadIdentityFingerprint\" = NULL WHERE \"Id\" = {attempt.Id}", ct));
        Assert.Equal(PostgresErrorCodes.CheckViolation, invalid.SqlState);
        var empty = await Assert.ThrowsAsync<PostgresException>(() => tenant.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE artimation_job_attempts SET \"WorkloadBindingId\" = {Guid.Empty} WHERE \"Id\" = {attempt.Id}", ct));
        Assert.Equal(PostgresErrorCodes.CheckViolation, empty.SqlState);
        await using var restart = f.OpenTenant();
        var persisted = await restart.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct);
        Assert.Equal(pin.BindingId, persisted.WorkloadBindingId); Assert.Equal(pin.IdentityFingerprint, persisted.WorkloadIdentityFingerprint);
        Assert.Equal(admitted.Job.Id, persisted.JobId);
    });

    [Fact]
    public Task PostgreSql_actual_attempt_provenance_migration_has_no_backfill_and_preserves_prior_history_down_up() => RunAsync(async (f, ct) =>
    {
        await using var central = await f.ControlPlanes.OpenAsync(ct);
        var enrolled = await SeedWorkloadConsumptionAsync(f, central.Db, ct);
        await using var tenant = f.OpenTenant();
        await f.Service().AdmitManualAsync(tenant, f.Target, f.Command("workload-migration-prior-history"), f.Current, ct);
        tenant.ChangeTracker.Clear();
        var dispatcher = new ArtimationDispatcherTenantService(new(central.Db), new(central.Db), f.Authority);
        Assert.NotNull(await dispatcher.ClaimNextAsync(tenant, f.Target, enrolled.Registration.RunnerInstanceId, ct));
        var prior = await SnapshotAsync();
        var assembly = tenant.GetService<IMigrationsAssembly>();
        var migrationEntry = Assert.Single(assembly.Migrations, entry => assembly.CreateMigration(entry.Value, tenant.Database.ProviderName!).UpOperations
            .OfType<AddColumnOperation>().Any(value => value.Table == "artimation_job_attempts" && value.Name == "WorkloadBindingId"));
        var migration = assembly.CreateMigration(migrationEntry.Value, tenant.Database.ProviderName!);
        Assert.Equal(new[] { "WorkloadBindingId", "WorkloadIdentityFingerprint" }, migration.UpOperations.OfType<AddColumnOperation>()
            .Select(value => value.Name).OrderBy(value => value, StringComparer.Ordinal).ToArray());
        Assert.All(migration.UpOperations.OfType<AddColumnOperation>(), value => { Assert.True(value.IsNullable); Assert.Equal("artimation_job_attempts", value.Table); Assert.Null(value.DefaultValue); });
        Assert.Single(migration.UpOperations.OfType<AddCheckConstraintOperation>());
        Assert.Empty(migration.UpOperations.OfType<CreateTableOperation>()); Assert.Empty(migration.UpOperations.OfType<SqlOperation>());
        Assert.Empty(migration.UpOperations.OfType<InsertDataOperation>()); Assert.Empty(migration.UpOperations.OfType<UpdateDataOperation>());
        Assert.Empty(migration.UpOperations.OfType<DeleteDataOperation>());
        var migrations = tenant.Database.GetMigrations().ToArray(); var index = Array.IndexOf(migrations, migrationEntry.Key);
        Assert.True(index > 0); // Later tenant migrations are reversed first and restored to the actual latest checkpoint below.
        await tenant.GetService<IMigrator>().MigrateAsync(migrations[index - 1], ct);
        Assert.Equal(prior, await SnapshotAsync());
        await tenant.GetService<IMigrator>().MigrateAsync(migrations[^1], ct); tenant.ChangeTracker.Clear();
        Assert.Equal(prior, await SnapshotAsync());
        var historical = await tenant.ArtimationJobAttempts.AsNoTracking().SingleAsync(ct);
        Assert.Null(historical.WorkloadBindingId); Assert.Null(historical.WorkloadIdentityFingerprint);
        Assert.False(tenant.Database.HasPendingModelChanges());
        async Task<string> SnapshotAsync() => JsonSerializer.Serialize(new
        {
            Jobs = await tenant.ArtimationJobs.AsNoTracking().OrderBy(value => value.Id).Select(value => new
            { value.Id, value.TargetOrganizationId, value.ExecutionBindingId, value.ExecutionId, value.State, value.AttemptCount, value.BindingFingerprint, value.ConcurrencyToken }).ToArrayAsync(ct),
            Attempts = await tenant.ArtimationJobAttempts.AsNoTracking().OrderBy(value => value.Id).Select(value => new
            { value.Id, value.JobId, value.RunnerInstanceId, value.RunnerBuildSha256, value.LeaseToken, value.LeaseAcquiredAtUtc,
                value.LeaseExpiresAtUtc, value.State, value.ConcurrencyToken }).ToArrayAsync(ct),
            Transitions = await tenant.ArtimationJobTransitions.AsNoTracking().OrderBy(value => value.Id).Select(value => new
            { value.Id, value.JobId, value.AttemptId, value.SequenceNumber, value.ReasonCode, value.ToState, value.RunnerInstanceId }).ToArrayAsync(ct)
        });
    });

    // Adds exactly the mapped runner registration/binding/capacity tables to the established four-table central
    // source-consumption fixture. Trusted initial identity setup is synthetic; Claim/identity/capacity/source guard are production.
    private static async Task<(ArtimationRunnerRegistration Registration, ArtimationRunnerWorkloadBinding Binding,
        ArtimationRunnerWorkloadPrincipal Principal)> SeedWorkloadConsumptionAsync(Fixture f, ArtyDbContext db, CancellationToken ct)
    {
        var model = db.GetService<IDesignTimeModel>().Model;
        var tableNames = new HashSet<string>(new[] { typeof(ArtimationRunnerRegistration), typeof(ArtimationRunnerWorkloadBinding),
            typeof(ArtimationRunnerCapacityLease) }.Select(type => model.FindEntityType(type)!.GetTableName()!), StringComparer.Ordinal);
        var operations = db.GetService<IMigrationsModelDiffer>().GetDifferences(null, model.GetRelationalModel())
            .Where(value => value is CreateTableOperation table && tableNames.Contains(table.Name) ||
                value is CreateIndexOperation index && tableNames.Contains(index.Table)).ToArray();
        foreach (var command in db.GetService<IMigrationsSqlGenerator>().Generate(operations, model))
            await db.Database.ExecuteSqlRawAsync(command.CommandText, ct);
        var registration = new ArtimationRunnerRegistration
        {
            RunnerInstanceId = Guid.NewGuid(), RunnerType = ArtimationRunnerTypes.Windows, ScopeType = ArtimationRunnerScopes.Organization,
            ScopeOrganizationId = f.Target, AllowedCloudEnvironmentsJson = "[\"Commercial\"]", ApplicationVersion = "1.0.0",
            BuildSha256 = new string('a', 64), ProtocolVersion = ArtimationProtocol.CurrentVersion, MaxConcurrentJobs = 2
        };
        var binding = new ArtimationRunnerWorkloadBinding
        {
            RunnerRegistrationId = registration.Id, OrganizationIdentityProviderId = f.IdentityProviderId,
            AuthorityProfileKey = "local-postgres-acceptance", Issuer = $"https://login.microsoftonline.com/{f.DirectoryTenant:D}/v2.0",
            TenantId = f.DirectoryTenant, ServicePrincipalObjectId = Guid.NewGuid(), ApplicationId = Guid.NewGuid()
        };
        db.AddRange(registration, binding); await db.SaveChangesAsync(ct); db.ChangeTracker.Clear();
        return (registration, binding, new(binding.AuthorityProfileKey, binding.Issuer, binding.TenantId, binding.ServicePrincipalObjectId, binding.ApplicationId));
    }
    private static Task<ArtimationRunnerWorkloadClaimPin> WorkloadPinAsync(Fixture f, ArtyDbContext db,
        ArtimationRunnerWorkloadPrincipal principal, CancellationToken ct)
    {
        var request = new DefaultHttpContext(); ArtimationRunnerPrincipalValidator.BindRequest(request, principal);
        return ArtimationRunnerWorkloadClaimPin.CreateAsync(request, new(db, new(db)), f.ControlPlanes, ct);
    }
    private sealed class WorkloadTransitionReadGate : DbCommandInterceptor
    {
        public TaskCompletionSource<bool> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<bool> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("artimation_job_transitions", StringComparison.Ordinal) &&
                eventData.Context!.ChangeTracker.Entries<Arty.Api.Data.Tenant.Entities.ArtimationJobAttempt>().Any(value => value.State == EntityState.Added))
            { Entered.TrySetResult(true); await Release.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken); }
            return result;
        }
    }

    private sealed class WorkloadAttemptSaveGate : SaveChangesInterceptor
    {
        public TaskCompletionSource<bool> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<bool> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (eventData.Context!.ChangeTracker.Entries<Arty.Api.Data.Tenant.Entities.ArtimationJobAttempt>().Any(value => value.State == EntityState.Added))
            { Entered.TrySetResult(true); await Release.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken); }
            return result;
        }
    }
}