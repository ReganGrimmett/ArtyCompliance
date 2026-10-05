using Arty.Api.Data.Tenant.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Artimation.Workflow;

namespace Arty.Api.Services.Artimation;

public sealed class ArtimationRunnerLeaseOperationService(ArtimationRunnerLeaseOperationAuthority authority,
    ArtimationDispatcherTenantService dispatcher, ArtimationWorkflowExecutionTenantService workflow,
    IArtimationConnectionExecutionAuthority connections, ArtimationInvocationEvidenceMaterializationService? evidence = null)
{
    public async Task<ArtimationDispatchControl> StartAsync(HttpContext request, Guid target, Guid job, Guid attempt,
        ArtimationRunnerLeaseRequest envelope, CancellationToken cancellationToken = default)
    {
        await using var scope = await authority.OpenAsync(request, target, job, attempt, envelope, true, cancellationToken);
        ArtimationDispatchControl result;
        if (scope.Job.State == ArtimationJobStates.Running && scope.Attempt.State == ArtimationAttemptStates.Running)
        {
            await scope.RequireCurrentAsync(true, false, cancellationToken);
            result = new(job, attempt, scope.Job.State, scope.Attempt.State,
                scope.Job.CancellationRequestedAtUtc.HasValue, scope.Attempt.LeaseExpiresAtUtc);
        }
        else result = await dispatcher.StartForWorkloadAsync(scope.Db, scope.Lease,
            token => scope.RequireCurrentAsync(true, false, token), cancellationToken);
        await scope.RequireCurrentAsync(!ArtimationJobStates.IsTerminal(result.JobState), false, cancellationToken);
        return result;
    }

    public async Task<ArtimationDispatchControl> HeartbeatAsync(HttpContext request, Guid target, Guid job, Guid attempt,
        ArtimationRunnerLeaseRequest envelope, CancellationToken cancellationToken = default)
    {
        await using var scope = await authority.OpenAsync(request, target, job, attempt, envelope, true, cancellationToken);
        var result = await dispatcher.HeartbeatForWorkloadAsync(scope.Db, scope.Lease,
            token => scope.RequireCurrentAsync(true, false, token), cancellationToken);
        await scope.RequireCurrentAsync(true, false, cancellationToken);
        return result;
    }

    public async Task<ArtimationWorkflowAdmissionResult> AdmitNextAsync(HttpContext request, Guid target, Guid job, Guid attempt,
        ArtimationRunnerLeaseRequest envelope, CancellationToken cancellationToken = default)
    {
        await using var scope = await authority.OpenAsync(request, target, job, attempt, envelope, true, cancellationToken);
        await scope.RequireCurrentAsync(true, true, cancellationToken);
        var result = await workflow.AdmitNextForWorkloadAsync(scope.Db, target, scope.Lease,
            token => scope.RequireCurrentAsync(true, true, token),
            token => scope.RequireCurrentAsync(true, false, token), cancellationToken);
        if (result.Actions.Count > 0)
        {
            // Native preparation has finished. Every nonempty batch retains exact source/Connection proof
            // through the final joined workload/Actor await; Scripts additionally retain private publication rows.
            await using var connection = await ArtimationRunnerOperationConnectionDeliveryFence.AcquireAsync(scope.Db,
                scope.Job.ExecutionBinding, scope.Lease, connections, cancellationToken);
            var scripts = result.Actions.Select(value => value.Request).Where(value => value.ActionType == "script.powershell").ToArray();
            if (scripts.Length == 0)
            {
                await scope.RequireCurrentAsync(true, true, cancellationToken);
            }
            else
            {
                // Short fences begin only after canonical source selection, decrypt and secret preparation have finished.
                // They retain exact source/Connection and owner publication rows through the final combined Actor/workload await.
                await using var delivery = await workflow.AcquirePreparedScriptDeliveriesAsync(scope.Db, target, scope.Lease, scripts, cancellationToken);
                await scope.RequireCurrentForDeliveryAsync(delivery.OwnerOrganizationId, cancellationToken);
                delivery.RequireReturnTime();
            }
        }
        else await scope.RequireCurrentAsync(result.Decision.State != ArtimationScheduleStates.ReviewRequired, false, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        return result;
    }

    public async Task<ArtimationWorkflowCompletionResult> CompleteInvocationAsync(HttpContext request, Guid target, Guid job,
        Guid attempt, ArtimationRunnerLeaseRequest envelope, ArtimationNativeActionResult result,
        CancellationToken cancellationToken = default)
    {
        await using var scope = await authority.OpenAsync(request, target, job, attempt, envelope, true, cancellationToken);
        var completion = await workflow.CompleteForWorkloadAsync(scope.Db, target, scope.Lease, result,
            token => scope.RequireCurrentAsync(true, result.Succeeded, token),
            token => scope.RequireCurrentAsync(true, false, token), cancellationToken);
        await scope.RequireCurrentAsync(completion.Decision.State != ArtimationScheduleStates.ReviewRequired, false, cancellationToken);
        return completion;
    }

    public async Task<ArtimationJobState> CompleteAsync(HttpContext request, Guid target, Guid job, Guid attempt,
        ArtimationRunnerLeaseRequest envelope, CancellationToken cancellationToken = default)
    {
        ArtimationJobState completion;
        await using (var scope = await authority.OpenAsync(request, target, job, attempt, envelope, false, cancellationToken))
        {
            if (scope.Job.State is not (ArtimationJobStates.Succeeded or ArtimationJobStates.Failed)) await scope.RequireCurrentAsync(true, false, cancellationToken);
            completion = await dispatcher.CompleteWorkflowAsync(scope.Db, scope.Lease, workflow,
                token => scope.RequireCurrentAsync(scope.Job.State is not (ArtimationJobStates.Succeeded or ArtimationJobStates.Failed), false, token), cancellationToken,
                token => scope.RequireCurrentAsync(false, false, token));
            await scope.RequireCurrentAsync(false, false, cancellationToken);
        }
        // Dispose original runner/source fences before fresh consumer authority is opened.
        // A failed association leaves durable successful capture history for the bounded sweep.
        if (completion.State == ArtimationJobStates.Succeeded && evidence is not null)
        {
            try { await evidence.MaterializeAsync(target, job, cancellationToken); }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
            catch (Exception) { /* Completion remains durable; evidence is visibly pending and recoverable. */ }
        }
        return completion;
    }

}
