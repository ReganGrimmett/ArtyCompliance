using System.Text;
using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Api.Services.Secrets;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Scripts;
using Arty.Application.Artimation.Windows;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Arty.Api.Data.Tenant.Artimation;

public sealed class ArtimationScriptTestRunTenantService
{
    private static readonly TimeSpan LeaseDuration =
        TimeSpan.FromSeconds(90);

    private readonly ArtimationRunnerRegistryService
        _runnerRegistry;

    private readonly ArtimationRunnerCapacityLeaseService
        _capacityLeases;

    private readonly ISecretReferenceResolver
        _secretResolver;

    private readonly IArtimationScriptContentProtector
        _protector;

    public ArtimationScriptTestRunTenantService(
        ArtimationRunnerRegistryService runnerRegistry,
        ArtimationRunnerCapacityLeaseService capacityLeases,
        ISecretReferenceResolver secretResolver,
        IArtimationScriptContentProtector protector)
    {
        _runnerRegistry =
            runnerRegistry ??
            throw new ArgumentNullException(
                nameof(runnerRegistry));

        _capacityLeases =
            capacityLeases ??
            throw new ArgumentNullException(
                nameof(capacityLeases));

        _secretResolver =
            secretResolver ??
            throw new ArgumentNullException(
                nameof(secretResolver));

        _protector =
            protector ??
            throw new ArgumentNullException(
                nameof(protector));
    }

    public async Task<ArtimationScriptTestRunState>
        QueueAsync(
            TenantDbContext db,
            QueueArtimationScriptTestRunCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);

        if (
            command.ScriptDefinitionId == Guid.Empty ||
            command.TargetOrganizationId == Guid.Empty ||
            command.ValidationSnapshotId == Guid.Empty ||
            command.ConnectionId == Guid.Empty ||
            command.ConnectionVersionId == Guid.Empty)
        {
            throw BadRequest(
                "artimation.script.test_run.identity_invalid",
                "Script, target, validation, and Connection identities are required.");
        }

        RequireDirectOwnerActor(
            command.Actor,
            command.TargetOrganizationId);

        var timeoutSeconds =
            command.TimeoutSeconds ??
            120;

        if (
            timeoutSeconds <
                WindowsRunnerRules.MinimumTimeoutSeconds ||
            timeoutSeconds >
                WindowsRunnerRules.MaximumTimeoutSeconds)
        {
            throw BadRequest(
                "artimation.script.test_run.timeout_invalid",
                $"Script test timeout must be {WindowsRunnerRules.MinimumTimeoutSeconds}-{WindowsRunnerRules.MaximumTimeoutSeconds} seconds.");
        }

        var scriptService =
            new ArtimationScriptTenantService(
                db,
                _protector);

        var draft =
            await scriptService
                .PrepareValidatedTestDraftAsync(
                    command.ScriptDefinitionId,
                    command.ExpectedScriptConcurrencyToken,
                    command.ValidationSnapshotId,
                    command.Actor,
                    cancellationToken);

        if (
            draft.OwnerOrganizationId !=
                command.TargetOrganizationId)
        {
            throw Forbidden(
                "artimation.script.test_run.owner_mismatch",
                "Governed Script tests execute only in the owning Organization direct workspace.");
        }

        var connectionVersion =
            await LoadExecutableConnectionAsync(
                db,
                command.TargetOrganizationId,
                command.ConnectionId,
                command.ConnectionVersionId,
                cancellationToken);

        EnsureNetworkOnly(
            connectionVersion);

        var parameters =
            ArtimationPowerShellActionBindingRules
                .BindTestParameters(
                    command.ParametersJson,
                    draft.Draft.Parameters);

        var userId =
            RequireUser(
                command.Actor);

        var now =
            DateTime.UtcNow;

