using System.Text.Json;
using Arty.Api.Data.Tenant.Entities;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Arty.Api.Data.Tenant.Artimation;

/// <summary>
/// Internal scheduler boundary. No public or runner HTTP endpoint is added here.
/// Use a dedicated unit of work; never share a DbContext between parallel branches.
/// All external work must occur AFTER StartAsync has committed an Execute receipt.
/// </summary>
public sealed partial class ArtimationInvocationJournalTenantService
{
    private readonly TimeProvider _clock;
    private readonly ArtimationInvocationJournalLimits _limits;
    private readonly IArtimationConnectionExecutionAuthority _connectionAuthority;

    public ArtimationInvocationJournalTenantService(
        TimeProvider? clock = null,
        ArtimationInvocationJournalLimits? limits = null)
        : this(
            ArtimationConnectionExecutionAuthorityUnavailable.Instance,
            clock,
            limits)
    {
    }

    public ArtimationInvocationJournalTenantService(
        IArtimationConnectionExecutionAuthority connectionAuthority,
        TimeProvider? clock = null,
        ArtimationInvocationJournalLimits? limits = null)
    {
        _connectionAuthority = connectionAuthority ??
            throw new ArgumentNullException(nameof(connectionAuthority));
        _clock = clock ?? TimeProvider.System;
        _limits = (limits ?? new ArtimationInvocationJournalLimits()).Validate();
    }

    public async Task<ArtimationInvocationReceipt> StartAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        ArtimationInvocationLease lease,
        StartArtimationInvocation command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        RequireCleanUnitOfWork(db);

        var authority =
            await LoadAuthorityAsync(
                db,
                targetOrganizationId,
                lease,
                cancellationToken);

        var frame =
            Guard(
                () =>
                    ArtimationInvocationRules.NormalizeFramePath(
                        command.FramePath));

        var action =
            ResolveAction(
                authority.Plan,
                command.NodeId);

        var inputs =
            Guard(
                () =>
                    ArtimationInvocationRules.InputsFromNode(
                        action.Node,
                        action.Descriptor,
                        _limits.MaximumPayloadBytes));

