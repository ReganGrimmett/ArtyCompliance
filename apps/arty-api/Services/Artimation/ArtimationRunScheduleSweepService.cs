using Arty.Api.Data.Tenant.Artimation;

namespace Arty.Api.Services.Artimation;

// Every database operation below opens and disposes its own canonical scope. No bookkeeping
// transaction, target row lock or caller DbContext crosses into source-first scheduled admission.
internal sealed class ArtimationRunScheduleSweepService(
    IArtimationRunScheduleWorkerDirectory directory,IArtimationConnectionRuntimeTenantScopeFactory tenants,
    ArtimationRunScheduleDispatchService dispatch,IArtimationScheduledOccurrenceExecutor executor,
    ArtimationRunScheduleWorkerOptions options,TimeProvider clock,ArtimationInvocationEvidenceMaterializationService? evidence=null)
{
    internal async Task<ArtimationRunScheduleSweepResult> SweepAsync(CancellationToken cancellationToken)
    {
        options.RequireValid();
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(options.SweepTimeoutSeconds));var token=deadline.Token;
        var highWater=ArtimationRunScheduleWorkerRules.Utc(clock.GetUtcNow().UtcDateTime);
        var targets=0;var schedules=0;var committed=0;var acknowledged=0;var blocked=0;var unavailable=0;var superseded=0;var decisions=0;
        await using var page=await directory.ClaimPageAsync(options,token);
        if(page is null)return new(0,0,0,0,0,0,0,true);
        // Rotating checkpoint resumes after the last attempted Target, including unavailable tenants.
        // Equal shares bound a busy Target before the next Target gets a turn.
        var share=Math.Max(1,options.DecisionsPerSweep/options.TargetsPerSweep);
        foreach(var target in page.Targets)
        {
            if(decisions>=options.DecisionsPerSweep)break;
            token.ThrowIfCancellationRequested();await page.AdvanceAsync(target,null,token);targets++;
            var budget=Math.Min(share,options.DecisionsPerSweep-decisions);
            IReadOnlyList<ArtimationRunScheduleWorkerCandidate> claimed;
            try
            {
                await using var scope=await tenants.OpenAsync(target,token);
                claimed=await dispatch.ClaimDueAsync(scope.Db,target,Math.Min(options.SchedulesPerTarget,budget),token);
            }
            catch(OperationCanceledException)when(token.IsCancellationRequested){throw;}
            catch(Exception)
            {
                unavailable++;await page.RecordFailureAsync(target,"TenantUnavailable",token);continue;
            }
            var queue=new Queue<(ArtimationRunScheduleWorkerCandidate Candidate,int Visited)>(claimed.Select(value=>(value,0)));
            schedules+=claimed.Count;var targetDecisions=0;
            while(queue.Count>0&&targetDecisions<budget&&decisions<options.DecisionsPerSweep)
            {
                var (candidate,visited)=queue.Dequeue();visited++;targetDecisions++;decisions++;
                var processed=await ProcessAsync(candidate,token);
                if(processed.Outcome=="Committed")committed++;
                else if(processed.Outcome=="Acknowledged")acknowledged++;
                else if(processed.Outcome.StartsWith("Blocked",StringComparison.Ordinal))blocked++;
                else if(processed.Outcome=="Superseded")superseded++;
                else unavailable++;
                // Round robin among the already bounded Target page; a heavy catch-up schedule cannot
                // take a second decision before the other claimed schedules take their first.
                if(processed.Acknowledgment?.NextOccurrenceUtc is {} next&&next<=highWater&&
                    processed.Outcome=="Committed"&&visited<candidate.DecisionLimit&&targetDecisions+queue.Count<budget)
                {
                    try
                    {
                        await using var scope=await tenants.OpenAsync(target,token);
                        var continuation=await dispatch.ClaimNextAsync(scope.Db,candidate,token);
                        if(continuation is not null)queue.Enqueue((continuation,visited));
                    }
                    catch(OperationCanceledException)when(token.IsCancellationRequested){throw;}
                    catch(Exception){unavailable++;}
                }
            }
            if(evidence is not null)
            {
                try
                {
                    var bounded = Math.Min(options.SchedulesPerTarget,share);
                    unavailable += await evidence.SweepTargetAsync(target,bounded,options.CandidateTimeoutSeconds,token);
                    unavailable += await evidence.SweepScansTargetAsync(target,bounded,token);
                }
                catch(OperationCanceledException)when(token.IsCancellationRequested){throw;}
                catch(Exception){unavailable++;}
            }
        }
        return new(targets,schedules,committed,acknowledged,blocked,unavailable,superseded,false);
    }
    private async Task<(string Outcome,ArtimationScheduledOccurrenceAcknowledgment? Acknowledgment)> ProcessAsync(
        ArtimationRunScheduleWorkerCandidate candidate,CancellationToken sweepToken)
    {
        using var deadline=CancellationTokenSource.CreateLinkedTokenSource(sweepToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(options.CandidateTimeoutSeconds));
        Exception? failure=null;ArtimationScheduledRunAdmissionResult? admitted=null;
        try
        {
            ArtimationScheduledOccurrenceAcknowledgment? old;
            await using(var scope=await tenants.OpenAsync(candidate.TargetOrganizationId,deadline.Token))
                old=await executor.AcknowledgeAsync(scope.Db,candidate.TargetOrganizationId,candidate,deadline.Token);
            if(old is not null)return await ObserveAsync(candidate,"Acknowledged","None",old,sweepToken);
            await using(var scope=await tenants.OpenAsync(candidate.TargetOrganizationId,deadline.Token))
                admitted=await executor.AdmitAsync(scope.Db,candidate.TargetOrganizationId,candidate,deadline.Token);
        }
        catch(OperationCanceledException)when(sweepToken.IsCancellationRequested){throw;}
        catch(Exception exception){failure=exception;}
        // The provider/database commit may already have succeeded even if its response or scope disposal
        // failed. Fresh full historical reconstruction must precede any denial/backoff observation.
        ArtimationScheduledOccurrenceAcknowledgment? acknowledgment;
        try
        {
            await using var scope=await tenants.OpenAsync(candidate.TargetOrganizationId,sweepToken);
            acknowledgment=await executor.AcknowledgeAsync(scope.Db,candidate.TargetOrganizationId,candidate,sweepToken);
        }
        catch(OperationCanceledException)when(sweepToken.IsCancellationRequested){throw;}
        catch(Exception){return await ObserveAsync(candidate,"UncertainCommit","UncertainCommit",null,sweepToken);}
        if(acknowledgment is not null)
            return await ObserveAsync(candidate,failure is null&&admitted is {WasReplay:false}?"Committed":"Acknowledged","None",acknowledgment,sweepToken);
        if(failure is null)return await ObserveAsync(candidate,"UncertainCommit","UncertainCommit",null,sweepToken);
        var classification=Classify(failure);
        return await ObserveAsync(candidate,classification.Outcome,classification.Code,null,sweepToken);
    }
    private async Task<(string Outcome,ArtimationScheduledOccurrenceAcknowledgment? Acknowledgment)> ObserveAsync(
        ArtimationRunScheduleWorkerCandidate candidate,string outcome,string code,ArtimationScheduledOccurrenceAcknowledgment? acknowledgment,CancellationToken token)
    {
        try
        {
            await using var scope=await tenants.OpenAsync(candidate.TargetOrganizationId,token);
            var recorded=await dispatch.RecordObservationAsync(scope.Db,candidate,outcome,code,acknowledgment,token);
            return(recorded,recorded is "Committed" or "Acknowledged"?acknowledgment:null);
        }
        catch(OperationCanceledException)when(token.IsCancellationRequested){throw;}
        // A lost observation response leaves the exact durable claim/observation for the next sweep.
        // Never enqueue a fresh execution because bookkeeping acknowledgment was unavailable.
        catch(Exception){return("UncertainCommit",null);}
    }
    private static (string Outcome,string Code) Classify(Exception failure)
    {
        var code=failure switch
        {
            ArtimationRunAdmissionException value=>value.Code,
            ArtimationRunScheduleException value=>value.Code,
            ArtimationStoredActorAuthorityException value=>value.Code,
            ArtimationPolicyException value=>value.Code,
            ArtimationConnectionAuthorityUnavailableException value=>value.Code,
            _=>string.Empty
        };
        if(code.Contains("unavailable",StringComparison.Ordinal))return("AuthorityUnavailable","AuthorityUnavailable");
        if(code.Contains("authorizer",StringComparison.Ordinal)||code.Contains("actor",StringComparison.Ordinal)||code.Contains("permission",StringComparison.Ordinal))
            return("BlockedAuthorizer","AuthorizerDenied");
        if(code.Contains("cursor_conflict",StringComparison.Ordinal)||code.Contains("state_conflict",StringComparison.Ordinal)||code.Contains("not_due",StringComparison.Ordinal)||
            code.Contains("not_current",StringComparison.Ordinal)&&code.Contains("schedule",StringComparison.Ordinal))
            return("Superseded","SelectionChanged");
        if(failure is ArtimationPolicyException or ArtimationRunAdmissionException or ArtimationRunScheduleException)return("BlockedPublication","PublicationDenied");
        return("TransientFailure",failure is OperationCanceledException or System.Data.Common.DbException?"PersistenceUnavailable":"InternalFailure");
    }
}