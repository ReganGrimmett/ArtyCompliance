using System.Data.Common;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationRunnerWorkloadPostgreSqlTests
{
    [Theory]
    [InlineData(false, "binding")]
    [InlineData(false, "provider")]
    [InlineData(false, "organization")]
    [InlineData(false, "registration")]
    [InlineData(true, "binding")]
    [InlineData(true, "provider")]
    [InlineData(true, "organization")]
    [InlineData(true, "registration")]
    public Task PostgreSql_final_identity_reload_denies_authority_revoked_during_registry_materialization(bool heartbeat, string authority) => RunAsync(async (f, ct) =>
    {
        ArtimationRunnerEnrollmentState enrolled;
        await using (var seed = f.Open()) enrolled = await f.Enrollment(seed).EnrollAsync(f.Target, f.Command, f.Current, ct);
        var gate = new RegistryReaderGate(heartbeat ? 3 : 1);
        await using var requestDb = f.Open(gate);
        var context = new DefaultHttpContext();
        ArtimationRunnerPrincipalValidator.BindRequest(context, f.Principal);
        var registry = new ArtimationRunnerRegistryService(requestDb);
        var service = new ArtimationRunnerSelfService(new(requestDb, registry), registry);
        Task pending = heartbeat
            ? service.HeartbeatAsync(context, new(enrolled.Registration.ConcurrencyToken, enrolled.Registration.ProtocolVersion,
                enrolled.Registration.ApplicationVersion, enrolled.Registration.BuildSha256), ct)
            : service.GetAsync(context, ct);
        try
        {
            await RequireGateBeforeCompletionAsync(gate.Entered.Task, pending, ct);
            await using var revoke = f.Open();
            if (authority == "binding")
                await f.Enrollment(revoke).DisableAsync(f.Target, enrolled.Registration.RunnerInstanceId,
                    enrolled.WorkloadConcurrencyToken, f.Current, ct);
            else
            {
                if (authority == "provider") (await revoke.OrganizationIdentityProviders.SingleAsync(ct)).IsEnabled = false;
                if (authority == "organization") (await revoke.Organizations.SingleAsync(value => value.Id == f.Target, ct)).IsActive = false;
                if (authority == "registration") (await revoke.ArtimationRunnerRegistrations.SingleAsync(ct)).IsEnabled = false;
                await revoke.SaveChangesAsync(ct);
            }
            gate.Release.TrySetResult(true);
            var denial = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(async () => await pending);
            Assert.Equal(403, denial.StatusCode);
            Assert.Equal("artimation.runner.workload.denied", denial.Code);
            Assert.Equal(heartbeat ? 3 : 1, gate.RegistryReads);
            await using var verify = f.Open();
            var stored = await verify.ArtimationRunnerRegistrations.AsNoTracking().SingleAsync(ct);
            if (heartbeat) Assert.NotEqual(enrolled.Registration.ConcurrencyToken, stored.ConcurrencyToken);
            else Assert.Equal(enrolled.Registration.ConcurrencyToken, stored.ConcurrencyToken);
            Assert.Equal(authority == "binding" ? 2 : 1, await verify.SecurityAuditEvents.CountAsync(ct));
            Assert.Single(await verify.ArtimationRunnerWorkloadBindings.ToArrayAsync(ct));
            Assert.Empty(await verify.ArtimationRunnerCapacityLeases.ToArrayAsync(ct));
            var freshDenial = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(() => f.Identity(verify).RequireAsync(f.Principal, ct));
            Assert.Equal(403, freshDenial.StatusCode);
        }
        finally
        {
            gate.Release.TrySetResult(true);
            await Record.ExceptionAsync(async () => await pending.WaitAsync(TimeSpan.FromSeconds(15), ct));
        }
    });

    [Fact]
    public Task PostgreSql_enrollment_policy_update_holds_binding_fence_until_commit_and_concurrent_disable_wins_afterward() => RunAsync(async (f, ct) =>
    {
        ArtimationRunnerEnrollmentState enrolled;
        await using (var seed = f.Open()) enrolled = await f.Enrollment(seed).EnrollAsync(f.Target, f.Command, f.Current, ct);
        var gate = new RegistrationUpdateSaveGate();
        await using var updateDb = f.Open(gate);
        await using var disableDb = f.Open();
        var disablePid = await BackendPidAsync(disableDb, ct);
        var changed = f.Command with
        {
            ExpectedRegistrationToken = enrolled.Registration.ConcurrencyToken,
            Registration = f.Command.Registration with { ApplicationVersion = "1.0.1", MaxConcurrentJobs = 2 }
        };
        var update = f.Enrollment(updateDb).EnrollAsync(f.Target, changed, f.Current, ct);
        Task<ArtimationRunnerEnrollmentState>? disable = null;
        try
        {
            await RequireGateBeforeCompletionAsync(gate.Entered.Task, update, ct);
            disable = f.Enrollment(disableDb).DisableAsync(f.Target, enrolled.Registration.RunnerInstanceId,
                enrolled.WorkloadConcurrencyToken, f.Current, ct);
            await RequireBackendLockAsync(f, disablePid, disable, ct);
            gate.Release.TrySetResult(true);
            var updated = await update;
            Assert.True(updated.WorkloadEnabled);
            var disabled = await disable;
            Assert.False(disabled.WorkloadEnabled);
            await using var verify = f.Open();
            var binding = await verify.ArtimationRunnerWorkloadBindings.AsNoTracking().SingleAsync(ct);
            Assert.Equal(enrolled.WorkloadBindingId, binding.Id);
            Assert.False(binding.IsEnabled);
            Assert.NotNull(binding.DisabledAtUtc);
            var runner = await verify.ArtimationRunnerRegistrations.AsNoTracking().SingleAsync(ct);
            Assert.Equal("1.0.1", runner.ApplicationVersion);
            Assert.Equal(2, runner.MaxConcurrentJobs);
            Assert.Equal(updated.Registration.ConcurrencyToken, runner.ConcurrencyToken);
            Assert.Equal(3, await verify.SecurityAuditEvents.CountAsync(ct));
            Assert.False(updateDb.ChangeTracker.HasChanges());
            Assert.False(disableDb.ChangeTracker.HasChanges());
            Assert.Null(updateDb.Database.CurrentTransaction);
            Assert.Null(disableDb.Database.CurrentTransaction);
        }
        finally
        {
            gate.Release.TrySetResult(true);
            await Record.ExceptionAsync(async () => await update.WaitAsync(TimeSpan.FromSeconds(15), ct));
            if (disable is not null) await Record.ExceptionAsync(async () => await disable.WaitAsync(TimeSpan.FromSeconds(15), ct));
        }
    });
    [Fact]
    public Task PostgreSql_enrollment_waiting_on_committed_disable_rejects_stale_binding_without_update_or_reenrollment() => RunAsync(async (f, ct) =>
    {
        ArtimationRunnerEnrollmentState enrolled;
        await using (var seed = f.Open()) enrolled = await f.Enrollment(seed).EnrollAsync(f.Target, f.Command, f.Current, ct);
        var gate = new WorkloadCommitGate();
        await using var disableDb = f.Open(gate);
        await using var updateDb = f.Open();
        var updatePid = await BackendPidAsync(updateDb, ct);
        var disable = f.Enrollment(disableDb).DisableAsync(f.Target, enrolled.Registration.RunnerInstanceId,
            enrolled.WorkloadConcurrencyToken, f.Current, ct);
        Task<ArtimationRunnerEnrollmentState>? update = null;
        try
        {
            await RequireGateBeforeCompletionAsync(gate.Entered.Task, disable, ct);
            update = f.Enrollment(updateDb).EnrollAsync(f.Target, f.Command with
            {
                ExpectedRegistrationToken = enrolled.Registration.ConcurrencyToken,
                Registration = f.Command.Registration with { ApplicationVersion = "1.0.1", MaxConcurrentJobs = 2 }
            }, f.Current, ct);
            await RequireBackendLockAsync(f, updatePid, update, ct);
            gate.Release.TrySetResult(true);
            Assert.False((await disable).WorkloadEnabled);
            var error = await Assert.ThrowsAsync<ArtimationRunnerWorkloadException>(async () => await update);
            Assert.Equal(409, error.StatusCode);
            Assert.Equal("artimation.runner.workload.concurrency", error.Code);
            Assert.False(updateDb.ChangeTracker.HasChanges());
            Assert.Null(updateDb.Database.CurrentTransaction);
            await using var verify = f.Open();
            var runner = await verify.ArtimationRunnerRegistrations.AsNoTracking().SingleAsync(ct);
            Assert.Equal("1.0.0", runner.ApplicationVersion);
            Assert.Equal(1, runner.MaxConcurrentJobs);
            Assert.Equal(enrolled.Registration.ConcurrencyToken, runner.ConcurrencyToken);
            var binding = await verify.ArtimationRunnerWorkloadBindings.AsNoTracking().SingleAsync(ct);
            Assert.Equal(enrolled.WorkloadBindingId, binding.Id);
            Assert.False(binding.IsEnabled);
            Assert.NotNull(binding.DisabledAtUtc);
            Assert.Equal(2, await verify.SecurityAuditEvents.CountAsync(ct));
            // The rejected operation rolled back cleanly. A later explicit reenrollment is independent.
            var fresh = await f.Enrollment(updateDb).EnrollAsync(f.Target, f.Command with
            {
                ServicePrincipalObjectId = Guid.NewGuid(), ExpectedRegistrationToken = enrolled.Registration.ConcurrencyToken
            }, f.Current, ct);
            Assert.True(fresh.WorkloadEnabled);
            Assert.NotEqual(enrolled.WorkloadBindingId, fresh.WorkloadBindingId);
            Assert.Equal(2, await verify.ArtimationRunnerWorkloadBindings.CountAsync(ct));
            Assert.Equal(3, await verify.SecurityAuditEvents.CountAsync(ct));
        }
        finally
        {
            gate.Release.TrySetResult(true);
            await Record.ExceptionAsync(async () => await disable.WaitAsync(TimeSpan.FromSeconds(15), ct));
            if (update is not null) await Record.ExceptionAsync(async () => await update.WaitAsync(TimeSpan.FromSeconds(15), ct));
        }
    });

    private static async Task RequireGateBeforeCompletionAsync(Task entered, Task operation, CancellationToken ct)
    {
        var first = await Task.WhenAny(entered, operation).WaitAsync(TimeSpan.FromSeconds(15), ct);
        if (first == operation)
        {
            var exception = await Record.ExceptionAsync(async () => await operation);
            var failure = exception is ArtimationRunnerWorkloadException authority
                ? $"Status={authority.StatusCode};Code={authority.Code}"
                : exception?.GetType().Name ?? "unexpected success";
            throw new Xunit.Sdk.XunitException("Runner race operation completed before the expected gate: " + failure);
        }
        await entered;
    }

    private static async Task<int> BackendPidAsync(ArtyDbContext db, CancellationToken ct)
    {
        await db.Database.OpenConnectionAsync(ct);
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = "SELECT pg_backend_pid()";
        command.CommandTimeout = 15;
        return (int)(await command.ExecuteScalarAsync(ct))!;
    }

    private static async Task RequireBackendLockAsync(Fixture fixture, int pid, Task pending, CancellationToken ct)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(15));
        await using var observer = fixture.Open();
        await observer.Database.OpenConnectionAsync(deadline.Token);
        while (true)
        {
            await using var command = observer.Database.GetDbConnection().CreateCommand();
            command.CommandText = "SELECT EXISTS (SELECT 1 FROM pg_stat_activity WHERE pid = @pid AND wait_event_type = 'Lock')";
            command.CommandTimeout = 15;
            var parameter = command.CreateParameter();
            parameter.ParameterName = "pid";
            parameter.Value = pid;
            command.Parameters.Add(parameter);
            if ((bool)(await command.ExecuteScalarAsync(deadline.Token))!) return;
            if (pending.IsCompleted) await RequireGateBeforeCompletionAsync(new TaskCompletionSource<bool>().Task, pending, deadline.Token);
            await Task.Delay(TimeSpan.FromMilliseconds(25), deadline.Token);
        }
    }

    private sealed class RegistryReaderGate(int targetRead) : DbCommandInterceptor
    {
        private int _registryReads;
        public int RegistryReads => Volatile.Read(ref _registryReads);
        public TaskCompletionSource<bool> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<bool> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command, CommandExecutedEventData eventData,
            DbDataReader result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("FROM artimation_runner_registrations", StringComparison.Ordinal) &&
                !command.CommandText.Contains("artimation_runner_workload_bindings", StringComparison.Ordinal) &&
                Interlocked.Increment(ref _registryReads) == targetRead)
            {
                Entered.TrySetResult(true);
                await Release.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
            }
            return result;
        }
    }

    private sealed class RegistrationUpdateSaveGate : SaveChangesInterceptor
    {
        public TaskCompletionSource<bool> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<bool> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (eventData.Context!.ChangeTracker.Entries<ArtimationRunnerRegistration>().Any(value => value.State == EntityState.Modified))
            {
                Entered.TrySetResult(true);
                await Release.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
            }
            return result;
        }
    }

    private sealed class WorkloadCommitGate : DbTransactionInterceptor
    {
        public TaskCompletionSource<bool> Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<bool> Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<InterceptionResult> TransactionCommittingAsync(DbTransaction transaction,
            TransactionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
        {
            Entered.TrySetResult(true);
            await Release.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
            return result;
        }
    }
}