        return await StartResolvedAsync(
            db,
            authority,
            action,
            frame,
            inputs,
            cancellationToken);
    }

    public Task<ArtimationInvocationReceipt> StartScheduledAsync(TenantDbContext db, Guid targetOrganizationId,
        ArtimationInvocationLease lease, ArtimationScheduledAction scheduledAction, string executionContractFingerprint,
        CancellationToken cancellationToken = default) => StartScheduledCoreAsync(db, targetOrganizationId, lease,
            scheduledAction, executionContractFingerprint, null, cancellationToken);

    private async Task<ArtimationInvocationReceipt> StartScheduledCoreAsync(TenantDbContext db, Guid targetOrganizationId,
        ArtimationInvocationLease lease, ArtimationScheduledAction scheduledAction, string executionContractFingerprint,
        Func<CancellationToken, Task>? requireWorkload, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(
            scheduledAction);

        RequireCleanUnitOfWork(db);

        var authority =
            await LoadAuthorityAsync(
                db,
                targetOrganizationId,
                lease,
                cancellationToken);

        var runtime =
            RequireRuntimeContext(
                authority.Job,
                authority.Plan);

        if (
            !string.Equals(
                runtime.Context
                    .ExecutionContractFingerprint,
                executionContractFingerprint,
                StringComparison.Ordinal) ||
            !string.Equals(
                runtime.Context
                    .ExecutionContractFingerprint,
                authority.Job
                    .ExecutionContractFingerprint,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "schedule.mismatch",
                "Scheduled work does not match the pinned execution contract.");
        }

        var frame =
            Guard(
                () =>
                    ArtimationInvocationRules.NormalizeFramePath(
                        scheduledAction.FramePath));

        var action =
            ResolveAction(
                authority.Plan,
                scheduledAction.NodeId);

        if (
            !string.Equals(
                scheduledAction.ActionType,
                action.Descriptor.ActionType,
                StringComparison.Ordinal) ||
            scheduledAction.ActionVersion !=
                action.Descriptor.Version ||
            scheduledAction.TimeoutSeconds < 1 ||
            scheduledAction.TimeoutSeconds >
                action.Descriptor.MaximumTimeoutSeconds ||
            scheduledAction.NotAfterUtc.Kind !=
                DateTimeKind.Utc ||
            scheduledAction.NotAfterUtc <=
                UtcNow)
        {
            throw Conflict(
                "schedule.invalid",
                "Scheduled action metadata is outside the pinned action contract.");
        }

        var inputs =
            Guard(
                () =>
                    ArtimationInvocationRules.CanonicalObject(
                        scheduledAction.InputsJson,
                        runtime.Limits
                            .MaximumPayloadBytes));

        var inputHash =
            ArtimationInvocationRules.Hash(
                inputs);

        if (
            !string.Equals(
                inputHash,
                scheduledAction.InputFingerprint,
                StringComparison.Ordinal))
        {
            throw Conflict(
                "schedule.input_mismatch",
                "Scheduled action inputs do not match their pinned fingerprint.");
        }

        return await StartResolvedAsync(
            db,
            authority,
            action,
            frame,
            inputs,
            cancellationToken, requireWorkload, scheduledAction.NotAfterUtc);
    }

    private async Task<ArtimationInvocationReceipt>
        StartResolvedAsync(
            TenantDbContext db,
            Authority authority,
            ActionContext action,
            string frame,
            string inputs,
            CancellationToken cancellationToken,
            Func<CancellationToken, Task>? requireWorkload = null, DateTime? admittedNotAfterUtc = null)
    {
        await using var connectionAuthority =
            await AcquireConnectionAuthorityAsync(
                db,
                authority.Binding.TargetOrganizationId,
                authority.Binding.ConnectionId,
                authority.Binding.ConnectionVersionId,
                authority.Binding.ConnectionFingerprint,
                cancellationToken);
        await using var mutation = await ArtimationWorkloadMutationFence.AcquireAsync(db, authority.Binding.TargetOrganizationId,
            requireWorkload, connectionAuthority, cancellationToken);

        var inputHash =
            ArtimationInvocationRules.Hash(
                inputs);

        var key =
            ArtimationInvocationRules.InvocationKey(
                authority.Lease.JobId,
                authority.Plan.Fingerprint,
                frame);

        var existing =
            await db.ArtimationActionInvocations
                .SingleOrDefaultAsync(
                    value =>
                        value.JobId ==
                            authority.Lease.JobId &&
                        value.InvocationKey ==
                            key,
                    cancellationToken);

        if (existing is not null)
        {
            await db.Entry(existing)
                .ReloadAsync(
                    cancellationToken);

            if (
                existing.NodeId !=
                    action.Node.Id ||
                existing.FramePath !=
                    frame ||
                existing.PlanFingerprint !=
                    authority.Plan.Fingerprint ||
                existing.InputFingerprint !=
                    inputHash ||
                existing.ActionType !=
                    action.Descriptor.ActionType ||
                existing.ActionVersion !=
                    action.Descriptor.Version)
            {
                throw Conflict(
                    "identity.conflict",
                    "The scheduler frame already identifies different immutable work.");
            }

            if (
                existing.InputsJson is not null &&
                !string.Equals(
                    Guard(
                        () =>
                            ArtimationInvocationRules.CanonicalObject(
                                existing.InputsJson,
                                _limits.MaximumPayloadBytes)),
                    inputs,
                    StringComparison.Ordinal))
            {
                throw Conflict(
                    "identity.conflict",
                    "The scheduler frame already contains different immutable inputs.");
            }

            if (requireWorkload is not null) await requireWorkload(cancellationToken);

            if (
                existing.State ==
                    ArtimationInvocationStates.Running &&
                existing.AttemptId !=
                    authority.Lease.AttemptId)
            {
                existing.State =
                    ArtimationInvocationStates.InDoubt;

                existing.CompletedAtUtc =
                    UtcNow;

                existing.FailureCode =
                    "artimation.invocation.outcome.unknown";

                existing.FailureMessage =
                    "The originating attempt ended without a durable outcome.";

                existing.ConcurrencyToken =
                    Guid.NewGuid();

                AppendEvent(
                    db,
                    existing,
                    authority.Lease.AttemptId,
                    2);

                await CommitAsync(
                    db,
                    authority,
                    token => mutation.CommitAsync(inner => CommitConnectionAuthorityAsync(connectionAuthority, inner), token),
                    cancellationToken);
            }

            var disposition =
                existing.State switch
                {
                    ArtimationInvocationStates.Running =>
                        ArtimationInvocationDispositions.InProgress,

                    ArtimationInvocationStates.InDoubt =>
                        ArtimationInvocationDispositions.InDoubt,

                    ArtimationInvocationStates.Succeeded or
                    ArtimationInvocationStates.Failed =>
                        ArtimationInvocationDispositions.Replay,

                    _ =>
                        throw Conflict(
                            "state.invalid",
                            "Persisted invocation state is invalid.")
                };

            if (!connectionAuthority.IsCommitted)
                await mutation.CommitAsync(token => CommitConnectionAuthorityAsync(connectionAuthority, token), cancellationToken);

            return Receipt(
                existing,
                existing.InputsJson ??
                    inputs,
                disposition);
        }

        var count =
            await db.ArtimationActionInvocations
                .CountAsync(
                    value =>
                        value.JobId ==
                            authority.Lease.JobId,
                    cancellationToken);

        if (
            count >=
                _limits.MaximumInvocationsPerJob)
        {
            throw Conflict(
                "budget.exhausted",
                "The operational invocation ceiling has been reached.");
        }

        if (requireWorkload is not null) await requireWorkload(cancellationToken);

        var invocation =
            new ArtimationActionInvocation
            {
                JobId =
                    authority.Lease.JobId,

                AttemptId =
                    authority.Lease.AttemptId,

                InvocationKey =
                    key,

                FramePath =
                    frame,

                NodeId =
                    action.Node.Id,

                ActionType =
                    action.Descriptor.ActionType,

                ActionVersion =
                    action.Descriptor.Version,

                PlanFingerprint =
                    authority.Plan.Fingerprint,

                InputFingerprint =
                    inputHash,

                InputsJson =
                    inputs,

                State =
                    ArtimationInvocationStates.Running,

                StartedAtUtc =
                    UtcNow,
                AdmittedNotAfterUtc = admittedNotAfterUtc.HasValue ? new DateTime(admittedNotAfterUtc.Value.Ticks - admittedNotAfterUtc.Value.Ticks % 10, DateTimeKind.Utc) : null,

                ConcurrencyToken =
                    Guid.NewGuid()
            };

        db.ArtimationActionInvocations.Add(
            invocation);

        AppendEvent(
            db,
            invocation,
            authority.Lease.AttemptId,
            1);

        await CommitAsync(
            db,
            authority,
            token => mutation.CommitAsync(inner => CommitConnectionAuthorityAsync(connectionAuthority, inner), token),
            cancellationToken);

        return Receipt(
            invocation,
            inputs,
            ArtimationInvocationDispositions.Execute);
    }

    public Task<ArtimationInvocationReceipt> CompleteAsync(TenantDbContext db, Guid targetOrganizationId,
        ArtimationInvocationLease lease, CompleteArtimationInvocation command, CancellationToken cancellationToken = default) =>
        CompleteCoreAsync(db, targetOrganizationId, lease, command, null, cancellationToken);

    private async Task<ArtimationInvocationReceipt> CompleteCoreAsync(TenantDbContext db, Guid targetOrganizationId,
        ArtimationInvocationLease lease, CompleteArtimationInvocation command,
        Func<CancellationToken, Task>? requireWorkload, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        RequireCleanUnitOfWork(db);
        var authority = await LoadAuthorityAsync(
            db, targetOrganizationId, lease, cancellationToken,
            requireLiveAdmission: command.Succeeded);

        var invocation = await db.ArtimationActionInvocations.SingleOrDefaultAsync(
            value => value.Id == command.InvocationId && value.JobId == lease.JobId, cancellationToken);
        if (invocation is null)
            throw NotFound();

        await db.Entry(invocation).ReloadAsync(cancellationToken);
        if (invocation.AttemptId != lease.AttemptId ||
            invocation.PlanFingerprint != authority.Plan.Fingerprint)
            throw Conflict("attempt.mismatch", "Only the originating active attempt may complete this invocation.");

        var action =
            ResolveAction(
                authority.Plan,
                invocation.NodeId);

        var inputs =
            invocation.InputsJson is not null
                ? Guard(
                    () =>
                        ArtimationInvocationRules.CanonicalObject(
                            invocation.InputsJson,
                            _limits.MaximumPayloadBytes))
                : Guard(
                    () =>
                        ArtimationInvocationRules.InputsFromNode(
                            action.Node,
                            action.Descriptor,
                            _limits.MaximumPayloadBytes));

        if (invocation.InputFingerprint != ArtimationInvocationRules.Hash(inputs) ||
            invocation.ActionType != action.Descriptor.ActionType ||
            invocation.ActionVersion != action.Descriptor.Version)
            throw Conflict("identity.conflict", "Invocation identity no longer matches its pinned plan.");

        var outputs = Guard(() => ArtimationInvocationRules.CanonicalObject(
            command.OutputsJson, _limits.MaximumPayloadBytes));
        string? failureCode = null;
        string? failureMessage = null;

        if (command.Succeeded)
        {
            if (command.FailureCode is not null || command.FailureMessage is not null)
                throw BadRequest("outcome.invalid", "A successful outcome cannot contain failure fields.");

            ValidateOutputs(action.Descriptor, outputs);
        }
        else
        {
            if (outputs != "{}")
                throw BadRequest("outcome.invalid", "A failed invocation cannot publish successful outputs.");

            failureCode = Guard(() => ArtimationInvocationRules.NormalizeFailureCode(command.FailureCode));
            failureMessage = ArtimationInvocationRules.NormalizeFailureMessage(command.FailureMessage);
        }

        var outcomeHash = ArtimationInvocationRules.OutcomeFingerprint(
            command.Succeeded, outputs, failureCode, failureMessage);

        // A retry of an acknowledged result is a read, not another mutation.
        // Its old concurrency token is accepted only for this exact outcome.
        if (ArtimationInvocationStates.IsTerminal(invocation.State))
        {
            if (invocation.State == ArtimationInvocationStates.InDoubt ||
                invocation.OutcomeFingerprint != outcomeHash)
                throw Conflict("outcome.conflict", "An immutable invocation outcome already exists.");

            if (requireWorkload is not null) await requireWorkload(cancellationToken);
            return Receipt(invocation, inputs, ArtimationInvocationDispositions.Replay);
        }

        if (command.ExpectedConcurrencyToken == Guid.Empty ||
            command.ExpectedConcurrencyToken != invocation.ConcurrencyToken)
            throw Conflict("concurrency", "The invocation changed before completion.");

        async Task<ArtimationInvocationReceipt> PersistOutcomeAsync(
            Func<CancellationToken, Task> commitAuthority, ArtimationConnectionAuthorityLease? source = null)
        {
            await using var mutation = await ArtimationWorkloadMutationFence.AcquireAsync(db, targetOrganizationId,
                requireWorkload, source, cancellationToken);
            // Late workload policy check is inside source fencing and precedes every outcome/history mutation.
            if (command.Succeeded) await RequireStagedOutputsAsync(db, authority, invocation, outputs, cancellationToken);
            if (requireWorkload is not null) await requireWorkload(cancellationToken);
            invocation.State = command.Succeeded
                ? ArtimationInvocationStates.Succeeded : ArtimationInvocationStates.Failed;
            invocation.OutputsJson = outputs;
            invocation.OutcomeFingerprint = outcomeHash;
            invocation.FailureCode = failureCode;
            invocation.FailureMessage = failureMessage;
            invocation.CompletedAtUtc = UtcNow;
            invocation.ConcurrencyToken = Guid.NewGuid();
            AppendEvent(db, invocation, lease.AttemptId, 2);
            await CommitAsync(db, authority, token => mutation.CommitAsync(commitAuthority, token), cancellationToken);
            return Receipt(invocation, inputs, ArtimationInvocationDispositions.Replay);
        }

        // Failure settlement does not admit external work and must remain
        // available after the central source is revoked.
        if (!command.Succeeded)
            return await PersistOutcomeAsync(static _ => Task.CompletedTask);

        await using var connectionAuthority =
            await AcquireConnectionAuthorityAsync(
                db,
                targetOrganizationId,
                authority.Binding.ConnectionId,
                authority.Binding.ConnectionVersionId,
                authority.Binding.ConnectionFingerprint,
                cancellationToken);
        return await PersistOutcomeAsync(
            async token => await CommitConnectionAuthorityAsync(connectionAuthority, token), connectionAuthority);
    }

    private Task<ArtimationConnectionAuthorityLease> AcquireConnectionAuthorityAsync(
        TenantDbContext db, Guid targetOrganizationId, Guid connectionId, Guid connectionVersionId,
        string expectedFingerprint, CancellationToken cancellationToken) =>
        MapConnectionAuthorityAsync(() => _connectionAuthority.AcquireAsync(db, targetOrganizationId,
            connectionId, connectionVersionId, expectedFingerprint, cancellationToken));

    private Task<ArtimationConnectionRuntimeState> RequireConnectionAuthorityAsync(
        TenantDbContext db, Guid targetOrganizationId, Guid connectionId, Guid connectionVersionId,
        string expectedFingerprint, CancellationToken cancellationToken) =>
        MapConnectionAuthorityAsync(() => _connectionAuthority.RequireAsync(db, targetOrganizationId,
            connectionId, connectionVersionId, expectedFingerprint, cancellationToken));

    private static Task CommitConnectionAuthorityAsync(
        ArtimationConnectionAuthorityLease lease, CancellationToken cancellationToken) =>
        MapConnectionAuthorityAsync(async () =>
        {
            await lease.CommitAsync(cancellationToken);
            return true;
        });

    private static async Task<T> MapConnectionAuthorityAsync<T>(Func<Task<T>> operation)
    {
        try { return await operation(); }
        catch (ArtimationConnectionAuthorityUnavailableException)
        {
            throw new ArtimationJobTenantException(StatusCodes.Status503ServiceUnavailable,
                "artimation.invocation.connection.source_unavailable",
                "Approved Connection source authority is temporarily unavailable.");
        }
        catch (Exception exception) when (exception is ArtimationNotFoundException or ArtimationPolicyException)
        {
            throw Conflict("connection.source_denied",
                "Approved Connection source authority is no longer current for this execution.");
        }
    }
    private async Task<Authority> LoadAuthorityAsync(
        TenantDbContext db,
        Guid targetOrganizationId,
        ArtimationInvocationLease lease,
        CancellationToken cancellationToken,
        bool requireLiveAdmission = true)
    {
        ArgumentNullException.ThrowIfNull(lease);
        if (targetOrganizationId == Guid.Empty || lease.JobId == Guid.Empty ||
            lease.AttemptId == Guid.Empty || lease.RunnerInstanceId == Guid.Empty ||
            lease.LeaseToken == Guid.Empty)
            throw new ArtimationJobTenantException(StatusCodes.Status403Forbidden,
                "artimation.invocation.lease.required", "Current target and runner attempt authority is required.");

        var job = await db.ArtimationJobs.SingleOrDefaultAsync(
            value => value.Id == lease.JobId && value.TargetOrganizationId == targetOrganizationId,
            cancellationToken);
        if (job is null)
            throw NotFound();
        await db.Entry(job).ReloadAsync(cancellationToken);

        var attempt = await db.ArtimationJobAttempts.SingleOrDefaultAsync(
            value => value.Id == lease.AttemptId && value.JobId == lease.JobId, cancellationToken);
        if (attempt is null)
            throw Conflict("lease.invalid", "The runner attempt does not hold execution authority.");
        await db.Entry(attempt).ReloadAsync(cancellationToken);

        var binding = await db.ArtimationExecutionBindings.AsNoTracking().SingleOrDefaultAsync(
            value => value.Id == job.ExecutionBindingId, cancellationToken);
        if (binding is null || job.TargetOrganizationId != targetOrganizationId ||
            binding.TargetOrganizationId != targetOrganizationId ||
            binding.ExecutionId != job.ExecutionId || binding.CorrelationId != job.CorrelationId ||
            binding.AssessmentId != job.AssessmentId ||
            binding.BindingFingerprint != job.BindingFingerprint ||
            binding.ExecutablePlanFingerprint != job.ExecutablePlanFingerprint ||
            binding.ExecutablePlanSchemaVersion != job.ExecutablePlanSchemaVersion ||
            binding.WorkflowCompatibilityMode != job.WorkflowCompatibilityMode ||
            binding.RunnerType != job.RunnerType || binding.CloudEnvironment != job.CloudEnvironment)
            throw Conflict("binding.invalid", "The target job does not match its immutable execution binding.");

        if (!ArtimationRunnerTypes.All.Contains(binding.RunnerType))
            throw Conflict("runner.invalid", "The bound runner type is unsupported.");

        AssertActive(job, attempt, lease);

        var connection = await db.ArtimationConnections.SingleOrDefaultAsync(
            value => value.Id == binding.ConnectionId, cancellationToken);
        if (connection is null)
            throw Conflict("connection.invalid", "The bound target connection is unavailable.");
        await db.Entry(connection).ReloadAsync(cancellationToken);

        var version = await db.ArtimationConnectionVersions.AsNoTracking().SingleOrDefaultAsync(
            value => value.Id == binding.ConnectionVersionId &&
                value.ArtimationConnectionId == binding.ConnectionId, cancellationToken);
        if (version is null || connection.TargetOrganizationId != targetOrganizationId ||
            connection.Status != ArtimationConnectionStatuses.Active ||
            connection.CurrentPublishedVersionNumber != version.VersionNumber ||
            connection.ServiceType != binding.ServiceType ||
            version.CloudEnvironment != binding.CloudEnvironment ||
            version.Fingerprint != binding.ConnectionFingerprint)
            throw Conflict("connection.invalid", "The bound target connection is no longer current and active.");

        if (requireLiveAdmission)
            await RequireConnectionAuthorityAsync(
                db,
                targetOrganizationId,
                binding.ConnectionId,
                binding.ConnectionVersionId,
                binding.ConnectionFingerprint,
                cancellationToken);

        if (!job.ExecutablePlanSchemaVersion.HasValue ||
            string.IsNullOrWhiteSpace(job.ExecutablePlanJson) ||
            string.IsNullOrWhiteSpace(job.ExecutablePlanFingerprint))
            throw Conflict("plan.required", "A pinned compiled plan is required.");

        ArtimationExecutablePlan plan;
        try
        {
            plan = ArtimationWorkflowCompiler.ValidateCompiledPlan(
                job.ExecutablePlanJson, job.ExecutablePlanFingerprint, binding.RunnerType, binding.ServiceType);
        }
        catch (ArtimationValidationException)
        {
            throw Conflict("plan.invalid", "Pinned plan integrity validation failed.");
        }

        if (plan.CompatibilityMode != ArtimationWorkflowCompatibilityModes.TypedGraph ||
            plan.PlanSchemaVersion != job.ExecutablePlanSchemaVersion ||
            plan.CompatibilityMode != job.WorkflowCompatibilityMode)
            throw Conflict("plan.unsupported", "The invocation journal accepts typed graph plans only.");

        foreach (var entry in new Microsoft.EntityFrameworkCore.ChangeTracking.PropertyEntry[]
        {
            db.Entry(job).Property("ConcurrencyToken"),
            db.Entry(attempt).Property("ConcurrencyToken"),
            db.Entry(connection).Property("ConcurrencyToken")
        })
        {
            if (!entry.Metadata.IsConcurrencyToken)
                throw new InvalidOperationException("Invocation fencing requires canonical concurrency tokens.");
        }

        return new Authority(job, attempt, connection, binding, lease, plan);
    }

    private static ActionContext ResolveAction(ArtimationExecutablePlan plan, string nodeId)
    {
        var node = plan.Nodes.SingleOrDefault(value =>
            string.Equals(value.Id, nodeId, StringComparison.Ordinal));
        if (node is null || node.Type != ArtimationWorkflowNodeTypes.Action)
            throw BadRequest("node.invalid", "An executable action node in the pinned plan is required.");

        try
        {
            using var document = JsonDocument.Parse(node.ConfigurationJson);
            var configuration = document.RootElement;
            if (configuration.GetProperty("id").GetString() != node.Id ||
                configuration.GetProperty("type").GetString() != node.Type)
                throw Conflict("plan.invalid", "Compiled action metadata is inconsistent.");

            // This validates literal inputs against the captured versioned catalog.
            // Typed variable binding will be supplied by the server-owned scheduler.
            ArtimationWorkflowSemanticValidator.ValidateAuthoredRecipe(
                ArtimationWorkflowSchemaVersions.Graph,
                JsonSerializer.Serialize(new { nodes = new[] { configuration } }),
                plan.RunnerType, plan.ServiceType);

            var actionType = configuration.GetProperty("actionType").GetString();
            var version = configuration.GetProperty("actionVersion").GetInt32();
            if (!ArtimationWorkflowActionCatalog.TryGet(actionType, version, out var descriptor) ||
                descriptor is null)
                throw BadRequest("action.invalid", "The pinned action version is unavailable.");

            if (descriptor.Outputs.Any(output => output.ValueType is ArtimationWorkflowActionValueTypes.File or
                    ArtimationWorkflowActionValueTypes.Screenshot or ArtimationWorkflowActionValueTypes.Table) &&
                actionType is not ("browser.screenshot" or "browser.download" or "browser.extract-table"))
                throw Conflict("output_staging.required", "This action requires a supported target-storage output-manifest integration.");
            return new ActionContext(node, descriptor);
        }
        catch (ArtimationValidationException exception)
        {
            throw new ArtimationJobTenantException(StatusCodes.Status400BadRequest, exception.Code, exception.Message);
        }
        catch (Exception exception) when (exception is JsonException or
            InvalidOperationException or KeyNotFoundException or FormatException)
        {
            throw Conflict("plan.invalid", "Compiled action metadata is malformed.");
        }
    }

    private static (
        ArtimationPinnedRuntimeContext Context,
        ArtimationSchedulingLimits Limits,
        ArtimationSchedulingModel Model)
        RequireRuntimeContext(
            ArtimationJob job,
            ArtimationExecutablePlan plan)
    {
        try
        {
            return ArtimationRuntimeContextRules
                .Restore(
                    plan,
                    job.SchedulingContractVersion,
                    job.SchedulingLimitsJson,
                    job.InitialVariablesJson,
                    job.ExecutionContractFingerprint,
                    job.RuntimeContextFingerprint);
        }
        catch (ArtimationValidationException exception)
        {
            throw Conflict(
                "runtime_context.invalid",
                exception.Message);
        }
    }

    private static void ValidateOutputs(ArtimationWorkflowActionDescriptor descriptor, string outputsJson)
    {
        using var document = JsonDocument.Parse(outputsJson);
        var root = document.RootElement;
        foreach (var property in root.EnumerateObject())
        {
            if (!descriptor.Outputs.Any(output => output.Name == property.Name))
                throw BadRequest("output.unknown", "An outcome contains an undeclared output.");
        }

        foreach (var output in descriptor.Outputs)
        {
            if (!root.TryGetProperty(output.Name, out var value) || value.ValueKind == JsonValueKind.Null)
            {
                if (output.Required)
                    throw BadRequest("output.required", "An outcome is missing a required output.");
                continue;
            }

            var valid = output.ValueType switch
            {
                ArtimationWorkflowActionValueTypes.String => value.ValueKind == JsonValueKind.String,
                ArtimationWorkflowActionValueTypes.Boolean =>
                    value.ValueKind is JsonValueKind.True or JsonValueKind.False,
                ArtimationWorkflowActionValueTypes.Integer =>
                    value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out _),
                ArtimationWorkflowActionValueTypes.Json => true,
                // Shape alone grants no evidence authority. The owned success commit
                // requires exact original private-coordinator quarantine receipts.
                ArtimationWorkflowActionValueTypes.File or ArtimationWorkflowActionValueTypes.Screenshot or
                    ArtimationWorkflowActionValueTypes.Table => value.ValueKind == JsonValueKind.Object,
                _ => false
            };

            if (!valid)
                throw BadRequest("output.type", "The output type is unsupported or does not match its pinned schema.");
        }
    }

    private void AssertActive(
        ArtimationJob job, ArtimationJobAttempt attempt, ArtimationInvocationLease lease)
    {
        var now = UtcNow;
        if (job.State != ArtimationJobStates.Running || job.CancellationRequestedAtUtc.HasValue ||
            attempt.State != ArtimationAttemptStates.Running ||
            attempt.RunnerInstanceId != lease.RunnerInstanceId ||
            attempt.LeaseToken != lease.LeaseToken ||
            attempt.AttemptNumber != job.AttemptCount ||
            attempt.LeaseExpiresAtUtc <= now || !attempt.StartedAtUtc.HasValue ||
            attempt.StartedAtUtc.Value.AddSeconds(job.TimeoutSeconds) <= now)
            throw Conflict("lease.invalid", "The runner attempt no longer holds active execution authority.");
    }

    private async Task CommitAsync(
        TenantDbContext db,
        Authority authority,
        Func<CancellationToken, Task> commitAuthority,
        CancellationToken cancellationToken)
    {
        try
        {
            AssertActive(authority.Job, authority.Attempt, authority.Lease);
            // Job serialization prevents races in the per-job invocation ceiling.
            // Attempt and connection fences serialize against recovery/revocation.
            authority.Job.ConcurrencyToken = Guid.NewGuid();
            authority.Attempt.ConcurrencyToken = Guid.NewGuid();
            authority.Connection.ConcurrencyToken = Guid.NewGuid();
            await db.SaveChangesAsync(cancellationToken);
            await commitAuthority(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            throw Conflict("concurrency", "Invocation authority or progress changed concurrently. Re-read before retrying.");
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            throw Conflict("persistence.conflict", "The invocation conflicts with an existing durable record.");
        }
        catch
        {
            // The service requires a clean unit of work on entry, so these are
            // exclusively this operation's uncommitted changes.
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private void AppendEvent(
        TenantDbContext db, ArtimationActionInvocation invocation, Guid attemptId, int sequence)
    {
        db.ArtimationInvocationEvents.Add(new ArtimationInvocationEvent
        {
            InvocationId = invocation.Id,
            AttemptId = attemptId,
            SequenceNumber = sequence,
            State = invocation.State,
            OutcomeFingerprint = invocation.OutcomeFingerprint,
            OccurredAtUtc = UtcNow
        });
    }

    private static void RequireCleanUnitOfWork(TenantDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        if (db.ChangeTracker.HasChanges())
            throw new InvalidOperationException("Invocation operations require a clean dedicated unit of work.");

        if (System.Transactions.Transaction.Current is not null ||
            db.Database.CurrentTransaction is not null ||
            db.Database.AutoTransactionBehavior == AutoTransactionBehavior.Never)
            throw new InvalidOperationException(
                "Invocation receipts require their own committed SaveChanges transaction.");
    }

    private static T Guard<T>(Func<T> operation)
    {
        try { return operation(); }
        catch (ArtimationValidationException exception)
        {
            throw new ArtimationJobTenantException(StatusCodes.Status400BadRequest, exception.Code, exception.Message);
        }
    }

    private static ArtimationInvocationReceipt Receipt(
        ArtimationActionInvocation value, string inputs, string disposition) =>
        new(value.Id, disposition, value.State, value.NodeId, value.FramePath, value.ActionType,
            value.ActionVersion, inputs, value.InputFingerprint, value.OutputsJson,
            value.OutcomeFingerprint, value.FailureCode, value.FailureMessage, value.ConcurrencyToken);

    private DateTime UtcNow => _clock.GetUtcNow().UtcDateTime;

    private static ArtimationJobTenantException BadRequest(string suffix, string message) =>
        new(StatusCodes.Status400BadRequest, "artimation.invocation." + suffix, message);

    private static ArtimationJobTenantException Conflict(string suffix, string message) =>
        new(StatusCodes.Status409Conflict, "artimation.invocation." + suffix, message);

    private static ArtimationJobTenantException NotFound() =>
        new(StatusCodes.Status404NotFound, "artimation.invocation.not_found",
            "The invocation was not found in the active target context.");

    private sealed record Authority(
        ArtimationJob Job,
        ArtimationJobAttempt Attempt,
        ArtimationConnection Connection,
        ArtimationExecutionBinding Binding,
        ArtimationInvocationLease Lease,
        ArtimationExecutablePlan Plan);

    private sealed record ActionContext(
        ArtimationExecutableNode Node,
        ArtimationWorkflowActionDescriptor Descriptor);
}
