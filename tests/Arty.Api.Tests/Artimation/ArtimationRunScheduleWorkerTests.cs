using System.Transactions;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation.Scheduling;
using Microsoft.EntityFrameworkCore;
using P=Arty.Application.Security.ArtyPermissions.Artimation;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationRunScheduleWorkerTests
{
    [Fact]
    public async Task SweepUsesRealSealedAdmissionAndDisposesEachBookkeepingScopeBeforeAdmission()
    {
        await using var f=await ArtimationScheduledAdmissionFixture.CreateAsync(delegated:true,provider:true);
        var scopes=new Scopes(f);var directory=new Directory(f.Source.Target);var executor=new Executor(f.Service);
        var result=await Sweep(f,scopes,directory,executor).SweepAsync(default);
        Assert.Equal(1,result.TargetsVisited);Assert.Equal(1,result.SchedulesVisited);Assert.Equal(1,result.DecisionsCommitted);
        Assert.Equal(0,result.Unavailable);Assert.Equal(1,executor.Admissions);Assert.Equal(0,scopes.Active);Assert.True(directory.Released);
        Assert.Equal(new[]{f.Source.Target},directory.Advanced);await f.AssertCountsAsync(1,1);
        await using var db=f.Source.Open();var receipt=await db.ArtimationRunAdmissions.SingleAsync();var binding=await db.ArtimationExecutionBindings.SingleAsync();
        Assert.NotEqual(receipt.ActorOrganizationId,receipt.TargetOrganizationId);Assert.Equal(f.Creator.Current.AccessGrantId,receipt.AccessGrantId);
        Assert.Equal("Scheduled",receipt.OperationKind);Assert.Equal(ArtimationExecutionBindingFingerprint.Compute(binding),binding.BindingFingerprint);
        var state=await db.Set<ArtimationRunScheduleDispatchState>().SingleAsync();Assert.Equal("Committed",state.Outcome);Assert.Null(state.ClaimId);Assert.Null(state.NextAttemptAtUtc);
        var events=await db.Set<ArtimationRunScheduleEvaluationEvent>().OrderBy(value=>value.ObservedAtUtc).ThenBy(value=>value.Outcome).ToArrayAsync();
        Assert.Equal(2,events.Length);Assert.All(events,value=>{Assert.Equal("SystemScheduler",value.Origin);Assert.Equal(ArtimationRunScheduleWorkerRules.Seal(value),value.Fingerprint);});
        Assert.Single(events,value=>value.OccurrenceId.HasValue);
        var again=await Sweep(f,scopes,new Directory(f.Source.Target),executor).SweepAsync(default);
        Assert.Equal(0,again.SchedulesVisited);Assert.Equal(1,executor.Admissions);await f.AssertCountsAsync(1,1);
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LostCommitResponseAcknowledgesOriginalRunEvenAfterCreatorRevocation(bool revoke)
    {
        await using var f=await ArtimationScheduledAdmissionFixture.CreateAsync(delegated:true);
        var executor=new Executor(f.Service){AfterCommit=async()=>{if(revoke)await f.Creator.MutateAsync("grant-revoked");throw new IOException("Synthetic lost commit acknowledgment");}};
        var result=await Sweep(f,new Scopes(f),new Directory(f.Source.Target),executor).SweepAsync(default);
        Assert.Equal(1,result.Acknowledged);Assert.Equal(0,result.DecisionsCommitted);Assert.Equal(1,executor.Admissions);await f.AssertCountsAsync(1,1);
        await using var db=f.Source.Open();var state=await db.Set<ArtimationRunScheduleDispatchState>().SingleAsync();Assert.Equal("Acknowledged",state.Outcome);
        Assert.Equal((await db.ArtimationRunScheduleOccurrences.SingleAsync()).Id,(await db.Set<ArtimationRunScheduleEvaluationEvent>().SingleAsync(value=>value.Outcome=="Acknowledged")).OccurrenceId);
    }
    [Theory]
    [InlineData("user")]
    [InlineData("membership")]
    [InlineData("role-remap")]
    [InlineData("grant-revoked")]
    public async Task FreshStoredCreatorDenialRecordsBoundedBackoffWithoutConsumingDue(string mutation)
    {
        await using var f=await ArtimationScheduledAdmissionFixture.CreateAsync(delegated:true);await f.Creator.MutateAsync(mutation);
        var executor=new Executor(f.Service);var result=await Sweep(f,new Scopes(f),new Directory(f.Source.Target),executor).SweepAsync(default);
        Assert.Equal(1,result.Blocked);await f.AssertCountsAsync(0,0);
        await using var db=f.Source.Open();var state=await db.Set<ArtimationRunScheduleDispatchState>().SingleAsync();var root=await db.ArtimationRunSchedules.SingleAsync();
        Assert.Equal("BlockedAuthorizer",state.Outcome);Assert.Equal("AuthorizerDenied",state.Code);Assert.Equal(1,state.ConsecutiveFailures);
        Assert.Equal(f.Clock.Now.UtcDateTime.AddMinutes(5),state.NextAttemptAtUtc);Assert.Equal(f.Command.ScheduledForUtc,state.EvaluationFromUtc);
        Assert.Equal(f.Schedule.ConcurrencyToken,root.ConcurrencyToken);Assert.Equal(f.Command.ScheduledForUtc,root.NextOccurrenceUtc);
        var repeated=await Sweep(f,new Scopes(f),new Directory(f.Source.Target),executor).SweepAsync(default);
        Assert.Equal(0,repeated.SchedulesVisited);Assert.Equal(1,executor.Admissions);Assert.Equal(2,await db.Set<ArtimationRunScheduleEvaluationEvent>().CountAsync());
    }
    [Fact]
    public async Task RemovingCurrentCollectPermissionCannotBeReplacedWithSavedSchedulePermissions()
    {
        await using var f=await ArtimationScheduledAdmissionFixture.CreateAsync();await f.Creator.RemovePermissionAsync(P.Collection.Collect);
        var result=await Sweep(f,new Scopes(f),new Directory(f.Source.Target),new Executor(f.Service)).SweepAsync(default);
        Assert.Equal(1,result.Blocked);await f.AssertCountsAsync(0,0);
    }
    [Fact]
    public async Task ChangedSourceApprovalRemainsBlockedPublicationAndDoesNotMoveOccurrenceCursor()
    {
        await using var f=await ArtimationScheduledAdmissionFixture.CreateAsync();
        await using(var central=f.Source.OpenControl()){(await central.ApplicationUserSyncSources.SingleAsync(value=>value.Id==f.Source.SourceId)).ConcurrencyToken=Guid.NewGuid();await central.SaveChangesAsync();}
        var result=await Sweep(f,new Scopes(f),new Directory(f.Source.Target),new Executor(f.Service)).SweepAsync(default);
        Assert.Equal(1,result.Blocked);await f.AssertCountsAsync(0,0);
        await using var db=f.Source.Open();Assert.Equal(f.Schedule.ConcurrencyToken,(await db.ArtimationRunSchedules.SingleAsync()).ConcurrencyToken);
        Assert.Equal("BlockedPublication",(await db.Set<ArtimationRunScheduleDispatchState>().SingleAsync()).Outcome);
    }
    [Fact]
    public async Task MissingStoredAuthorityRecordsUnavailableWithoutManufacturingAnActor()
    {
        await using var f=await ArtimationScheduledAdmissionFixture.CreateAsync();
        var unavailable=new ArtimationRunAdmissionService(f.Source.Authority,f.Publications,new ArtimationJobTenantService(f.Source.Authority));
        var result=await Sweep(f,new Scopes(f),new Directory(f.Source.Target),new Executor(unavailable)).SweepAsync(default);
        Assert.Equal(1,result.Unavailable);Assert.Equal(0,result.Blocked);await f.AssertCountsAsync(0,0);
        await using var db=f.Source.Open();Assert.Equal("AuthorityUnavailable",(await db.Set<ArtimationRunScheduleDispatchState>().SingleAsync()).Outcome);
    }
    [Fact]
    public async Task ExpiredClaimRestartsAsHistoricalAcknowledgmentAfterGrantRevocation()
    {
        await using var f=await ArtimationScheduledAdmissionFixture.CreateAsync(delegated:true);var dispatch=new ArtimationRunScheduleDispatchService(f.Clock,Options());
        ArtimationRunScheduleWorkerCandidate candidate;await using(var db=f.Source.Open())candidate=Assert.Single(await dispatch.ClaimDueAsync(db,f.Source.Target,1,default));
        var admitted=await f.AdmitAsync(candidate.Command);await f.Creator.MutateAsync("grant-revoked");f.Clock.Now=f.Clock.Now.AddSeconds(301);
        var executor=new Executor(f.Service);var result=await Sweep(f,new Scopes(f),new Directory(f.Source.Target),executor).SweepAsync(default);
        Assert.Equal(1,result.Acknowledged);Assert.Equal(0,executor.Admissions);await f.AssertCountsAsync(1,1);
        await using var restart=f.Source.Open();Assert.Equal(admitted.OccurrenceId,(await restart.Set<ArtimationRunScheduleEvaluationEvent>().SingleAsync(value=>value.Outcome=="Acknowledged")).OccurrenceId);
    }
    [Fact]
    public async Task ExpiredObserverCannotClearTheNewOwnersClaimOrConsumeDue()
    {
        await using var f=await ArtimationScheduledAdmissionFixture.CreateAsync();var service=new ArtimationRunScheduleDispatchService(f.Clock,Options());
        ArtimationRunScheduleWorkerCandidate old;await using(var db=f.Source.Open())old=Assert.Single(await service.ClaimDueAsync(db,f.Source.Target,1,default));
        f.Clock.Now=f.Clock.Now.AddSeconds(301);ArtimationRunScheduleWorkerCandidate fresh;
        await using(var db=f.Source.Open())fresh=Assert.Single(await service.ClaimDueAsync(db,f.Source.Target,1,default));
        await using var stale=f.Source.Open();var denied=await Assert.ThrowsAsync<ArtimationRunScheduleWorkerException>(()=>service.RecordObservationAsync(stale,old,"TransientFailure","InternalFailure",null,default));
        Assert.Equal(409,denied.StatusCode);Assert.Empty(stale.ChangeTracker.Entries());
        await using var restart=f.Source.Open();Assert.Equal(fresh.AttemptId,(await restart.Set<ArtimationRunScheduleDispatchState>().SingleAsync()).ClaimId);await f.AssertCountsAsync(0,0);
    }
    [Fact]
    public async Task DirtyCallerWorkIsRetainedAndCanSaveAfterClaimDenial()
    {
        await using var f=await ArtimationScheduledAdmissionFixture.CreateAsync();await using var db=f.Source.Open();
        var caller=new ArtimationAuditEvent{EventType="caller-retained",ActorOrganizationId=f.Source.Target,TargetOrganizationId=f.Source.Target,AccessPath="DirectMember"};db.Add(caller);
        var denied=await Assert.ThrowsAsync<ArtimationRunScheduleWorkerException>(()=>new ArtimationRunScheduleDispatchService(f.Clock,Options()).ClaimDueAsync(db,f.Source.Target,1,default));
        Assert.Equal("artimation.schedule.worker.caller_scope",denied.Code);Assert.Same(caller,Assert.Single(db.ChangeTracker.Entries()).Entity);Assert.Equal(EntityState.Added,db.Entry(caller).State);
        await db.SaveChangesAsync();await using var restart=f.Source.Open();Assert.Equal(caller.Id,(await restart.ArtimationAuditEvents.SingleAsync(value=>value.EventType=="caller-retained")).Id);
        Assert.Empty(await restart.Set<ArtimationRunScheduleDispatchState>().ToArrayAsync());await f.AssertCountsAsync(0,0);
    }
    [Fact]
    public async Task AmbientCallerTransactionIsPreservedBeforeAnyBookkeepingWrite()
    {
        await using var f=await ArtimationScheduledAdmissionFixture.CreateAsync();await using var db=f.Source.Open();
        using var tx=new TransactionScope(TransactionScopeOption.RequiresNew,TransactionScopeAsyncFlowOption.Enabled);var ambient=Transaction.Current;
        var denied=await Assert.ThrowsAsync<ArtimationRunScheduleWorkerException>(()=>new ArtimationRunScheduleDispatchService(f.Clock,Options()).ClaimDueAsync(db,f.Source.Target,1,default));
        Assert.Equal("artimation.schedule.worker.caller_scope",denied.Code);Assert.Same(ambient,Transaction.Current);Assert.Empty(db.ChangeTracker.Entries());
        Assert.Empty(await db.Set<ArtimationRunScheduleEvaluationEvent>().ToArrayAsync());tx.Complete();await f.AssertCountsAsync(0,0);
    }
    [Theory]
    [InlineData("state")]
    [InlineData("event")]
    public async Task RawWorkerHistoryMutationCannotForgeACommit(string mutation)
    {
        await using var f=await ArtimationScheduledAdmissionFixture.CreateAsync();var service=new ArtimationRunScheduleDispatchService(f.Clock,Options());
        await using(var db=f.Source.Open())await service.ClaimDueAsync(db,f.Source.Target,1,default);
        await using var raw=f.Source.Open();if(mutation=="state")(await raw.Set<ArtimationRunScheduleDispatchState>().SingleAsync()).Outcome="Committed";
        else (await raw.Set<ArtimationRunScheduleEvaluationEvent>().SingleAsync()).Code="InternalFailure";
        await Assert.ThrowsAsync<InvalidOperationException>(()=>raw.SaveChangesAsync());await f.AssertCountsAsync(0,0);
        await using var restart=f.Source.Open();Assert.Equal("Claimed",(await restart.Set<ArtimationRunScheduleDispatchState>().SingleAsync()).Outcome);
        Assert.Equal("None",(await restart.Set<ArtimationRunScheduleEvaluationEvent>().SingleAsync()).Code);
    }
    [Fact]
    public async Task CatchUpUsesSealedCapAndNeverConsumesAnotherDecisionAfterIt()
    {
        await using var f=await ArtimationScheduledAdmissionFixture.CreateAsync(recurrence:value=>value with{MisfirePolicy="CatchUpBounded",MaximumCatchUpOccurrences=3});
        f.Clock.Now=f.Clock.Now.AddDays(8);var result=await Sweep(f,new Scopes(f),new Directory(f.Source.Target),new Executor(f.Service)).SweepAsync(default);
        Assert.Equal(3,result.DecisionsCommitted);await f.AssertCountsAsync(3,1);await using var db=f.Source.Open();
        Assert.Equal(f.Command.ScheduledForUtc.AddDays(3),(await db.ArtimationRunSchedules.SingleAsync()).NextOccurrenceUtc);
        Assert.Equal(6,await db.Set<ArtimationRunScheduleEvaluationEvent>().CountAsync());
    }
    [Fact]
    public async Task UnavailableTargetStillAdvancesDirectorySoLaterTargetGetsItsTurn()
    {
        await using var f=await ArtimationScheduledAdmissionFixture.CreateAsync();var missing=Guid.NewGuid();var directory=new Directory(missing,f.Source.Target);
        var options=Options() with{TargetsPerSweep=2};var scopes=new Scopes(f);var result=await Sweep(f,scopes,directory,new Executor(f.Service),options).SweepAsync(default);
        Assert.Equal(2,result.TargetsVisited);Assert.Equal(1,result.Unavailable);Assert.Equal(1,result.DecisionsCommitted);
        Assert.Equal(new[]{missing,f.Source.Target},directory.Advanced);Assert.Equal(new[]{(missing,"TenantUnavailable")},directory.Failures);Assert.True(directory.Released);await f.AssertCountsAsync(1,1);
    }
    [Fact]
    public async Task ConcurrentDirectoryClaimDoesNotOpenAnyTenant()
    {
        await using var f=await ArtimationScheduledAdmissionFixture.CreateAsync();var directory=new Directory(f.Source.Target){Busy=true};var scopes=new Scopes(f);
        var result=await Sweep(f,scopes,directory,new Executor(f.Service)).SweepAsync(default);Assert.True(result.ConcurrentWorker);Assert.Equal(0,scopes.Opened);await f.AssertCountsAsync(0,0);
    }
    [Fact]
    public async Task RoundRobinBudgetGivesEachDueScheduleAFirstDecisionBeforeHeavyCatchUpContinues()
    {
        await using var f=await ArtimationScheduledAdmissionFixture.CreateAsync(recurrence:value=>value with{MisfirePolicy="CatchUpBounded",MaximumCatchUpOccurrences=3});
        await using(var db=f.Source.Open())
        {
            var draft=f.Creator.Management.Draft with{Recurrence=f.Creator.Management.Draft.Recurrence with{AnchorUtc=f.Command.ScheduledForUtc}};
            await f.Creator.Management.Service.CreateAsync(db,f.Source.Target,new("worker-second",draft),f.Creator.Current);
        }
        f.Clock.Now=f.Clock.Now.AddDays(8);var options=Options() with{DecisionsPerSweep=2};
        var result=await Sweep(f,new Scopes(f),new Directory(f.Source.Target),new Executor(f.Service),options).SweepAsync(default);
        Assert.Equal(2,result.SchedulesVisited);Assert.Equal(2,result.DecisionsCommitted);await using var restart=f.Source.Open();
        var occurrences=await restart.ArtimationRunScheduleOccurrences.ToArrayAsync();Assert.Equal(2,occurrences.Length);Assert.Equal(2,occurrences.Select(value=>value.ScheduleId).Distinct().Count());
        Assert.Equal(f.Command.ScheduledForUtc.AddDays(1),(await restart.ArtimationRunSchedules.SingleAsync(value=>value.Id==f.Schedule.Id)).NextOccurrenceUtc);
        Assert.Equal(2,await restart.ArtimationJobs.CountAsync());Assert.Equal(2,await restart.ArtimationRunAdmissions.CountAsync());
    }
    [Fact]
    public async Task RepeatedDenialsUseDurableIncreasingBackoffWithoutEverSkippingTheDueInstant()
    {
        await using var f=await ArtimationScheduledAdmissionFixture.CreateAsync();await f.Creator.RemovePermissionAsync(P.Collection.Collect);
        foreach(var delay in new[]{TimeSpan.FromMinutes(5),TimeSpan.FromMinutes(15),TimeSpan.FromHours(1),TimeSpan.FromHours(4)})
        {
            var expected=f.Clock.Now.UtcDateTime.Add(delay);var result=await Sweep(f,new Scopes(f),new Directory(f.Source.Target),new Executor(f.Service)).SweepAsync(default);Assert.Equal(1,result.Blocked);
            await using var db=f.Source.Open();var state=await db.Set<ArtimationRunScheduleDispatchState>().SingleAsync();Assert.Equal(expected,state.NextAttemptAtUtc);
            Assert.Equal(f.Command.ScheduledForUtc,state.EvaluationFromUtc);Assert.Equal(f.Schedule.ConcurrencyToken,(await db.ArtimationRunSchedules.SingleAsync()).ConcurrencyToken);
            f.Clock.Now=new(expected,TimeSpan.Zero);
        }
        await f.AssertCountsAsync(0,0);await using var restart=f.Source.Open();Assert.Equal(4,(await restart.Set<ArtimationRunScheduleDispatchState>().SingleAsync()).ConsecutiveFailures);
        Assert.Equal(8,await restart.Set<ArtimationRunScheduleEvaluationEvent>().CountAsync());
    }
    [Fact]
    public async Task CancellationAtAdmissionBoundaryLeavesRecoverableClaimWithoutAFabricatedSkipOrDenial()
    {
        await using var f=await ArtimationScheduledAdmissionFixture.CreateAsync();using var cancellation=new CancellationTokenSource();
        var scopes=new Scopes(f);var directory=new Directory(f.Source.Target);var executor=new Executor(f.Service){BeforeAdmit=()=>{cancellation.Cancel();return Task.CompletedTask;}};
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>Sweep(f,scopes,directory,executor).SweepAsync(cancellation.Token));
        Assert.Equal(0,scopes.Active);Assert.True(directory.Released);await f.AssertCountsAsync(0,0);await using var db=f.Source.Open();
        Assert.Equal("Claimed",(await db.Set<ArtimationRunScheduleDispatchState>().SingleAsync()).Outcome);Assert.Single(await db.Set<ArtimationRunScheduleEvaluationEvent>().ToArrayAsync());
    }
    [Theory]
    [InlineData("targets")]
    [InlineData("schedules")]
    [InlineData("decisions")]
    [InlineData("schedule-decisions")]
    [InlineData("sweep-timeout")]
    [InlineData("candidate-timeout")]
    [InlineData("claim")]
    [InlineData("directory-claim")]
    [InlineData("interval")]
    [InlineData("initial-delay")]
    public void InvalidBoundsCannotStartWorker(string field)
    {
        var value=Options();value=field switch
        {"targets"=>value with{TargetsPerSweep=101},"schedules"=>value with{SchedulesPerTarget=0},"decisions"=>value with{DecisionsPerSweep=1001},
         "schedule-decisions"=>value with{DecisionsPerSchedule=0},"sweep-timeout"=>value with{SweepTimeoutSeconds=601},"candidate-timeout"=>value with{CandidateTimeoutSeconds=121},
         "claim"=>value with{CandidateClaimSeconds=30},"directory-claim"=>value with{DirectoryClaimSeconds=120},"interval"=>value with{IntervalSeconds=4},_=>value with{InitialDelaySeconds=-1}};
        var denied=Assert.Throws<ArtimationRunScheduleWorkerException>(()=>value.RequireValid());Assert.Equal(400,denied.StatusCode);
    }
    internal static ArtimationRunScheduleWorkerOptions Options()=>new(){TargetsPerSweep=1,DecisionsPerSweep=10};
    private static ArtimationRunScheduleSweepService Sweep(ArtimationScheduledAdmissionFixture f,Scopes scopes,Directory directory,Executor executor,ArtimationRunScheduleWorkerOptions? options=null)
    {var actual=options??Options();return new(directory,scopes,new(f.Clock,actual),executor,actual,f.Clock);}
    internal sealed class Executor(ArtimationRunAdmissionService service):IArtimationScheduledOccurrenceExecutor
    {
        internal int Admissions{get;private set;}internal Func<Task>? AfterCommit{get;init;}internal Func<Task>? BeforeAdmit{get;init;}
        public async Task<ArtimationScheduledRunAdmissionResult> AdmitAsync(TenantDbContext db,Guid target,ArtimationRunScheduleWorkerCandidate candidate,CancellationToken token)
        {Assert.Null(db.Database.CurrentTransaction);Assert.False(db.ChangeTracker.HasChanges());Admissions++;if(BeforeAdmit is not null)await BeforeAdmit();var result=await service.AdmitScheduledAsync(db,target,candidate.Command,token);if(AfterCommit is not null)await AfterCommit();return result;}
        public Task<ArtimationScheduledOccurrenceAcknowledgment?> AcknowledgeAsync(TenantDbContext db,Guid target,ArtimationRunScheduleWorkerCandidate candidate,CancellationToken token)=>service.ReadCommittedScheduledOccurrenceAsync(db,target,candidate,token);
    }
    private sealed class Scopes(ArtimationScheduledAdmissionFixture fixture):IArtimationConnectionRuntimeTenantScopeFactory
    {
        internal int Active;internal int Opened;
        public Task<ArtimationConnectionRuntimeTenantScope> OpenAsync(Guid target,CancellationToken token=default)
        {token.ThrowIfCancellationRequested();Assert.Equal(0,Active);if(target!=fixture.Source.Target)throw new InvalidOperationException("No canonical fixture tenant for this Target");Opened++;Active++;var db=fixture.Source.Open();return Task.FromResult(new ArtimationConnectionRuntimeTenantScope(db,new Owner(db,this)));}
        private sealed class Owner(TenantDbContext db,Scopes scope):IAsyncDisposable{public async ValueTask DisposeAsync(){try{Assert.Null(db.Database.CurrentTransaction);await db.DisposeAsync();}finally{scope.Active--;}}}
    }
    internal sealed class Directory(params Guid[] targets):IArtimationRunScheduleWorkerDirectory
    {
        internal bool Busy{get;init;}internal bool Released;internal List<Guid> Advanced=[];internal List<(Guid,string)> Failures=[];
        public Task<ArtimationRunScheduleDirectoryPage?> ClaimPageAsync(ArtimationRunScheduleWorkerOptions options,CancellationToken token)
        {token.ThrowIfCancellationRequested();if(Busy)return Task.FromResult<ArtimationRunScheduleDirectoryPage?>(null);
        return Task.FromResult<ArtimationRunScheduleDirectoryPage?>(new(targets.Take(options.TargetsPerSweep).ToArray(),(target,code,ct)=>{ct.ThrowIfCancellationRequested();if(code is null)Advanced.Add(target);else Failures.Add((target,code));return Task.CompletedTask;},()=>{Released=true;return Task.CompletedTask;}));}
    }
}