        var run =
            new ArtimationScriptTestRun
            {
                ScriptDefinitionId =
                    draft.ScriptDefinitionId,
                ValidationSnapshotId =
                    draft.ValidationSnapshotId,
                ExecutionId =
                    Guid.NewGuid(),
                TargetOrganizationId =
                    command.TargetOrganizationId,
                ConnectionId =
                    command.ConnectionId,
                ConnectionVersionId =
                    command.ConnectionVersionId,
                ConnectionFingerprint =
                    connectionVersion.Fingerprint,
                CloudEnvironment =
                    connectionVersion.CloudEnvironment,
                DraftFingerprint =
                    draft.DraftFingerprint,
                ContentSha256 =
                    draft.ContentSha256,
                ContractFingerprint =
                    draft.ContractFingerprint,
                RuntimeEngine =
                    draft.Draft.RuntimeEngine,
                ParametersJson =
                    parameters.CanonicalJson,
                ScriptConcurrencyTokenAtQueue =
                    draft.ConcurrencyToken,
                TimeoutSeconds =
                    timeoutSeconds,
                State =
                    ArtimationScriptTestRunStates.Queued,
                RequestedByUserId =
                    userId,
                RequestedActorOrganizationId =
                    command.Actor.ActorOrganizationId,
                RequestedAccessPath =
                    command.Actor.AccessPath,
                RequestedDesignation =
                    command.Actor.Designation,
                RequestedAccessGrantId =
                    command.Actor.AccessGrantId,
                CreatedAtUtc =
                    now,
                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.Set<ArtimationScriptTestRun>()
            .Add(run);

        await scriptService.AddTestRunAuditAsync(
            run.ScriptDefinitionId,
            command.Actor,
            "artimation.script.test_run_queued",
            new
            {
                TestRunId =
                    run.Id,
                run.ExecutionId,
                run.ValidationSnapshotId,
                run.TargetOrganizationId,
                run.ConnectionId,
                run.ConnectionVersionId,
                run.ConnectionFingerprint,
                run.DraftFingerprint,
                run.ContentSha256,
                run.ContractFingerprint,
                run.RuntimeEngine,
                run.TimeoutSeconds
            },
            cancellationToken);

        await SaveAsync(
            db,
            cancellationToken);

        return State(run);
    }

    public async Task<
        IReadOnlyList<ArtimationScriptTestRunState>>
        ListAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid scriptDefinitionId,
            ArtimationActorContext actor,
            int take = 100,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        RequireDirectOwnerActor(
            actor,
            targetOrganizationId);

        var bounded =
            Math.Clamp(
                take,
                1,
                200);

