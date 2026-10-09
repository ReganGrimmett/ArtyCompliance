using System.Text.Json;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Services.Artimation;
using Arty.Application.Security;
using P = Arty.Application.Security.ArtyPermissions.Artimation;
namespace Arty.Api.Tests.Artimation;
public sealed partial class ArtimationOperationalWorkspaceTests
{
    private static ArtimationJob ObservedJob(Guid target, Guid? assessment=null)
    {
        var b=new ArtimationExecutionBinding { ActorOrganizationId=Guid.NewGuid(),TargetOrganizationId=target,ExecutionId=Guid.NewGuid(),ArtifactDefinitionId=Guid.NewGuid(),ArtifactDefinitionVersionId=Guid.NewGuid(),ArtimationDefinitionId=Guid.NewGuid(),ArtimationVersionId=Guid.NewGuid(),ConnectionId=Guid.NewGuid(),ConnectionVersionId=Guid.NewGuid(),AccessPath="ProviderDelegated",RequestedByUserId=Guid.NewGuid(),AccessGrantId=Guid.NewGuid() };
        return new() {TargetOrganizationId=target,ExecutionBinding=b,ExecutionBindingId=b.Id,ExecutionId=b.ExecutionId,AssessmentId=assessment,IdempotencyKey=Guid.NewGuid().ToString(),RunnerType="Web",State="Running",InitialVariablesJson="private-variable-marker"};
    }
    [Theory]
    [InlineData("Running")]
    [InlineData("Succeeded")]
    [InlineData("Failed")]
    public async Task Native_invocation_progress_overrides_untouched_admission_nodes(string state)
    {
        await using var db=Db();var target=Guid.NewGuid();var job=ObservedJob(target);var now=DateTime.UtcNow;
        var attempt=new ArtimationJobAttempt{Job=job,JobId=job.Id,AttemptNumber=1,RunnerInstanceId=Guid.NewGuid()};
        var node=new ArtimationJobNodeState{Job=job,JobId=job.Id,NodeId="authenticate",NodeType="action",State="Pending"};
        var invocation=new ArtimationActionInvocation{Job=job,JobId=job.Id,Attempt=attempt,AttemptId=attempt.Id,NodeId=node.NodeId,State="Running",ActionType="browser.authenticate-microsoft",StartedAtUtc=now,InputsJson="private-auth-marker"};
        db.AddRange(job,attempt,node,invocation,new ArtimationInvocationEvent{Invocation=invocation,InvocationId=invocation.Id,Attempt=attempt,AttemptId=attempt.Id,SequenceNumber=1,State="Running",OccurredAtUtc=now});await db.SaveChangesAsync();
        if(state!="Running") { invocation.State=state;invocation.CompletedAtUtc=now.AddSeconds(1);
            db.Add(new ArtimationInvocationEvent{Invocation=invocation,InvocationId=invocation.Id,Attempt=attempt,AttemptId=attempt.Id,SequenceNumber=2,State=state,OccurredAtUtc=now.AddSeconds(1)});await db.SaveChangesAsync(); }
        var result=await new ArtimationOperationalWorkspaceService(db).RunStateAsync(target,job.Id,Context(target));
        var observed=Assert.Single(result.Nodes.Items);Assert.Equal(state,observed.State);Assert.Equal(1,observed.ExecutionCount);
        Assert.Equal(state=="Running",observed.MicrosoftAuthenticationActive);
        Assert.Equal(state=="Running"?1:0,result.Summary.RunningNodeCount);Assert.Equal(state=="Running"?0:1,result.Summary.SettledNodeCount);
        Assert.DoesNotContain("private-auth-marker",JsonSerializer.Serialize(result));Assert.Equal("Pending",node.State);Assert.False(db.ChangeTracker.HasChanges());
    }    [Fact]
    public async Task Observations_preserve_immutable_actor_target_and_recorded_lease_without_private_runtime_data()
    {
        await using var db=Db();var target=Guid.NewGuid();var job=ObservedJob(target);var now=DateTime.UtcNow;
        var attempt=new ArtimationJobAttempt {Job=job,JobId=job.Id,AttemptNumber=1,RunnerInstanceId=Guid.NewGuid(),RunnerApplicationVersion="1.2.3",LeaseAcquiredAtUtc=now,LeaseExpiresAtUtc=now.AddMinutes(5),LastHeartbeatAtUtc=now,FailureCode="unsafe-private-marker",FailureMessage="private-failure-marker"};
        db.AddRange(job,attempt,new ArtimationJobNodeState {Job=job,JobId=job.Id,NodeId="collect",NodeType="Action",State="Running",LastAttemptId=attempt.Id,CheckpointJson="private-checkpoint-marker",FailureMessage="private-node-marker",FailureCode="artimation.node.timeout"},new ArtimationJobNodeState {Job=job,JobId=job.Id,NodeId="done",NodeType="Action",State="Succeeded"},new ArtimationJobTransition {Job=job,JobId=job.Id,SequenceNumber=1,ToState="Running",ReasonCode="artimation.job.started"});await db.SaveChangesAsync();
        var service=new ArtimationOperationalWorkspaceService(db);var result=await service.RunStateAsync(target,job.Id,Context(target));
        Assert.Equal(job.ExecutionBinding.ActorOrganizationId,result.Provenance!.ActorOrganizationId);Assert.Equal(target,result.Provenance.TargetOrganizationId);Assert.Equal(job.ExecutionBinding.AccessGrantId,result.Provenance.AccessGrantId);
        Assert.Equal(2,result.Summary.NodeCount);Assert.Equal(1,result.Summary.RunningNodeCount);Assert.Equal(1,result.Summary.SettledNodeCount);Assert.Equal(attempt.RunnerInstanceId,result.Summary.RunnerInstanceId);
        var observed=Assert.Single(result.Attempts.Items);Assert.Equal(attempt.LeaseExpiresAtUtc,observed.LeaseExpiresAtUtc);Assert.Equal("failure.recorded",observed.FailureCode);Assert.Equal("artimation.node.timeout",result.Nodes.Items[0].FailureCode);
        var json=JsonSerializer.Serialize(result);foreach(var secret in new[]{"private-variable-marker","private-failure-marker","private-node-marker","private-checkpoint-marker","unsafe-private-marker",attempt.LeaseToken.ToString()})Assert.DoesNotContain(secret,json);
        Assert.False(db.ChangeTracker.HasChanges());
        var row=Assert.Single((await service.RunsAsync(target,Context(target))).Items);Assert.Equal(job.Id,row.Id);Assert.Equal(result.Summary,row.OperationalSummary);
    }
    [Fact]
    public async Task Evidence_observation_reports_primary_artifact_storage_availability()
    {
        await using var db=Db();var target=Guid.NewGuid();var job=ObservedJob(target);job.State="Succeeded";
        var artifact=new Artifact {OwnerOrganizationId=target,CollectionMethod="Automatic",Name="Collected evidence"};
        var version=new ArtifactVersion {ArtifactId=artifact.Id,VersionNumber=1,StorageState="Released",LifecycleState="Draft"};
        var materialization=new ArtimationEvidenceMaterialization {JobId=job.Id,TargetOrganizationId=target,State="Quarantined",OutputCount=1,CompletedOutputCount=1};
        var output=new ArtimationEvidenceOutput {MaterializationId=materialization.Id,ArtifactId=artifact.Id,ArtifactVersionId=version.Id,IsPrimary=true,CompletedAtUtc=DateTime.UtcNow};
        db.AddRange(artifact,job,version,materialization,output);await db.SaveChangesAsync();
        var current=Context(target) with {Permissions=Context(target).Permissions.Concat(new[] { ArtyPermissions.Artifact.View, P.Evidence.View }).ToHashSet()};
        var result=await new ArtimationOperationalWorkspaceService(db).RunStateAsync(target,job.Id,current);
        Assert.Equal("Released",result.Summary.EvidenceState);Assert.Equal(1,result.Summary.CompletedOutputCount);
    }
    [Fact]
    public async Task Observations_suppress_audit_and_source_names_without_granular_permissions()
    {
        await using var db=Db();var target=Guid.NewGuid();var job=ObservedJob(target);db.Add(job);await db.SaveChangesAsync();
        var result=await new ArtimationOperationalWorkspaceService(db).RunStateAsync(target,job.Id,Context(target) with {Permissions=new HashSet<string>{P.Runs.View}});
        Assert.Null(result.Provenance);Assert.Null(result.Transitions);Assert.Null(result.Summary.ArtifactName);Assert.Null(result.Summary.OriginArtifactId);Assert.Null(result.Summary.RecipeName);Assert.Null(result.Summary.EvidenceState);Assert.Null(result.Summary.OutputCount);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>new ArtimationOperationalWorkspaceService(db).RunStateAsync(target,job.Id,Context(target) with{Permissions=new HashSet<string>{P.View,P.Manage}}));
    }
    [Theory]
    [InlineData("target")][InlineData("binding")][InlineData("execution")][InlineData("assessment")]
    public async Task Observations_fail_closed_for_foreign_or_inconsistent_run_identity(string boundary)
    {
        await using var db=Db();var target=Guid.NewGuid();var job=ObservedJob(target,Guid.NewGuid());var current=Context(target);
        if(boundary=="target")job.TargetOrganizationId=Guid.NewGuid();if(boundary=="binding")job.ExecutionBinding.TargetOrganizationId=Guid.NewGuid();if(boundary=="execution")job.ExecutionId=Guid.NewGuid();if(boundary=="assessment")current=current with{AssessmentId=Guid.NewGuid()};
        db.Add(job);await db.SaveChangesAsync();var service=new ArtimationOperationalWorkspaceService(db);
        await Assert.ThrowsAsync<ArtimationNotFoundException>(()=>service.RunStateAsync(target,job.Id,current));Assert.Empty((await service.RunsAsync(target,current)).Items);
    }
    [Fact]
    public async Task Observations_page_history_and_prioritize_recorded_running_nodes()
    {
        await using var db=Db();var target=Guid.NewGuid();var job=ObservedJob(target);db.Add(job);
        for(var i=0;i<110;i++)db.Add(new ArtimationJobNodeState{Job=job,JobId=job.Id,NodeId=$"node-{i:D3}",NodeType="Action",State=i==109?"Running":"Pending"});
        for(var i=1;i<=30;i++){db.Add(new ArtimationJobAttempt{Job=job,JobId=job.Id,AttemptNumber=i,RunnerInstanceId=Guid.NewGuid()});db.Add(new ArtimationJobTransition{Job=job,JobId=job.Id,SequenceNumber=i,ToState="Running",ReasonCode="artimation.job.started"});}await db.SaveChangesAsync();
        var service=new ArtimationOperationalWorkspaceService(db);var result=await service.RunStateAsync(target,job.Id,Context(target));Assert.Equal(110,result.Nodes.TotalCount);Assert.Equal(100,result.Nodes.Items.Count);Assert.Equal("Running",result.Nodes.Items[0].State);Assert.Equal(30,result.Attempts.TotalCount);Assert.Equal(25,result.Attempts.Items.Count);Assert.Equal(30,result.Attempts.Items[0].AttemptNumber);Assert.Equal(25,result.Transitions!.Items.Count);
        var next=await service.RunStateAsync(target,job.Id,Context(target),100,25,25);Assert.Equal(10,next.Nodes.Items.Count);Assert.Equal(5,next.Attempts.Items.Count);Assert.Equal(5,next.Transitions!.Items.Count);
        await Assert.ThrowsAsync<ArtimationPolicyException>(()=>service.RunStateAsync(target,job.Id,Context(target),nodeSkip:-1));
    }
    [Theory]
    [InlineData("current",true)][InlineData("old-attempt",false)][InlineData("other-node",false)][InlineData("settled",false)][InlineData("other-job",false)]
    public async Task Microsoft_checkpoint_status_requires_the_exact_running_node_and_attempt(string boundary,bool expected)
    {
        await using var db=Db();var target=Guid.NewGuid();var job=ObservedJob(target);
        var attempt=new ArtimationJobAttempt{Job=job,JobId=job.Id,AttemptNumber=1,RunnerInstanceId=Guid.NewGuid()};
        var node=new ArtimationJobNodeState{Job=job,JobId=job.Id,NodeId="authenticate",NodeType="Action",State="Running",LastAttemptId=attempt.Id};
        var invocation=new ArtimationActionInvocation{Job=job,JobId=job.Id,Attempt=attempt,AttemptId=attempt.Id,NodeId=node.NodeId,ActionType="browser.authenticate-microsoft",State="Running",InputsJson="private-auth-input"};
        if(boundary=="old-attempt"){var old=new ArtimationJobAttempt{Job=job,JobId=job.Id,AttemptNumber=2,RunnerInstanceId=Guid.NewGuid()};db.Add(old);invocation.Attempt=old;invocation.AttemptId=old.Id;}
        if(boundary=="other-node")invocation.NodeId="other";

        if(boundary=="other-job"){var other=ObservedJob(target);db.Add(other);invocation.Job=other;invocation.JobId=other.Id;}
        db.AddRange(job,attempt,node,invocation,new ArtimationInvocationEvent{Invocation=invocation,InvocationId=invocation.Id,Attempt=invocation.Attempt,AttemptId=invocation.AttemptId,SequenceNumber=1,State="Running",OccurredAtUtc=DateTime.UtcNow});await db.SaveChangesAsync();
        if(boundary=="settled")
        {
            invocation.State="Succeeded";invocation.CompletedAtUtc=DateTime.UtcNow;invocation.OutputsJson="private-auth-output";
            db.Add(new ArtimationInvocationEvent{Invocation=invocation,InvocationId=invocation.Id,Attempt=invocation.Attempt,AttemptId=invocation.AttemptId,SequenceNumber=2,State="Succeeded",OccurredAtUtc=DateTime.UtcNow});await db.SaveChangesAsync();
        }
        var result=await new ArtimationOperationalWorkspaceService(db).RunStateAsync(target,job.Id,Context(target));
        Assert.Equal(expected,Assert.Single(result.Nodes.Items).MicrosoftAuthenticationActive);
        Assert.DoesNotContain("private-auth",JsonSerializer.Serialize(result));
    }
}
