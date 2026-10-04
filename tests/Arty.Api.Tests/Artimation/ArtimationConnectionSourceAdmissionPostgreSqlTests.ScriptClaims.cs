using System.Data.Common;
using System.Text;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Secrets;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Scripts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Arty.Api.Tests.Artimation;

public sealed partial class ArtimationConnectionSourceAdmissionPostgreSqlTests
{
    [Fact]
    public Task PostgreSql_script_claim_rechecks_real_source_after_secret_resolution_before_running_or_capacity() => RunAsync(async (f, ct) =>
    {
        var secretGate = new AsyncGate();
        var secret = new ControlledSecretResolver(async token => { await secretGate.EnterAsync(token); });
        await using var script = await ScriptClaimFixture.CreateAsync(f, secret, ct);
        await using var db = f.OpenTenant();
        var claim = script.ClaimAsync(db, ct);
        try
        {
            await secretGate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct);
            await f.RevokeSourceAsync(ct);
            secretGate.Release();
            Assert.Null(await claim.WaitAsync(TimeSpan.FromSeconds(15), ct));
        }
        finally { secretGate.Release(); await claim; }
        await using var restart = f.OpenTenant();
        var run = await restart.Set<ArtimationScriptTestRun>().SingleAsync(ct);
        Assert.Equal(ArtimationScriptTestRunStates.Failed, run.State);
        Assert.Equal("artimation.script.test.connection_stale", run.FailureCode);
        Assert.Null(run.StartedAtUtc);
        Assert.Null(run.RunnerInstanceId);
        Assert.Null(run.AttemptId);
        Assert.Null(run.LeaseToken);
        Assert.Null(run.TestSnapshotId);
        Assert.Equal(1, secret.Calls);
        await using var control = f.OpenControl();
        Assert.Empty(await control.ArtimationRunnerCapacityLeases.ToArrayAsync(ct));
        Assert.Empty(await restart.ArtimationAuditEvents.Where(value => value.EventType == "artimation.script.test_run_claimed").ToArrayAsync(ct));
        Assert.Empty(await restart.Set<ArtimationScriptTestSnapshot>().ToArrayAsync(ct));
        await AssertScriptMetadataSanitizedAsync(restart, ct);
    });

    [Fact]
    public Task PostgreSql_script_claim_temporary_authority_failure_after_secret_keeps_queue_and_retry_claims_once() => RunAsync(async (f, ct) =>
    {
        var secret = new ControlledSecretResolver(_ =>
        {
            f.ControlPlanes.BeforeNextOpen(static _ => Task.FromException(new ArtimationConnectionAuthorityUnavailableException()));
            return Task.CompletedTask;
        });
        await using var script = await ScriptClaimFixture.CreateAsync(f, secret, ct);
        await using var db = f.OpenTenant();
        var error = await Assert.ThrowsAsync<ArtimationScriptTestRunException>(() => script.ClaimAsync(db, ct));
        Assert.Equal(503, error.StatusCode);
        Assert.Equal("artimation.script.test_run.connection_authority_unavailable", error.Code);
        await using (var restart = f.OpenTenant())
        {
            var run = await restart.Set<ArtimationScriptTestRun>().SingleAsync(ct);
            Assert.Equal(ArtimationScriptTestRunStates.Queued, run.State);
            Assert.Equal(script.Queued.ConcurrencyToken, run.ConcurrencyToken);
            Assert.Null(run.StartedAtUtc);
            Assert.Null(run.AttemptId);
            Assert.Null(run.RunnerInstanceId);
            Assert.Null(run.FailureCode);
            Assert.Empty(await restart.ArtimationAuditEvents.Where(value => value.EventType == "artimation.script.test_run_claimed").ToArrayAsync(ct));
        }
        await using (var control = f.OpenControl())
            Assert.Empty(await control.ArtimationRunnerCapacityLeases.ToArrayAsync(ct));
        secret.BeforeReturn = null;
        await using var retryDb = f.OpenTenant();
        var lease = Assert.IsType<ArtimationScriptTestRunLease>(await script.ClaimAsync(retryDb, ct));
        Assert.Equal(f.Target, lease.Request.TargetOrganizationId);
        Assert.Equal(f.RuntimeId, lease.Request.ConnectionId);
        Assert.Equal(f.RuntimeVersionId, lease.Request.ConnectionVersionId);
        Assert.Equal(f.RuntimeFingerprint, lease.Request.ConnectionFingerprint);
        Assert.Equal(2, secret.Calls);
        await using var verifyControl = f.OpenControl();
        var capacity = await verifyControl.ArtimationRunnerCapacityLeases.SingleAsync(ct);
        Assert.Equal(lease.Run.Id, capacity.JobId);
        Assert.Equal(lease.Run.AttemptId, capacity.AttemptId);
        Assert.Equal(lease.LeaseToken, capacity.LeaseToken);
        Assert.Null(capacity.ReleasedAtUtc);
        await using var verify = f.OpenTenant();
        Assert.Equal(ArtimationScriptTestRunStates.Running, (await verify.Set<ArtimationScriptTestRun>().SingleAsync(ct)).State);
        Assert.Single(await verify.ArtimationAuditEvents.Where(value => value.EventType == "artimation.script.test_run_claimed").ToArrayAsync(ct));
        await AssertScriptMetadataSanitizedAsync(verify, ct);
    });

    [Fact]
    public Task PostgreSql_script_claim_source_fence_survives_tenant_commit_and_final_read_denies_revocation() => RunAsync(async (f, ct) =>
    {
        await using var script = await ScriptClaimFixture.CreateAsync(f, new ControlledSecretResolver(), ct);
        var commitGate = new AsyncGate();
        Task<int>? revocation = null;
        var hooks = new ClaimCommitHooks(
            async token => { await commitGate.EnterAsync(token); },
            _ =>
            {
                // The final source read must occur after the owned fence releases.
                // Awaiting the real revoker here also detects a retained-fence deadlock.
                f.ControlPlanes.BeforeNextOpen(async token =>
                {
                    await (revocation ?? throw new InvalidOperationException("Revocation was not started."))
                        .WaitAsync(TimeSpan.FromSeconds(15), token);
                });
                return Task.CompletedTask;
            });
        await using var db = f.OpenTenant(hooks);
        var claim = script.ClaimAsync(db, ct);
        await using var revoker = await f.OpenConnectionAsync(false, ct);
        await using var command = revoker.CreateCommand();
        command.CommandTimeout = 30;
        command.CommandText = """UPDATE application_user_sync_sources SET "CurrentVersionNumber" = 2, "ConcurrencyToken" = @token WHERE "Id" = @id""";
        command.Parameters.AddWithValue("token", Guid.NewGuid());
        command.Parameters.AddWithValue("id", f.SourceId);
        try
        {
            await commitGate.Entered.WaitAsync(TimeSpan.FromSeconds(15), ct);
            revocation = command.ExecuteNonQueryAsync(ct);
            await f.WaitForBlockingAsync(revoker.ProcessID, ct);
            Assert.False(revocation.IsCompleted);
            await using (var outside = f.OpenTenant())
            {
                Assert.Equal(ArtimationScriptTestRunStates.Queued, (await outside.Set<ArtimationScriptTestRun>().SingleAsync(ct)).State);
                Assert.Empty(await outside.ArtimationAuditEvents.Where(value => value.EventType == "artimation.script.test_run_claimed").ToArrayAsync(ct));
            }
            await using (var capacityControl = f.OpenControl())
            {
                var capacity = await capacityControl.ArtimationRunnerCapacityLeases.SingleAsync(ct);
                Assert.Equal(f.Target, capacity.TargetOrganizationId);
                Assert.Equal(script.Queued.Id, capacity.JobId);
                Assert.Null(capacity.ReleasedAtUtc);
            }
            commitGate.Release();
            Assert.Null(await claim.WaitAsync(TimeSpan.FromSeconds(20), ct));
            await revocation;
        }
        finally
        {
            commitGate.Release();
            try { await claim; }
            finally { if (revocation is not null) await revocation; }
        }
        await using var restart = f.OpenTenant();
        var run = await restart.Set<ArtimationScriptTestRun>().SingleAsync(ct);
        Assert.Equal(ArtimationScriptTestRunStates.Failed, run.State);
        Assert.NotNull(run.StartedAtUtc);
        Assert.Equal("artimation.script.test.connection_stale", run.FailureCode);
        Assert.Equal(f.Target, run.TargetOrganizationId);
        Assert.Null(run.TestSnapshotId);
        Assert.Single(await restart.ArtimationAuditEvents.Where(value => value.EventType == "artimation.script.test_run_claimed").ToArrayAsync(ct));
        await using var control = f.OpenControl();
        var released = await control.ArtimationRunnerCapacityLeases.SingleAsync(ct);
        Assert.Equal(run.AttemptId, released.AttemptId);
        Assert.Equal(run.LeaseToken, released.LeaseToken);
        Assert.NotNull(released.ReleasedAtUtc);
        Assert.Equal("script_test.connection_stale_before_handoff", released.ReleaseReason);
        await AssertScriptMetadataSanitizedAsync(restart, ct);
    });

    [Fact]
    public Task PostgreSql_script_claim_postcommit_unavailable_requeues_exact_run_for_new_lease_and_denies_revoked_retry() => RunAsync(async (f, ct) =>
    {
        await using var script = await ScriptClaimFixture.CreateAsync(f, new ControlledSecretResolver(), ct, runnerCapacity: 2);
        ArtimationScriptTestRun original;
        await using (var before = f.OpenTenant()) original = await before.Set<ArtimationScriptTestRun>().AsNoTracking().SingleAsync(ct);
        var faultRemaining = 1;
        var hooks = new ClaimCommitHooks(afterCommit: _ =>
        {
            if (Interlocked.Exchange(ref faultRemaining, 0) == 1)
                f.ControlPlanes.BeforeNextOpen(static _ => Task.FromException(new ArtimationConnectionAuthorityUnavailableException()));
            return Task.CompletedTask;
        });
        await using var db = f.OpenTenant(hooks);
        ArtimationScriptTestRunLease? handedOff = null;
        var error = await Assert.ThrowsAsync<ArtimationScriptTestRunException>(async () => { handedOff = await script.ClaimAsync(db, ct); });
        Assert.Equal(503, error.StatusCode);
        Assert.Equal("artimation.script.test_run.connection_authority_unavailable", error.Code);
        Assert.Null(handedOff);
        Assert.Null(db.Database.CurrentTransaction);
        ArtimationRunnerCapacityLease oldCapacity;
        await using (var control = f.OpenControl())
        {
            oldCapacity = await control.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync(ct);
            Assert.Equal(original.Id, oldCapacity.JobId);
            Assert.Equal(f.Target, oldCapacity.TargetOrganizationId);
            Assert.NotNull(oldCapacity.ReleasedAtUtc);
            Assert.Equal("script_test.authority_unavailable_before_handoff", oldCapacity.ReleaseReason);
        }
        await using (var restart = f.OpenTenant())
        {
            var requeued = await restart.Set<ArtimationScriptTestRun>().AsNoTracking().SingleAsync(ct);
            AssertQueuedScriptPins(original, requeued);
            AssertUnclaimedScriptRun(requeued);
            Assert.NotEqual(original.ConcurrencyToken, requeued.ConcurrencyToken);
            await AssertClaimRequeueAuditAsync(restart, original.ExecutionId, oldCapacity, ct);
            Assert.Empty(await restart.Set<ArtimationScriptTestSnapshot>().ToArrayAsync(ct));
        }
        ArtimationScriptTestRunLease retry;
        await using (var retryDb = f.OpenTenant())
            retry = Assert.IsType<ArtimationScriptTestRunLease>(await script.ClaimAsync(retryDb, ct));
        Assert.Equal(original.Id, retry.Run.Id);
        Assert.Equal(original.ExecutionId, retry.Run.ExecutionId);
        Assert.Equal(f.Target, retry.Request.TargetOrganizationId);
        Assert.Equal(f.RuntimeFingerprint, retry.Request.ConnectionFingerprint);
        Assert.Equal(oldCapacity.RunnerInstanceId, retry.Run.RunnerInstanceId);
        Assert.NotEqual(oldCapacity.AttemptId, retry.Run.AttemptId!.Value);
        Assert.NotEqual(oldCapacity.LeaseToken, retry.LeaseToken);
        await using (var staleDb = f.OpenTenant())
        {
            var stale = await Assert.ThrowsAsync<ArtimationScriptTestRunException>(() => script.Service.HeartbeatAsync(staleDb,
                new(f.Target, original.Id, oldCapacity.RunnerInstanceId, oldCapacity.AttemptId, oldCapacity.LeaseToken,
                    retry.Run.ConcurrencyToken), ct));
            Assert.Equal(409, stale.StatusCode);
            Assert.Equal("artimation.script.test_run.lease_mismatch", stale.Code);
        }
        await using (var control = f.OpenControl())
        {
            var history = await control.ArtimationRunnerCapacityLeases.AsNoTracking().ToArrayAsync(ct);
            Assert.Equal(2, history.Length);
            var active = Assert.Single(history, value => value.ReleasedAtUtc is null);
            Assert.Equal(retry.Run.Id, active.JobId);
            Assert.Equal(retry.Run.AttemptId, active.AttemptId);
            Assert.Equal(retry.LeaseToken, active.LeaseToken);
            Assert.Contains(history, value => value.Id == oldCapacity.Id && value.ReleasedAtUtc == oldCapacity.ReleasedAtUtc);
        }
        // A second run can use the runner's second capacity slot. Its outage
        // remains queued, but a real source revocation must deny a fresh retry.
        var second = await script.QueueAgainAsync(ct);
        ArtimationScriptTestRun secondOriginal;
        await using (var beforeSecond = f.OpenTenant())
            secondOriginal = await beforeSecond.Set<ArtimationScriptTestRun>().AsNoTracking().SingleAsync(value => value.Id == second.Id, ct);
        var secondFaultRemaining = 1;
        var secondHooks = new ClaimCommitHooks(afterCommit: _ =>
        {
            if (Interlocked.Exchange(ref secondFaultRemaining, 0) == 1)
                f.ControlPlanes.BeforeNextOpen(static _ => Task.FromException(new ArtimationConnectionAuthorityUnavailableException()));
            return Task.CompletedTask;
        });
        await using (var secondDb = f.OpenTenant(secondHooks))
        {
            var secondError = await Assert.ThrowsAsync<ArtimationScriptTestRunException>(() => script.ClaimAsync(secondDb, ct));
            Assert.Equal(503, secondError.StatusCode);
        }
        await using (var restart = f.OpenTenant())
        {
            var requeued = await restart.Set<ArtimationScriptTestRun>().AsNoTracking().SingleAsync(value => value.Id == second.Id, ct);
            AssertQueuedScriptPins(secondOriginal, requeued);
            AssertUnclaimedScriptRun(requeued);
            await using var control = f.OpenControl();
            var released = await control.ArtimationRunnerCapacityLeases.AsNoTracking().SingleAsync(value => value.JobId == second.Id, ct);
            Assert.NotNull(released.ReleasedAtUtc);
            Assert.Equal("script_test.authority_unavailable_before_handoff", released.ReleaseReason);
            await AssertClaimRequeueAuditAsync(restart, second.ExecutionId, released, ct);
        }
        await f.RevokeSourceAsync(ct);
        await using (var revokedDb = f.OpenTenant()) Assert.Null(await script.ClaimAsync(revokedDb, ct));
        await using var final = f.OpenTenant();
        var rejected = await final.Set<ArtimationScriptTestRun>().AsNoTracking().SingleAsync(value => value.Id == second.Id, ct);
        Assert.Equal(ArtimationScriptTestRunStates.Failed, rejected.State);
        Assert.Equal("artimation.script.test.connection_stale", rejected.FailureCode);
        Assert.Equal(second.ExecutionId, rejected.ExecutionId);
        Assert.Null(rejected.StartedAtUtc);
        Assert.Null(rejected.AttemptId);
        Assert.Null(rejected.LeaseToken);
        Assert.Null(rejected.TestSnapshotId);
        var stillRunning = await final.Set<ArtimationScriptTestRun>().AsNoTracking().SingleAsync(value => value.Id == original.Id, ct);
        Assert.Equal(ArtimationScriptTestRunStates.Running, stillRunning.State);
        Assert.Equal(retry.Run.AttemptId, stillRunning.AttemptId);
        Assert.Equal(retry.LeaseToken, stillRunning.LeaseToken);
        Assert.Equal(3, await final.ArtimationAuditEvents.CountAsync(value => value.EventType == "artimation.script.test_run_claimed", ct));
        Assert.Equal(2, await final.ArtimationAuditEvents.CountAsync(value => value.EventType == "artimation.script.test_run_claim_requeued", ct));
        Assert.Empty(await final.Set<ArtimationScriptTestSnapshot>().ToArrayAsync(ct));
        await using var finalControl = f.OpenControl();
        var capacities = await finalControl.ArtimationRunnerCapacityLeases.AsNoTracking().ToArrayAsync(ct);
        Assert.Equal(3, capacities.Length);
        Assert.Single(capacities, value => value.ReleasedAtUtc is null && value.LeaseToken == retry.LeaseToken);
        Assert.Equal(2, capacities.Count(value => value.ReleaseReason == "script_test.authority_unavailable_before_handoff"));
        await AssertScriptMetadataSanitizedAsync(final, ct);
    });

    private static void AssertQueuedScriptPins(ArtimationScriptTestRun expected, ArtimationScriptTestRun actual)
    {
        Assert.Equal(expected.Id, actual.Id);
        Assert.Equal(expected.ExecutionId, actual.ExecutionId);
        Assert.Equal(expected.ScriptDefinitionId, actual.ScriptDefinitionId);
        Assert.Equal(expected.ValidationSnapshotId, actual.ValidationSnapshotId);
        Assert.Equal(expected.TargetOrganizationId, actual.TargetOrganizationId);
        Assert.Equal(expected.ConnectionId, actual.ConnectionId);
        Assert.Equal(expected.ConnectionVersionId, actual.ConnectionVersionId);
        Assert.Equal(expected.ConnectionFingerprint, actual.ConnectionFingerprint);
        Assert.Equal(expected.CloudEnvironment, actual.CloudEnvironment);
        Assert.Equal(expected.DraftFingerprint, actual.DraftFingerprint);
        Assert.Equal(expected.ContentSha256, actual.ContentSha256);
        Assert.Equal(expected.ContractFingerprint, actual.ContractFingerprint);
        Assert.Equal(expected.ScriptConcurrencyTokenAtQueue, actual.ScriptConcurrencyTokenAtQueue);
        Assert.Equal(expected.ParametersJson, actual.ParametersJson);
        Assert.Equal(expected.RuntimeEngine, actual.RuntimeEngine);
        Assert.Equal(expected.TimeoutSeconds, actual.TimeoutSeconds);
        Assert.Equal(expected.RequestedByUserId, actual.RequestedByUserId);
        Assert.Equal(expected.RequestedActorOrganizationId, actual.RequestedActorOrganizationId);
        Assert.Equal(expected.RequestedAccessPath, actual.RequestedAccessPath);
        Assert.Equal(expected.RequestedDesignation, actual.RequestedDesignation);
        Assert.Equal(expected.RequestedAccessGrantId, actual.RequestedAccessGrantId);
        Assert.Equal(expected.CreatedAtUtc, actual.CreatedAtUtc);
    }

    private static void AssertUnclaimedScriptRun(ArtimationScriptTestRun run)
    {
        Assert.Equal(ArtimationScriptTestRunStates.Queued, run.State);
        Assert.Null(run.RunnerInstanceId);
        Assert.Null(run.TargetMachineId);
        Assert.Null(run.AttemptId);
        Assert.Null(run.RunnerApplicationVersion);
        Assert.Null(run.RunnerBuildSha256);
        Assert.Null(run.LeaseToken);
        Assert.Null(run.LeaseExpiresAtUtc);
        Assert.Null(run.StartedAtUtc);
        Assert.Null(run.CancellationRequestedAtUtc);
        Assert.Null(run.CompletedAtUtc);
        Assert.Null(run.TestSnapshotId);
        Assert.Null(run.FailureCode);
    }

    private static async Task AssertClaimRequeueAuditAsync(TenantDbContext db, Guid executionId,
        ArtimationRunnerCapacityLease capacity, CancellationToken ct)
    {
        var events = await db.ArtimationAuditEvents.AsNoTracking().Where(value =>
            value.EventType == "artimation.script.test_run_claimed" || value.EventType == "artimation.script.test_run_claim_requeued").ToArrayAsync(ct);
        foreach (var eventType in new[] { "artimation.script.test_run_claimed", "artimation.script.test_run_claim_requeued" })
        {
            var matched = events.Where(value => value.EventType == eventType).Select(value => JsonDocument.Parse(value.MetadataJson)).ToArray();
            try
            {
                var document = Assert.Single(matched, value => value.RootElement.GetProperty("executionId").GetGuid() == executionId);
                Assert.Equal(capacity.JobId, document.RootElement.GetProperty("testRunId").GetGuid());
                Assert.Equal(capacity.RunnerInstanceId, document.RootElement.GetProperty("runnerInstanceId").GetGuid());
                Assert.Equal(capacity.AttemptId, document.RootElement.GetProperty("attemptId").GetGuid());
                Assert.False(document.RootElement.TryGetProperty("leaseToken", out _));
                if (eventType == "artimation.script.test_run_claim_requeued")
                {
                    Assert.Equal("artimation.script.test_run.connection_authority_unavailable", document.RootElement.GetProperty("reason").GetString());
                    var tokenFingerprint = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(capacity.LeaseToken.ToByteArray())).ToLowerInvariant();
                    Assert.Equal(tokenFingerprint, document.RootElement.GetProperty("leaseTokenFingerprint").GetString());
                }
            }
            finally { foreach (var document in matched) document.Dispose(); }
        }
    }
    private static async Task AssertScriptMetadataSanitizedAsync(TenantDbContext db, CancellationToken ct)
    {
        var metadata = await db.ArtimationAuditEvents.AsNoTracking().Select(value => value.MetadataJson).ToArrayAsync(ct);
        var parameters = await db.Set<ArtimationScriptTestRun>().AsNoTracking().Select(value => value.ParametersJson).ToArrayAsync(ct);
        foreach (var value in metadata.Concat(parameters))
        {
            Assert.DoesNotContain(ControlledSecretResolver.Value, value, StringComparison.Ordinal);
            Assert.DoesNotContain("synthetic-script-sentinel", value, StringComparison.Ordinal);
            Assert.DoesNotContain("secretref:keyvault:synthetic-approval", value, StringComparison.Ordinal);
        }
    }

    private sealed partial class Fixture
    {
        public ArtyDbContext OpenControl() => new(_central.Options<ArtyDbContext>());
        public async Task RevokeSourceAsync(CancellationToken ct)
        {
            await using var connection = await OpenConnectionAsync(false, ct);
            await using var command = connection.CreateCommand();
            command.CommandTimeout = 15;
            command.CommandText = """UPDATE application_user_sync_sources SET "CurrentVersionNumber" = 2, "ConcurrencyToken" = @token WHERE "Id" = @id""";
            command.Parameters.AddWithValue("token", Guid.NewGuid());
            command.Parameters.AddWithValue("id", SourceId);
            Assert.Equal(1, await command.ExecuteNonQueryAsync(ct));
        }
    }

    private sealed partial class ControlPlaneFactory
    {
        private Func<CancellationToken, Task>? _beforeNextOpen;
        public void BeforeNextOpen(Func<CancellationToken, Task> hook)
        {
            if (Interlocked.CompareExchange(ref _beforeNextOpen, hook, null) is not null)
                throw new InvalidOperationException("A control-plane open hook is already pending.");
        }
        private async Task BeforeOpenAsync(CancellationToken ct)
        {
            var hook = Interlocked.Exchange(ref _beforeNextOpen, null);
            if (hook is not null) await hook(ct);
        }
    }

    private sealed class AsyncGate
    {
        private readonly TaskCompletionSource<bool> _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource<bool> _released = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task Entered => _entered.Task;
        public async Task EnterAsync(CancellationToken ct)
        {
            _entered.TrySetResult(true);
            await _released.Task.WaitAsync(ct);
        }
        public void Release() => _released.TrySetResult(true);
    }

    private sealed class ControlledSecretResolver(Func<CancellationToken, Task>? beforeReturn = null) : ISecretReferenceResolver
    {
        public const string Value = "resolved-source-secret-sentinel";
        public Func<CancellationToken, Task>? BeforeReturn { get; set; } = beforeReturn;
        private int _calls;
        public int Calls => Volatile.Read(ref _calls);
        public async Task<string> ResolveAsync(string secretReference, CancellationToken cancellationToken = default)
        {
            Assert.Equal("secretref:keyvault:synthetic-approval", secretReference);
            Interlocked.Increment(ref _calls);
            if (BeforeReturn is not null) await BeforeReturn(cancellationToken);
            return Value;
        }
    }

    private sealed class ClaimCommitHooks(
        Func<CancellationToken, Task>? beforeCommit = null,
        Func<CancellationToken, Task>? afterCommit = null) : DbTransactionInterceptor
    {
        public override async ValueTask<InterceptionResult> TransactionCommittingAsync(
            DbTransaction transaction, TransactionEventData eventData,
            InterceptionResult result, CancellationToken cancellationToken = default)
        {
            if (beforeCommit is not null) await beforeCommit(cancellationToken);
            return result;
        }
        public override async Task TransactionCommittedAsync(DbTransaction transaction,
            TransactionEndEventData eventData, CancellationToken cancellationToken = default)
        {
            if (afterCommit is not null) await afterCommit(cancellationToken);
        }
    }

    private sealed class ScriptClaimFixture : IAsyncDisposable
    {
        private readonly ArtyDbContext _control;
        private readonly Fixture _source;
        private readonly Guid _runner;
        private readonly QueueArtimationScriptTestRunCommand _queueCommand;
        public ArtimationActorContext Actor => _queueCommand.Actor;
        public ArtimationScriptTestRunTenantService Service { get; }
        public ArtimationScriptTestRunState Queued { get; }
        private ScriptClaimFixture(ArtyDbContext control, Fixture source, Guid runner,
            ArtimationScriptTestRunTenantService service, ArtimationScriptTestRunState queued, QueueArtimationScriptTestRunCommand queueCommand)
        {
            _control = control; _source = source; _runner = runner; Service = service; Queued = queued; _queueCommand = queueCommand;
        }
        public Task<ArtimationScriptTestRunLease?> ClaimAsync(TenantDbContext db, CancellationToken ct) =>
            Service.ClaimNextAsync(db, new(_source.Target, _runner, Guid.NewGuid()), ct);
        public async Task<ArtimationScriptTestRunState> QueueAgainAsync(CancellationToken ct)
        {
            await using var db = _source.OpenTenant();
            return await Service.QueueAsync(db, _queueCommand, ct);
        }
        public static async Task<ScriptClaimFixture> CreateAsync(Fixture source, ISecretReferenceResolver secret, CancellationToken ct, int runnerCapacity = 1)
        {
            var control = source.OpenControl();
            try
            {
                await using var db = source.OpenTenant();
                var actor = new ArtimationActorContext(Guid.NewGuid(), source.Target, source.Target, "DirectMember", null, null);
                var protector = new ScriptContentProtector();
                var scripts = new ArtimationScriptTenantService(db, protector);
                var created = await scripts.CreateAsync(new("source-admission-script", ArtimationRecipeSourceTypes.Organization, source.Target, actor), ct);
                var draft = new ArtimationScriptDraft("Synthetic source claim", null,
                    ArtimationScriptRuntimeEngines.WindowsPowerShell51,
                    "param([guid]$TenantId)\n# synthetic-script-sentinel\n",
                    [new ArtimationScriptParameterDefinition("TenantId", ArtimationScriptParameterValueTypes.Guid, true)],
                    [new ArtimationScriptOutputDefinition("users", ArtimationScriptOutputKinds.File, true, "Entra_Users.csv", "text/csv")],
                    [], ["powershell.core"]);
                var saved = await scripts.SaveDraftAsync(new(created.Id, created.ConcurrencyToken, draft, actor), ct);
                var validation = await scripts.ValidateDraftAsync(new(saved.Id, saved.ConcurrencyToken, actor), ct);
                var registry = new ArtimationRunnerRegistryService(control);
                var runner = await registry.RegisterOrUpdateAsync(new(Guid.NewGuid(), ArtimationRunnerTypes.Windows,
                    ArtimationRunnerScopes.Hosted, null, ["Commercial"], "source.acceptance",
                    ArtimationFingerprint.ComputeObject(new { source.Target }), ArtimationProtocol.CurrentVersion, runnerCapacity), cancellationToken: ct);
                var service = new ArtimationScriptTestRunTenantService(registry,
                    new ArtimationRunnerCapacityLeaseService(control), secret, protector, source.Authority);
                var queueCommand = new QueueArtimationScriptTestRunCommand(created.Id, source.Target, saved.ConcurrencyToken,
                    validation.Id, source.RuntimeId, source.RuntimeVersionId,
                    JsonSerializer.Serialize(new { TenantId = source.DirectoryTenant }), 120, actor);
                var queued = await service.QueueAsync(db, queueCommand, ct);
                return new(control, source, runner.RunnerInstanceId, service, queued, queueCommand);
            }
            catch { await control.DisposeAsync(); throw; }
        }
        public ValueTask DisposeAsync() => _control.DisposeAsync();
    }

    private sealed class ScriptContentProtector : IArtimationScriptContentProtector
    {
        public Task<ArtimationProtectedScriptContent> ProtectAsync(Guid ownerOrganizationId, Guid scriptDefinitionId,
            string purpose, string plaintext, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ArtimationProtectedScriptContent(Convert.ToBase64String(Encoding.UTF8.GetBytes(plaintext)),
                "synthetic-key", ArtimationScriptContentProtectionAlgorithms.Aes256Gcm));
        public Task<string> UnprotectAsync(Guid ownerOrganizationId, Guid scriptDefinitionId, string purpose,
            string ciphertext, string keyId, string algorithm, CancellationToken cancellationToken = default) =>
            Task.FromResult(Encoding.UTF8.GetString(Convert.FromBase64String(ciphertext)));
    }
}