        return await db
            .Set<ArtimationScriptTestRun>()
            .AsNoTracking()
            .Where(
                value =>
                    value.TargetOrganizationId ==
                        targetOrganizationId &&
                    value.ScriptDefinitionId ==
                        scriptDefinitionId)
            .OrderByDescending(
                value =>
                    value.CreatedAtUtc)
            .Take(bounded)
            .Select(
                value =>
                    State(value))
            .ToArrayAsync(
                cancellationToken);
    }

    public async Task<ArtimationScriptTestRunState>
        GetAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid scriptDefinitionId,
            Guid testRunId,
            ArtimationActorContext actor,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        RequireDirectOwnerActor(
            actor,
            targetOrganizationId);

        var run =
            await db.Set<ArtimationScriptTestRun>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            testRunId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.ScriptDefinitionId ==
                            scriptDefinitionId,
                    cancellationToken) ??
            throw NotFound();

        return State(run);
    }

    /*
     * Internal runner transport seam.
     * No human/API route maps this method in Step 241E.
     * Step 241G may expose it only through runner-authenticated transport.
     */
    public async Task<ArtimationScriptTestRunLease?>
        ClaimNextAsync(
            TenantDbContext db,
            ClaimArtimationScriptTestRunCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);

        if (
            command.TargetOrganizationId ==
                Guid.Empty ||
            command.RunnerInstanceId ==
                Guid.Empty ||
            command.TargetMachineId ==
                Guid.Empty)
        {
            throw BadRequest(
                "artimation.script.test_run.claim_identity_invalid",
                "Target, runner, and target-machine identities are required.");
        }

        var now =
            DateTime.UtcNow;

        var candidates =
            await db.Set<ArtimationScriptTestRun>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.State ==
                            ArtimationScriptTestRunStates
                                .Queued)
                .OrderBy(
                    value =>
                        value.CreatedAtUtc)
                .Take(20)
                .ToArrayAsync(
                    cancellationToken);

        foreach (var run in candidates)
        {
            var actor =
                Actor(run);

            ArtimationScriptValidatedDraftRuntimeState
                draft;

            try
            {
                draft =
                    await new ArtimationScriptTenantService(
                            db,
                            _protector)
                        .PrepareValidatedTestDraftAsync(
                            run.ScriptDefinitionId,
                            run.ScriptConcurrencyTokenAtQueue,
                            run.ValidationSnapshotId,
                            actor,
                            cancellationToken);
            }
            catch (
                Exception exception)
                when (
                    exception is
                        ArtimationConcurrencyException ||
                    exception is
                        ArtimationPolicyException ||
                    exception is
                        ArtimationNotFoundException)
            {
                await FailWithoutSnapshotAsync(
                    db,
                    run,
                    actor,
                    "artimation.script.test.draft_changed",
                    cancellationToken);

                continue;
            }

            ArtimationConnectionVersion
                connectionVersion;

            try
            {
                connectionVersion =
                    await LoadExecutableConnectionAsync(
                        db,
                        run.TargetOrganizationId,
                        run.ConnectionId,
                        run.ConnectionVersionId,
                        cancellationToken);

                if (
                    !string.Equals(
                        connectionVersion.Fingerprint,
                        run.ConnectionFingerprint,
                        StringComparison.Ordinal))
                {
                    throw Conflict(
                        "artimation.script.test_run.connection_stale",
                        "The pinned Script test Connection Version no longer matches its immutable fingerprint.");
                }

                EnsureNetworkOnly(
                    connectionVersion);
            }
            catch (ArtimationScriptTestRunException)
            {
                await FailWithoutSnapshotAsync(
                    db,
                    run,
                    actor,
                    "artimation.script.test.connection_stale",
                    cancellationToken);

                continue;
            }

            var runner =
                await _runnerRegistry
                    .GetEligibleAsync(
                        command.RunnerInstanceId,
                        run.RequestedActorOrganizationId,
                        run.TargetOrganizationId,
                        run.RequestedAccessPath,
                        ArtimationRunnerTypes.Windows,
                        run.CloudEnvironment,
                        now,
                        cancellationToken);

            if (runner is null)
            {
                continue;
            }

            var parameters =
                ArtimationPowerShellActionBindingRules
                    .BindTestParameters(
                        run.ParametersJson,
                        draft.Draft.Parameters);

            var environment =
                await ResolveCredentialAsync(
                    connectionVersion,
                    cancellationToken);

            var attemptId =
                Guid.NewGuid();

            var leaseToken =
                Guid.NewGuid();

            var leaseExpiresAtUtc =
                now.Add(
                    LeaseDuration);

            var capacity =
                await _capacityLeases
                    .TryAcquireAsync(
                        runner.RunnerInstanceId,
                        runner.ConcurrencyToken,
                        run.TargetOrganizationId,
                        run.Id,
                        attemptId,
                        leaseToken,
                        leaseExpiresAtUtc,
                        cancellationToken);

            if (capacity is null)
            {
                continue;
            }

            run.RunnerInstanceId =
                runner.RunnerInstanceId;

            run.TargetMachineId =
                command.TargetMachineId;

            run.AttemptId =
                attemptId;

            run.RunnerApplicationVersion =
                runner.ApplicationVersion;

            run.RunnerBuildSha256 =
                runner.BuildSha256;

            run.LeaseToken =
                leaseToken;

            run.LeaseExpiresAtUtc =
                leaseExpiresAtUtc;

            run.StartedAtUtc =
                now;

            run.State =
                ArtimationScriptTestRunStates.Running;

            run.ConcurrencyToken =
                Guid.NewGuid();

            try
            {
                await new ArtimationScriptTenantService(
                        db,
                        _protector)
                    .AddTestRunAuditAsync(
                        run.ScriptDefinitionId,
                        actor,
                        "artimation.script.test_run_claimed",
                        new
                        {
                            TestRunId =
                                run.Id,
                            run.ExecutionId,
                            run.RunnerInstanceId,
                            run.TargetMachineId,
                            run.AttemptId,
                            run.RunnerApplicationVersion,
                            run.RunnerBuildSha256,
                            run.LeaseExpiresAtUtc
                        },
                        cancellationToken);

                await SaveAsync(
                    db,
                    cancellationToken);
            }
            catch
            {
                await ReleaseCapacityBestEffortAsync(
                    run,
                    "script_test.claim.persistence_failed",
                    cancellationToken);

                throw;
            }

            var bytes =
                Encoding.UTF8.GetBytes(
                    draft.Draft.Content);

            var request =
                new WindowsPowerShellTestExecutionRequest(
                    run.Id,
                    run.ExecutionId,
                    run.RequestedActorOrganizationId,
                    run.TargetOrganizationId,
                    runner.RunnerInstanceId,
                    command.TargetMachineId,
                    run.ConnectionId,
                    run.ConnectionVersionId,
                    run.ConnectionFingerprint,
                    run.ScriptDefinitionId,
                    run.ValidationSnapshotId,
                    run.DraftFingerprint,
                    Convert.ToBase64String(
                        bytes),
                    run.ContentSha256,
                    run.ContractFingerprint,
                    run.RuntimeEngine,
                    parameters.Bindings,
                    draft.Draft.Outputs,
                    draft.Draft.RequiredModules,
                    draft.Draft.RequiredRunnerCapabilities,
                    environment,
                    ArtimationGovernanceRules
                        .DeserializeStringArray(
                            connectionVersion
                                .ApprovedHostsJson),
                    run.TimeoutSeconds);

            return new(
                State(run),
                leaseToken,
                leaseExpiresAtUtc,
                request);
        }

        return null;
    }

    public async Task<ArtimationScriptTestRunState>
        HeartbeatAsync(
            TenantDbContext db,
            HeartbeatArtimationScriptTestRunCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);

        var run =
            await LoadOwnedLeaseAsync(
                db,
                command.TargetOrganizationId,
                command.TestRunId,
                command.RunnerInstanceId,
                command.AttemptId,
                command.LeaseToken,
                cancellationToken);

        EnsureRunToken(
            run,
            command.ExpectedConcurrencyToken);

        if (
            !string.Equals(
                run.State,
                ArtimationScriptTestRunStates.Running,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "artimation.script.test_run.state_invalid",
                "Only a running Script test may renew its runner lease.");
        }

        var now =
            DateTime.UtcNow;

        EnsureLeaseAlive(run, now);
        await EnsureRunnerAuthorityAsync(run, cancellationToken);

        var deadline = run.StartedAtUtc!.Value.AddSeconds(run.TimeoutSeconds);
        var renewedUntil = now.Add(LeaseDuration);
        if (renewedUntil > deadline)
        {
            renewedUntil = deadline;
        }

        var renewed =
            await _capacityLeases
                .RenewAsync(
                    command.RunnerInstanceId,
                    run.TargetOrganizationId,
                    run.Id,
                    command.AttemptId,
                    command.LeaseToken,
                    renewedUntil,
                    cancellationToken);

        if (!renewed)
        {
            throw Conflict(
                "artimation.script.test_run.capacity_lost",
                "The governed Script test no longer owns runner capacity.");
        }

        run.LeaseExpiresAtUtc =
            renewedUntil;

        run.ConcurrencyToken =
            Guid.NewGuid();

        await SaveAsync(
            db,
            cancellationToken);

        return State(run);
    }

    public async Task<ArtimationScriptTestRunState>
        CompleteAsync(
            TenantDbContext db,
            CompleteArtimationScriptTestRunCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);

        var run =
            await LoadOwnedLeaseAsync(
                db,
                command.TargetOrganizationId,
                command.TestRunId,
                command.RunnerInstanceId,
                command.AttemptId,
                command.LeaseToken,
                cancellationToken);

        EnsureRunToken(
            run,
            command.ExpectedConcurrencyToken);

        if (
            !string.Equals(
                run.State,
                ArtimationScriptTestRunStates.Running,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "artimation.script.test_run.state_invalid",
                "Only a running Script test may complete.");
        }

        EnsureLeaseAlive(run, DateTime.UtcNow);

        var actor =
            Actor(run);

        ArtimationScriptValidatedDraftRuntimeState
            draft;

        try
        {
            draft =
                await new ArtimationScriptTenantService(
                        db,
                        _protector)
                    .PrepareValidatedTestDraftAsync(
                        run.ScriptDefinitionId,
                        run.ScriptConcurrencyTokenAtQueue,
                        run.ValidationSnapshotId,
                        actor,
                        cancellationToken);
        }
        catch (
            Exception exception)
            when (
                exception is
                    ArtimationConcurrencyException ||
                exception is
                    ArtimationPolicyException ||
                exception is
                    ArtimationNotFoundException)
        {
            await FailWithoutSnapshotAsync(
                db,
                run,
                actor,
                "artimation.script.test.draft_changed",
                cancellationToken);

            await ReleaseCapacityBestEffortAsync(
                run,
                "script_test.draft_changed",
                cancellationToken);

            return State(run);
        }

        var connectionVersion =
            await LoadExecutableConnectionAsync(
                db,
                run.TargetOrganizationId,
                run.ConnectionId,
                run.ConnectionVersionId,
                cancellationToken);

        if (
            !string.Equals(
                connectionVersion.Fingerprint,
                run.ConnectionFingerprint,
                StringComparison.Ordinal))
        {
            await FailWithoutSnapshotAsync(
                db,
                run,
                actor,
                "artimation.script.test.connection_stale",
                cancellationToken);

            await ReleaseCapacityBestEffortAsync(
                run,
                "script_test.connection_stale",
                cancellationToken);

            return State(run);
        }

        await EnsureRunnerAuthorityAsync(run, cancellationToken);

        if (!await _capacityLeases.HasActiveLeaseAsync(
                command.RunnerInstanceId,
                run.TargetOrganizationId,
                run.Id,
                command.AttemptId,
                command.LeaseToken,
                cancellationToken))
        {
            throw Conflict(
                "artimation.script.test_run.capacity_lost",
                "The governed Script test no longer owns runner capacity.");
        }

        // Recheck after authority I/O; a deadline crossed during preflight
        // must never produce a publishable test snapshot.
        EnsureLeaseAlive(run, DateTime.UtcNow);

        var cancelled =
            run.CancellationRequestedAtUtc
                .HasValue;

        var succeeded =
            command.Succeeded &&
            !cancelled;

        var failureCode =
            succeeded
                ? null
                : (
                    cancelled
                        ? "artimation.script.test.cancelled"
                        : NormalizeFailureCode(
                            command.FailureCode) ??
                          "artimation.script.test.runner_failed"
                );

        var manifest =
            succeeded
                ? (
                    string.IsNullOrWhiteSpace(
                        command.OutputManifestJson)
                        ? throw BadRequest(
                            "artimation.script.test_run.manifest_required",
                            "A successful governed Script test requires its typed output manifest.")
                        : command.OutputManifestJson!
                )
                : """{"outputs":[]}""";

        var now =
            DateTime.UtcNow;

        run.State =
            succeeded
                ? ArtimationScriptTestRunStates.Succeeded
                : (
                    cancelled
                        ? ArtimationScriptTestRunStates.Cancelled
                        : ArtimationScriptTestRunStates.Failed
                );

        run.CompletedAtUtc =
            now;

        run.FailureCode =
            failureCode;

        run.LeaseExpiresAtUtc =
            null;

        run.ConcurrencyToken =
            Guid.NewGuid();

        IDbContextTransaction? transaction =
            null;

        try
        {
            if (db.Database.IsRelational())
            {
                transaction =
                    await db.Database
                        .BeginTransactionAsync(
                            cancellationToken);
            }

            var scriptService =
                new ArtimationScriptTenantService(
                    db,
                    _protector);

            var snapshot =
                await scriptService
                    .RecordTestSnapshotAsync(
                        new RecordArtimationScriptTestSnapshotCommand(
                            run.ScriptDefinitionId,
                            run.ScriptConcurrencyTokenAtQueue,
                            run.ValidationSnapshotId,
                            run.ExecutionId,
                            run.TargetOrganizationId,
                            run.ConnectionId,
                            run.ConnectionVersionId,
                            run.ConnectionFingerprint,
                            run.RunnerInstanceId!.Value,
                            ArtimationRunnerTypes.Windows,
                            run.RunnerApplicationVersion!,
                            run.RunnerBuildSha256!,
                            draft.Draft.RuntimeEngine,
                            succeeded,
                            manifest,
                            failureCode,
                            actor),
                        cancellationToken);

            run.TestSnapshotId =
                snapshot.Id;

            await scriptService
                .AddTestRunAuditAsync(
                    run.ScriptDefinitionId,
                    actor,
                    "artimation.script.test_run_completed",
                    new
                    {
                        TestRunId =
                            run.Id,
                        run.ExecutionId,
                        run.State,
                        run.TestSnapshotId,
                        run.RunnerInstanceId,
                        run.RunnerApplicationVersion,
                        run.RunnerBuildSha256,
                        run.ConnectionFingerprint,
                        snapshot.OutputManifestFingerprint,
                        run.FailureCode
                    },
                    cancellationToken);

            await SaveAsync(
                db,
                cancellationToken);

            if (transaction is not null)
            {
                await transaction
                    .CommitAsync(
                        cancellationToken);
            }
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction
                    .RollbackAsync(
                        cancellationToken);
            }

            throw;
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }

        await ReleaseCapacityBestEffortAsync(
            run,
            "script_test.completed",
            cancellationToken);

        return State(run);
    }

    public async Task<ArtimationScriptTestRunState>
        CancelAsync(
            TenantDbContext db,
            CancelArtimationScriptTestRunCommand command,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(command);

        RequireDirectOwnerActor(
            command.Actor,
            command.TargetOrganizationId);

        var run =
            await db.Set<ArtimationScriptTestRun>()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            command.TestRunId &&
                        value.TargetOrganizationId ==
                            command.TargetOrganizationId &&
                        value.ScriptDefinitionId ==
                            command.ScriptDefinitionId,
                    cancellationToken) ??
            throw NotFound();

        EnsureRunToken(
            run,
            command.ExpectedConcurrencyToken);

        if (
            ArtimationScriptTestRunStates.Terminal
                .Contains(
                    run.State))
        {
            return State(run);
        }

        var now =
            DateTime.UtcNow;

        run.CancellationRequestedAtUtc =
            now;

        if (
            string.Equals(
                run.State,
                ArtimationScriptTestRunStates.Queued,
                StringComparison.Ordinal))
        {
            run.State =
                ArtimationScriptTestRunStates.Cancelled;

            run.CompletedAtUtc =
                now;

            run.FailureCode =
                "artimation.script.test.cancelled";
        }

        run.ConcurrencyToken =
            Guid.NewGuid();

        await new ArtimationScriptTenantService(
                db,
                _protector)
            .AddTestRunAuditAsync(
                run.ScriptDefinitionId,
                command.Actor,
                "artimation.script.test_run_cancel_requested",
                new
                {
                    TestRunId =
                        run.Id,
                    run.ExecutionId,
                    run.State,
                    Running =
                        string.Equals(
                            run.State,
                            ArtimationScriptTestRunStates
                                .Running,
                            StringComparison.Ordinal)
                },
                cancellationToken);

        await SaveAsync(
            db,
            cancellationToken);

        return State(run);
    }

    public async Task<int> RecoverExpiredAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        var now =
            DateTime.UtcNow;

        var active =
            await db.Set<ArtimationScriptTestRun>()
                .Where(
                    value =>
                        value.TargetOrganizationId ==
                            targetOrganizationId &&
                        value.State ==
                            ArtimationScriptTestRunStates
                                .Running)
                .ToArrayAsync(
                    cancellationToken);

        var recovered =
            0;

        foreach (var run in active)
        {
            var timedOut =
                run.StartedAtUtc.HasValue &&
                run.StartedAtUtc.Value
                    .AddSeconds(
                        run.TimeoutSeconds) <=
                    now;

            var leaseLost =
                run.LeaseExpiresAtUtc.HasValue &&
                run.LeaseExpiresAtUtc.Value <=
                    now;

            if (
                !timedOut &&
                !leaseLost)
            {
                continue;
            }

            var actor =
                Actor(run);

            run.State =
                run.CancellationRequestedAtUtc
                    .HasValue
                    ? ArtimationScriptTestRunStates.Cancelled
                    : (
                        timedOut
                            ? ArtimationScriptTestRunStates.TimedOut
                            : ArtimationScriptTestRunStates.Failed
                    );

            run.CompletedAtUtc =
                now;

            run.FailureCode =
                run.CancellationRequestedAtUtc
                    .HasValue
                    ? "artimation.script.test.cancelled"
                    : (
                        timedOut
                            ? "execution.timeout"
                            : "runner.lease_lost"
                    );

            run.LeaseExpiresAtUtc =
                null;

            run.ConcurrencyToken =
                Guid.NewGuid();

            await new ArtimationScriptTenantService(
                    db,
                    _protector)
                .AddTestRunAuditAsync(
                    run.ScriptDefinitionId,
                    actor,
                    "artimation.script.test_run_recovered",
                    new
                    {
                        TestRunId =
                            run.Id,
                        run.ExecutionId,
                        run.State,
                        run.FailureCode
                    },
                    cancellationToken);

            recovered++;
        }

        if (recovered > 0)
        {
            await SaveAsync(
                db,
                cancellationToken);
        }

        foreach (
            var run in
                active.Where(
                    value =>
                        ArtimationScriptTestRunStates
                            .Terminal
                            .Contains(
                                value.State)))
        {
            await ReleaseCapacityBestEffortAsync(
                run,
                "script_test.recovered",
                cancellationToken);
        }

        return recovered;
    }

    private async Task FailWithoutSnapshotAsync(
        TenantDbContext db,
        ArtimationScriptTestRun run,
        ArtimationActorContext actor,
        string failureCode,
        CancellationToken cancellationToken)
    {
        run.State =
            ArtimationScriptTestRunStates.Failed;

        run.CompletedAtUtc =
            DateTime.UtcNow;

        run.FailureCode =
            failureCode;

        run.LeaseExpiresAtUtc =
            null;

        run.ConcurrencyToken =
            Guid.NewGuid();

        await new ArtimationScriptTenantService(
                db,
                _protector)
            .AddTestRunAuditAsync(
                run.ScriptDefinitionId,
                actor,
                "artimation.script.test_run_failed_preflight",
                new
                {
                    TestRunId =
                        run.Id,
                    run.ExecutionId,
                    failureCode
                },
                cancellationToken);

        await SaveAsync(
            db,
            cancellationToken);
    }

    private async Task<
        ArtimationConnectionVersion>
        LoadExecutableConnectionAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid connectionId,
            Guid connectionVersionId,
            CancellationToken cancellationToken)
    {
        var version =
            await db.ArtimationConnectionVersions
                .AsNoTracking()
                .Include(
                    value =>
                        value.Connection)
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            connectionVersionId &&
                        value.ArtimationConnectionId ==
                            connectionId,
                    cancellationToken);

        if (
            version is null ||
            version.Connection is null)
        {
            throw NotFoundConnection();
        }

        if (
            version.Connection
                .TargetOrganizationId !=
                    targetOrganizationId ||
            !string.Equals(
                version.Connection.Status,
                ArtimationConnectionStatuses.Active,
                StringComparison.Ordinal) ||
            version.Connection
                .CurrentPublishedVersionNumber !=
                    version.VersionNumber)
        {
            throw Conflict(
                "artimation.script.test_run.connection_inactive",
                "Only the current active target Connection Version may authorize a governed Script test.");
        }

        if (
            !ArtimationGovernanceRules
                .IsSha256(
                    version.Fingerprint))
        {
            throw Conflict(
                "artimation.script.test_run.connection_invalid",
                "The governed Script test Connection Version fingerprint is invalid.");
        }

        return version;
    }

    private static void EnsureNetworkOnly(
        ArtimationConnectionVersion version)
    {
        var fileRoots =
            ArtimationGovernanceRules
                .DeserializeStringArray(
                    version.ApprovedFileRootsJson);

        var registryRoots =
            ArtimationGovernanceRules
                .DeserializeStringArray(
                    version.ApprovedRegistryRootsJson);

        if (
            fileRoots.Count != 0 ||
            registryRoots.Count != 0)
        {
            throw Conflict(
                "artimation.script.test_run.local_resource_isolation_unavailable",
                "Governed PowerShell Script tests currently permit network/cloud collection only; local file and registry roots require a stronger isolation boundary.");
        }
    }

    private async Task<
        IReadOnlyList<
            WindowsPowerShellEnvironmentVariable>>
        ResolveCredentialAsync(
            ArtimationConnectionVersion version,
            CancellationToken cancellationToken)
    {
        if (
            string.IsNullOrWhiteSpace(
                version.CredentialReference))
        {
            return Array.Empty<
                WindowsPowerShellEnvironmentVariable>();
        }

        string value;

        try
        {
            value =
                await _secretResolver.ResolveAsync(
                    version.CredentialReference,
                    cancellationToken);
        }
        catch (SecretReferenceResolutionException)
        {
            throw ServiceUnavailable(
                "artimation.script.test_run.credential_unavailable",
                "The target Connection credential could not be resolved for governed Script testing.");
        }

        if (string.IsNullOrEmpty(value))
        {
            throw ServiceUnavailable(
                "artimation.script.test_run.credential_unavailable",
                "The target Connection credential could not be resolved for governed Script testing.");
        }

        return new[]
        {
            new WindowsPowerShellEnvironmentVariable(
                "ARTY_SECRET_CREDENTIAL",
                value,
                true)
        };
    }

    private static async Task<ArtimationScriptTestRun>
        LoadOwnedLeaseAsync(
            TenantDbContext db,
            Guid targetOrganizationId,
            Guid testRunId,
            Guid runnerInstanceId,
            Guid attemptId,
            Guid leaseToken,
            CancellationToken cancellationToken)
    {
        var run =
            await db.Set<ArtimationScriptTestRun>()
                .SingleOrDefaultAsync(
                    value =>
                        value.Id ==
                            testRunId &&
                        value.TargetOrganizationId ==
                            targetOrganizationId,
                    cancellationToken) ??
            throw NotFound();

        if (
            run.RunnerInstanceId !=
                runnerInstanceId ||
            run.AttemptId !=
                attemptId ||
            run.LeaseToken !=
                leaseToken)
        {
            throw Conflict(
                "artimation.script.test_run.lease_mismatch",
                "The governed Script test runner lease identity does not match.");
        }

        return run;
    }

    private async Task ReleaseCapacityBestEffortAsync(
        ArtimationScriptTestRun run,
        string reason,
        CancellationToken cancellationToken)
    {
        if (
            !run.RunnerInstanceId.HasValue ||
            !run.AttemptId.HasValue ||
            !run.LeaseToken.HasValue)
        {
            return;
        }

        try
        {
            await _capacityLeases.ReleaseAsync(
                run.RunnerInstanceId.Value,
                run.TargetOrganizationId,
                run.Id,
                run.AttemptId.Value,
                run.LeaseToken.Value,
                reason,
                cancellationToken);
        }
        catch (ArtimationDispatchException)
        {
            /*
             * Terminal tenant state is authoritative.
             * Central capacity expiry reclaims an orphaned lease.
             */
        }
    }

    private static void EnsureLeaseAlive(
        ArtimationScriptTestRun run,
        DateTime now)
    {
        if (!run.LeaseExpiresAtUtc.HasValue || run.LeaseExpiresAtUtc.Value <= now)
        {
            throw Conflict(
                "artimation.script.test_run.lease_expired",
                "The governed Script test runner lease has expired.");
        }

        if (!run.StartedAtUtc.HasValue ||
            run.StartedAtUtc.Value.AddSeconds(run.TimeoutSeconds) <= now)
        {
            throw Conflict(
                "artimation.script.test_run.timeout",
                "The governed Script test execution deadline has elapsed.");
        }
    }

    private async Task EnsureRunnerAuthorityAsync(
        ArtimationScriptTestRun run,
        CancellationToken cancellationToken)
    {
        var runner = await _runnerRegistry.GetEligibleAsync(
            run.RunnerInstanceId!.Value,
            run.RequestedActorOrganizationId,
            run.TargetOrganizationId,
            run.RequestedAccessPath,
            ArtimationRunnerTypes.Windows,
            run.CloudEnvironment,
            DateTime.UtcNow,
            cancellationToken);

        if (runner is null)
        {
            throw Conflict(
                "artimation.script.test_run.runner_ineligible",
                "The runner is no longer eligible for this target Script test.");
        }

        if (!string.Equals(runner.ApplicationVersion, run.RunnerApplicationVersion, StringComparison.Ordinal) ||
            !string.Equals(runner.BuildSha256, run.RunnerBuildSha256, StringComparison.Ordinal))
        {
            throw Conflict(
                "artimation.script.test_run.runner_identity_changed",
                "The runner no longer matches the build that claimed this Script test.");
        }
    }

    private static void EnsureRunToken(
        ArtimationScriptTestRun run,
        Guid expected)
    {
        if (
            expected == Guid.Empty ||
            run.ConcurrencyToken != expected)
        {
            throw Conflict(
                "artimation.script.test_run.concurrency",
                "Governed Script test run state changed before this operation.");
        }
    }

    private static ArtimationActorContext Actor(
        ArtimationScriptTestRun run) =>
        new(
            run.RequestedByUserId,
            run.RequestedActorOrganizationId,
            run.TargetOrganizationId,
            run.RequestedAccessPath,
            run.RequestedDesignation,
            run.RequestedAccessGrantId);

    private static void RequireDirectOwnerActor(
        ArtimationActorContext actor,
        Guid targetOrganizationId)
    {
        try
        {
            ArtimationGovernanceRules
                .ValidateDirectOwnerActor(
                    actor,
                    targetOrganizationId);
        }
        catch (ArtimationValidationException exception)
        {
            throw Forbidden(
                "artimation.script.test_run.forbidden",
                exception.Message);
        }
    }

    private static Guid RequireUser(
        ArtimationActorContext actor)
    {
        if (
            !actor.UserId.HasValue ||
            actor.UserId.Value == Guid.Empty)
        {
            throw Forbidden(
                "artimation.script.test_run.user_required",
                "Governed Script testing requires an authenticated user.");
        }

        return actor.UserId.Value;
    }

    private static string? NormalizeFailureCode(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized =
            value.Trim();

        return normalized[
            ..Math.Min(
                normalized.Length,
                128)];
    }

    private static async Task SaveAsync(
        TenantDbContext db,
        CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();

            throw Conflict(
                "artimation.script.test_run.concurrency",
                "Governed Script test-run state changed concurrently.");
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();

            throw Conflict(
                "artimation.script.test_run.persistence_conflict",
                "Governed Script test-run persistence conflicts with existing immutable state.");
        }
    }

    internal static ArtimationScriptTestRunState State(
        ArtimationScriptTestRun value) =>
        new(
            value.Id,
            value.ScriptDefinitionId,
            value.ValidationSnapshotId,
            value.ExecutionId,
            value.TargetOrganizationId,
            value.ConnectionId,
            value.ConnectionVersionId,
            value.ConnectionFingerprint,
            value.CloudEnvironment,
            value.DraftFingerprint,
            value.ContentSha256,
            value.ContractFingerprint,
            value.RuntimeEngine,
            value.TimeoutSeconds,
            value.State,
            value.RequestedByUserId,
            value.CreatedAtUtc,
            value.RunnerInstanceId,
            value.TargetMachineId,
            value.AttemptId,
            value.RunnerApplicationVersion,
            value.RunnerBuildSha256,
            value.StartedAtUtc,
            value.CancellationRequestedAtUtc
                .HasValue,
            value.CompletedAtUtc,
            value.TestSnapshotId,
            value.FailureCode,
            value.ConcurrencyToken);

    private static ArtimationScriptTestRunException
        BadRequest(
            string code,
            string message) =>
        new(
            StatusCodes.Status400BadRequest,
            code,
            message);

    private static ArtimationScriptTestRunException
        Forbidden(
            string code,
            string message) =>
        new(
            StatusCodes.Status403Forbidden,
            code,
            message);

    private static ArtimationScriptTestRunException
        NotFound() =>
        new(
            StatusCodes.Status404NotFound,
            "artimation.script.test_run.not_found",
            "Governed Script test run was not found.");

    private static ArtimationScriptTestRunException
        NotFoundConnection() =>
        new(
            StatusCodes.Status404NotFound,
            "artimation.script.test_run.connection_not_found",
            "The selected target Connection Version was not found.");

    private static ArtimationScriptTestRunException
        Conflict(
            string code,
            string message) =>
        new(
            StatusCodes.Status409Conflict,
            code,
            message);

    private static ArtimationScriptTestRunException
        ServiceUnavailable(
            string code,
            string message) =>
        new(
            StatusCodes.Status503ServiceUnavailable,
            code,
            message);
}
