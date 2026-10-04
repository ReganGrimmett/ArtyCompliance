using System.Data.Common;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Security;
using Arty.Application.Technologies;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationRunnerWorkloadPostgreSqlTests
{
    private static bool Required => Environment.GetEnvironmentVariable("ARTY_REQUIRE_POSTGRES_REGRESSION") == "1";

    [Fact]
    public Task PostgreSql_enrollment_restart_disable_and_reenrollment_preserve_immutable_identity_history() => RunAsync(async (f, ct) =>
    {
        ArtimationRunnerEnrollmentState original;
        await using (var db = f.Open()) original = await f.Enrollment(db).EnrollAsync(f.Target, f.Command, f.Current, ct);
        await using (var restart = f.Open())
        {
            var identity = await f.Identity(restart).RequireAsync(f.Principal, ct);
            Assert.Equal(original.Registration.RunnerInstanceId, identity.Registration.RunnerInstanceId);
            await f.Enrollment(restart).DisableAsync(f.Target, original.Registration.RunnerInstanceId,
                original.WorkloadConcurrencyToken, f.Current, ct);
        }
        await using var before = f.Open();
        var historical = JsonSerializer.Serialize(await before.ArtimationRunnerWorkloadBindings.AsNoTracking().SingleAsync(ct));
        var denial = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => f.Identity(before).RequireAsync(f.Principal, ct));
        Assert.Equal(403, denial.StatusCode);
        ArtimationRunnerEnrollmentState next;
        var freshObject = Guid.NewGuid();
        await using (var db = f.Open()) next = await f.Enrollment(db).EnrollAsync(f.Target, f.Command with
        {
            ServicePrincipalObjectId = freshObject, ExpectedRegistrationToken = original.Registration.ConcurrencyToken
        }, f.Current, ct);
        await using var verify = f.Open();
        Assert.NotEqual(original.WorkloadBindingId, next.WorkloadBindingId);
        Assert.Equal(original.Registration.Id, next.Registration.Id);
        Assert.Equal(historical, JsonSerializer.Serialize(await verify.ArtimationRunnerWorkloadBindings.AsNoTracking()
            .SingleAsync(value => value.Id == original.WorkloadBindingId, ct)));
        Assert.Equal(next.WorkloadBindingId, (await f.Identity(verify).RequireAsync(f.Principal with { ServicePrincipalObjectId = freshObject }, ct)).WorkloadBindingId);
        Assert.Single(await verify.ArtimationRunnerRegistrations.AsNoTracking().ToArrayAsync(ct));
        Assert.Equal(2, await verify.ArtimationRunnerWorkloadBindings.CountAsync(ct));
        Assert.Equal(3, await verify.SecurityAuditEvents.CountAsync(ct));
        Assert.Empty(await verify.Permissions.ToArrayAsync(ct));
        Assert.Empty(await verify.RolePermissions.ToArrayAsync(ct));
    });

    [Fact]
    public Task PostgreSql_simultaneous_same_principal_enrollment_has_one_atomic_winner_and_no_orphan_registration() => RunAsync(async (f, ct) =>
    {
        var barrier = new RegistrationSaveBarrier();
        await using var first = f.Open(barrier);
        await using var second = f.Open(barrier);
        var commands = new[] { f.Command, f.Command with { Registration = f.Command.Registration with { RunnerInstanceId = Guid.NewGuid() } } };
        async Task<(ArtimationRunnerEnrollmentState? Result, Exception? Error)> CaptureAsync(ArtyDbContext db, EnrollArtimationRunnerWorkloadCommand command)
        {
            try { return (await f.Enrollment(db).EnrollAsync(f.Target, command, f.Current, ct), null); }
            catch (Exception exception) { return (null, exception); }
        }
        var outcomes = await Task.WhenAll(CaptureAsync(first, commands[0]), CaptureAsync(second, commands[1]));
        Assert.Equal(2, barrier.Arrivals);
        var winner = Assert.Single(outcomes, value => value.Result is not null).Result!;
        var conflict = Assert.IsType<ArtimationRunnerWorkloadException>(Assert.Single(outcomes, value => value.Error is not null).Error);
        Assert.Equal(409, conflict.StatusCode);
        Assert.Equal("artimation.runner.workload.identity_conflict", conflict.Code);
        Assert.False(first.ChangeTracker.HasChanges());
        Assert.False(second.ChangeTracker.HasChanges());
        Assert.Null(first.Database.CurrentTransaction);
        Assert.Null(second.Database.CurrentTransaction);
        await using var verify = f.Open();
        var registration = Assert.Single(await verify.ArtimationRunnerRegistrations.AsNoTracking().ToArrayAsync(ct));
        var binding = Assert.Single(await verify.ArtimationRunnerWorkloadBindings.AsNoTracking().ToArrayAsync(ct));
        Assert.Equal(winner.Registration.Id, registration.Id);
        Assert.Equal(registration.Id, binding.RunnerRegistrationId);
        Assert.Equal(winner.WorkloadBindingId, binding.Id);
        Assert.Single(await verify.SecurityAuditEvents.AsNoTracking().ToArrayAsync(ct));
    });

    [Fact]
    public Task PostgreSql_owned_commit_failure_rolls_back_every_row_and_same_context_retry_succeeds() => RunAsync(async (f, ct) =>
    {
        var failure = new FailingCommit { Armed = true };
        await using var db = f.Open(failure);
        var service = f.Enrollment(db);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => service.EnrollAsync(f.Target, f.Command, f.Current, ct));
        Assert.Equal("Synthetic runner workload commit failure.", error.Message);
        Assert.False(db.ChangeTracker.HasChanges());
        Assert.Null(db.Database.CurrentTransaction);
        await using (var verify = f.Open())
        {
            Assert.Empty(await verify.ArtimationRunnerRegistrations.ToArrayAsync(ct));
            Assert.Empty(await verify.ArtimationRunnerWorkloadBindings.ToArrayAsync(ct));
            Assert.Empty(await verify.SecurityAuditEvents.ToArrayAsync(ct));
        }
        failure.Armed = false;
        var result = await service.EnrollAsync(f.Target, f.Command, f.Current, ct);
        await using var restart = f.Open();
        Assert.Equal(result.WorkloadBindingId, (await restart.ArtimationRunnerWorkloadBindings.AsNoTracking().SingleAsync(ct)).Id);
        Assert.Single(await restart.ArtimationRunnerRegistrations.ToArrayAsync(ct));
        Assert.Single(await restart.SecurityAuditEvents.ToArrayAsync(ct));
    });

    [Fact]
    public Task PostgreSql_enrollment_rejects_caller_transaction_without_committing_or_clearing_caller_state() => RunAsync(async (f, ct) =>
    {
        await using var db = f.Open();
        var organization = await db.Organizations.SingleAsync(value => value.Id == f.Target, ct);
        await using var caller = await db.Database.BeginTransactionAsync(ct);
        var error = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => f.Enrollment(db).EnrollAsync(f.Target, f.Command, f.Current, ct));
        Assert.Equal("artimation.runner.transaction_conflict", error.Code);
        Assert.Same(caller, db.Database.CurrentTransaction);
        Assert.Equal(EntityState.Unchanged, db.Entry(organization).State);
        organization.Name = "Caller pending transaction update";
        await db.SaveChangesAsync(ct);
        await using (var independent = f.Open())
            Assert.Equal("Synthetic PostgreSQL Runner Organization", (await independent.Organizations.SingleAsync(value => value.Id == f.Target, ct)).Name);
        await caller.RollbackAsync(ct);
        db.ChangeTracker.Clear();
        Assert.Equal("Synthetic PostgreSQL Runner Organization", (await db.Organizations.SingleAsync(value => value.Id == f.Target, ct)).Name);
        Assert.Empty(await db.ArtimationRunnerRegistrations.ToArrayAsync(ct));
        Assert.Empty(await db.ArtimationRunnerWorkloadBindings.ToArrayAsync(ct));
        Assert.Empty(await db.SecurityAuditEvents.ToArrayAsync(ct));
    });

    [Fact]
    public Task PostgreSql_actual_workload_migration_constraints_and_down_up_preserve_prior_registry_capacity_and_audit() => RunAsync(async (f, ct) =>
    {
        await using var db = f.Open();
        var legacy = new ArtimationRunnerRegistration
        {
            RunnerInstanceId = Guid.NewGuid(), RunnerType = ArtimationRunnerTypes.Web, ScopeType = ArtimationRunnerScopes.Hosted,
            AllowedCloudEnvironmentsJson = "[\"Commercial\"]", ApplicationVersion = "0.9.0", BuildSha256 = new string('c', 64),
            ProtocolVersion = 1, MaxConcurrentJobs = 1
        };
        var capacity = new ArtimationRunnerCapacityLease
        {
            RunnerRegistration = legacy, RunnerRegistrationId = legacy.Id, RunnerInstanceId = legacy.RunnerInstanceId,
            TargetOrganizationId = f.Target, JobId = Guid.NewGuid(), AttemptId = Guid.NewGuid(), LeaseToken = Guid.NewGuid(),
            AcquiredAtUtc = DateTime.UtcNow, LastRenewedAtUtc = DateTime.UtcNow, ExpiresAtUtc = DateTime.UtcNow.AddMinutes(1)
        };
        db.AddRange(legacy, capacity);
        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();
        var priorRegistration = JsonSerializer.Serialize(await db.ArtimationRunnerRegistrations.AsNoTracking().SingleAsync(ct));
        var priorCapacity = JsonSerializer.Serialize(await db.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync(ct));
        Assert.Empty(await db.ArtimationRunnerWorkloadBindings.ToArrayAsync(ct));
        var assembly = db.GetService<IMigrationsAssembly>();
        var entry = Assert.Single(assembly.Migrations, item => assembly.CreateMigration(item.Value, db.Database.ProviderName!).UpOperations
            .OfType<CreateTableOperation>().Any(table => table.Name == "artimation_runner_workload_bindings"));
        var migration = assembly.CreateMigration(entry.Value, db.Database.ProviderName!);
        Assert.Equal("artimation_runner_workload_bindings", Assert.Single(migration.UpOperations.OfType<CreateTableOperation>()).Name);
        Assert.Empty(migration.UpOperations.OfType<InsertDataOperation>());
        Assert.Empty(migration.UpOperations.OfType<UpdateDataOperation>());
        Assert.Empty(migration.UpOperations.OfType<DeleteDataOperation>());
        Assert.Empty(migration.UpOperations.OfType<SqlOperation>());
        var sql = db.GetService<IMigrationsSqlGenerator>();
        async Task ApplyAsync(IReadOnlyList<MigrationOperation> operations)
        {
            foreach (var command in sql.Generate(operations, db.Model))
                await db.Database.ExecuteSqlRawAsync(command.CommandText.Replace("{", "{{", StringComparison.Ordinal).Replace("}", "}}", StringComparison.Ordinal), ct);
            db.ChangeTracker.Clear();
        }
        // Current-model schema is a faithful synthetic consumption fixture, not a full central migration-chain claim.
        await ApplyAsync(migration.DownOperations);
        await ApplyAsync(migration.UpOperations);
        Assert.Empty(await db.ArtimationRunnerWorkloadBindings.ToArrayAsync(ct)); // No automatic legacy enrollment.
        Assert.Equal(priorRegistration, JsonSerializer.Serialize(await db.ArtimationRunnerRegistrations.AsNoTracking().SingleAsync(ct)));
        Assert.Equal(priorCapacity, JsonSerializer.Serialize(await db.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync(ct)));
        var enrolled = await f.Enrollment(db).EnrollAsync(f.Target, f.Command, f.Current, ct);
        var row = await db.ArtimationRunnerWorkloadBindings.AsNoTracking().SingleAsync(ct);
        var duplicate = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync(
            $"""INSERT INTO artimation_runner_workload_bindings ("Id","RunnerRegistrationId","OrganizationIdentityProviderId","AuthorityProfileKey","Issuer","TenantId","ServicePrincipalObjectId","ApplicationId","IsEnabled","EnrolledAtUtc","DisabledAtUtc","ConcurrencyToken") SELECT {Guid.NewGuid()},"RunnerRegistrationId","OrganizationIdentityProviderId","AuthorityProfileKey","Issuer","TenantId","ServicePrincipalObjectId","ApplicationId","IsEnabled","EnrolledAtUtc","DisabledAtUtc",{Guid.NewGuid()} FROM artimation_runner_workload_bindings WHERE "Id" = {row.Id}""", ct));
        Assert.Equal(PostgresErrorCodes.UniqueViolation, duplicate.SqlState);
        var badProvider = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync(
            $"""UPDATE artimation_runner_workload_bindings SET "OrganizationIdentityProviderId" = {Guid.NewGuid()} WHERE "Id" = {row.Id}""", ct));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, badProvider.SqlState);
        var badRegistration = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync(
            $"""UPDATE artimation_runner_workload_bindings SET "RunnerRegistrationId" = {Guid.NewGuid()} WHERE "Id" = {row.Id}""", ct));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, badRegistration.SqlState);
        var audit = JsonSerializer.Serialize(await db.SecurityAuditEvents.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct));
        var retainedRegistration = JsonSerializer.Serialize(await db.ArtimationRunnerRegistrations.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct));
        await ApplyAsync(migration.DownOperations);
        await ApplyAsync(migration.UpOperations);
        // Down intentionally removes only this new enrollment table; it is not a preservation promise for its own rows.
        Assert.Empty(await db.ArtimationRunnerWorkloadBindings.ToArrayAsync(ct));
        Assert.Equal(retainedRegistration, JsonSerializer.Serialize(await db.ArtimationRunnerRegistrations.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct)));
        Assert.Equal(priorCapacity, JsonSerializer.Serialize(await db.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync(ct)));
        Assert.Equal(audit, JsonSerializer.Serialize(await db.SecurityAuditEvents.AsNoTracking().OrderBy(value => value.Id).ToArrayAsync(ct)));
        Assert.Empty(await db.Permissions.ToArrayAsync(ct));
        Assert.Empty(await db.RolePermissions.ToArrayAsync(ct));
        Assert.Equal(enrolled.Registration.Id, (await db.ArtimationRunnerRegistrations.SingleAsync(value => value.RunnerInstanceId == f.Command.Registration.RunnerInstanceId, ct)).Id);
    });

    private static async Task RunAsync(Func<Fixture, CancellationToken, Task> body)
    {
        if (!Required) return;
        using var setup = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        await using var fixture = await Fixture.CreateAsync(setup.Token);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        await body(fixture, deadline.Token);
    }

    private sealed class RegistrationSaveBarrier : SaveChangesInterceptor
    {
        private readonly TaskCompletionSource<bool> _arrived = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _arrivals;
        public int Arrivals => Volatile.Read(ref _arrivals);
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (eventData.Context!.ChangeTracker.Entries<ArtimationRunnerRegistration>().Any(value => value.State == EntityState.Added))
            {
                if (Interlocked.Increment(ref _arrivals) == 2) _arrived.TrySetResult(true);
                await _arrived.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
            }
            return result;
        }
    }

    private sealed class FailingCommit : DbTransactionInterceptor
    {
        public bool Armed { get; set; }
        public override ValueTask<InterceptionResult> TransactionCommittingAsync(DbTransaction transaction,
            TransactionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
        {
            if (Armed) throw new InvalidOperationException("Synthetic runner workload commit failure.");
            return new(result);
        }
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private readonly string _admin;
        private readonly string _connection;
        private readonly string _name;
        public Guid Target { get; } = Guid.NewGuid();
        public Guid Tenant { get; } = Guid.NewGuid();
        public ArtimationRunnerWorkloadPrincipal Principal { get; }
        public ArtimationRunnerAuthenticationOptions Authentication { get; }
        public ActiveSecurityContext Current { get; }
        public EnrollArtimationRunnerWorkloadCommand Command { get; }
        private Fixture(string admin, string connection, string name)
        {
            (_admin, _connection, _name) = (admin, connection, name);
            var issuer = $"https://login.example.test/{Tenant:D}/v2.0";
            Authentication = new() { Enabled = true, AuthorityProfileKey = "synthetic", Authority = "https://login.example.test/organizations/v2.0",
                Audience = "api://arty-synthetic-runner", TrustedIssuers = [issuer] };
            Principal = new(Authentication.AuthorityProfileKey, issuer, Tenant, Guid.NewGuid(), Guid.NewGuid());
            Current = new(Guid.NewGuid(), Target, Target, null, AccessPath.DirectMember, null, null,
                new HashSet<string> { ArtyPermissions.Artimation.Runner.Admin });
            Command = new(new(Guid.NewGuid(), ArtimationRunnerTypes.Web, ArtimationRunnerScopes.Organization, Target,
                [TechnologyCloudEnvironments.Commercial], "1.0.0", new string('a', 64), 1, 1),
                Authentication.AuthorityProfileKey, issuer, Tenant, Principal.ServicePrincipalObjectId, Principal.ApplicationId);
        }
        public ArtyDbContext Open(params IInterceptor[] interceptors) => new(new DbContextOptionsBuilder<ArtyDbContext>()
            .UseNpgsql(_connection, options => options.CommandTimeout(15)).AddInterceptors(interceptors).Options);
        public ArtimationRunnerEnrollmentService Enrollment(ArtyDbContext db) => new(db, new(db), Options.Create(Authentication));
        public ArtimationRunnerWorkloadIdentityResolver Identity(ArtyDbContext db) => new(db, new(db));
        public static async Task<Fixture> CreateAsync(CancellationToken ct)
        {
            var source = Environment.GetEnvironmentVariable("ARTY_STEP240EB2C3_POSTGRES");
            Assert.False(string.IsNullOrWhiteSpace(source), "Configured local PostgreSQL acceptance connection is required.");
            var name = "arty_step241g_runner_workload_" + Guid.NewGuid().ToString("N");
            var admin = new NpgsqlConnectionStringBuilder(source) { Database = "postgres", Pooling = false, Timeout = 5 }.ConnectionString;
            var connection = new NpgsqlConnectionStringBuilder(source) { Database = name, Pooling = false, Timeout = 5 }.ConnectionString;
            var fixture = new Fixture(admin, connection, name);
            try
            {
                await using (var server = new NpgsqlConnection(admin))
                {
                    await server.OpenAsync(ct);
                    await using var create = server.CreateCommand();
                    create.CommandTimeout = 15;
                    create.CommandText = $"""CREATE DATABASE "{name}" """;
                    await create.ExecuteNonQueryAsync(ct);
                }
                await using var db = fixture.Open();
                // All current central mapped tables are created without migration data/backfill.
                // The migration test separately exercises the actual workload migration's Up/Down operations.
                // EF RawSql formats braces even when no parameters are supplied; generated
                // check-constraint regexes must remain literal PostgreSQL SQL.
                await db.Database.ExecuteSqlRawAsync(db.Database.GenerateCreateScript()
                    .Replace("{", "{{", StringComparison.Ordinal).Replace("}", "}}", StringComparison.Ordinal), ct);
                var organization = new Organization { Id = fixture.Target, Name = "Synthetic PostgreSQL Runner Organization", Slug = "synthetic-runner" };
                db.AddRange(organization, new OrganizationIdentityProvider
                {
                    Organization = organization, OrganizationId = fixture.Target, ProviderType = IdentityProviderType.MicrosoftEntra,
                    Issuer = fixture.Principal.Issuer, ExternalTenantId = fixture.Tenant.ToString("D")
                });
                await db.SaveChangesAsync(ct);
                return fixture;
            }
            catch { await fixture.DisposeAsync(); throw; }
        }
        public async ValueTask DisposeAsync()
        {
            using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            await using var server = new NpgsqlConnection(_admin);
            await server.OpenAsync(cleanup.Token);
            await using var drop = server.CreateCommand();
            drop.CommandTimeout = 15;
            drop.CommandText = $"""DROP DATABASE IF EXISTS "{_name}" WITH (FORCE)""";
            await drop.ExecuteNonQueryAsync(cleanup.Token);
        }
    }
}