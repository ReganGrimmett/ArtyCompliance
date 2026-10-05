using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Data.Tenant.Entities;
using Arty.Api.Endpoints;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Security;
using Arty.Domain.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Arty.Application.Artimation.Workflow;
using P=Arty.Application.Security.ArtyPermissions.Artimation;
namespace Arty.Api.Tests.Artimation;
public sealed class ArtimationRecipeTestRunTests
{
    internal static ArtimationRecipeDraft Draft()=>new("Authoring test",null,2,"Web","portal","""
      {"graphVersion":2,"entryNodeId":"root","nodes":[{"id":"root","type":"sequence","children":["a","b"]},
      {"id":"a","type":"action","actionType":"browser.wait","actionVersion":1,"selector":"#a"},
      {"id":"b","type":"action","actionType":"browser.wait","actionVersion":1,"selector":"#b"}]}
      """,["Commercial"],["portal.example.test"]);
    internal static ActiveSecurityContext Context(Guid user,Guid owner)=>new(user,owner,owner,null,AccessPath.DirectMember,null,null,
        new HashSet<string>([P.Automation.View,P.Validation.Test,P.Collection.Collect]));
    private static ActiveSecurityContext Context(ArtimationRecorderTenantServiceTests.Fixture f)=>Context(f.Actor.UserId!.Value,f.Actor.TargetOrganizationId);
    private static ArtimationRecipeTestRunTenantService Service(ArtimationRecorderTenantServiceTests.Fixture f)=>new(f.Db,ArtimationConnectionExecutionAuthorityUnavailable.Instance,clock:f.Clock);
    private static async Task<QueueArtimationRecipeTestRequest> Request(ArtimationRecorderTenantServiceTests.Fixture f)
    {
        var saved=await new ArtimationRecipeTenantService(f.Db).SaveAuthoringCheckpointAsync(f.Actor.TargetOrganizationId,f.Definition.Id,f.Definition.ConcurrencyToken,Draft(),f.Actor);
        return new(Guid.NewGuid(),saved.ConcurrencyToken,"Step","a",f.Connection.Id,f.Version.Id,"{}",120);
    }
    [Fact]
    public async Task Queue_pins_exact_private_scope_without_publication_execution_or_success()
    {
        await using var f=await ArtimationRecorderTenantServiceTests.Fixture.CreateAsync();var request=await Request(f);
        var state=await Service(f).QueueAsync(f.Actor.TargetOrganizationId,f.Definition.Id,request,Context(f));
        Assert.Equal("Queued",state.State);Assert.Null(state.StartedAtUtc);Assert.Null(state.CompletedAtUtc);Assert.Null(state.CompletionFingerprint);
        Assert.Equal(f.Actor.TargetOrganizationId,state.TargetOrganizationId);Assert.Equal(TimeSpan.FromMinutes(15),state.AdmittedNotAfterUtc-state.CreatedAtUtc);
        var snapshot=await f.Db.Set<ArtimationRecipeTestSnapshot>().SingleAsync();
        var payload=JsonSerializer.Deserialize<ArtimationRecipeTestSnapshotPayload>(snapshot.PayloadJson,new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.Equal(new[]{"a"},payload.Scope.NodeIds);Assert.Equal(f.Version.Id,payload.Connection.ConnectionVersionId);
        Assert.Equal(request.ExpectedConcurrencyToken,payload.RecipeConcurrencyToken);Assert.Equal(f.Actor.UserId,payload.RequestedByUserId);
        Assert.Empty(await f.Db.ArtimationVersions.ToArrayAsync());Assert.Empty(await f.Db.Set<ArtimationJob>().ToArrayAsync());
        Assert.Empty(await f.Db.Set<ArtimationExecutionBinding>().ToArrayAsync());Assert.Empty(await f.Db.Set<ArtimationRecipeTestInvocation>().ToArrayAsync());
        Assert.DoesNotContain("recipeJson",JsonSerializer.Serialize(state));
    }
    [Fact]
    public async Task Exact_retry_returns_original_snapshot_even_after_draft_edit_but_changed_request_conflicts()
    {
        await using var f=await ArtimationRecorderTenantServiceTests.Fixture.CreateAsync();var request=await Request(f);var service=Service(f);
        var first=await service.QueueAsync(f.Actor.TargetOrganizationId,f.Definition.Id,request,Context(f));
        await new ArtimationRecipeTenantService(f.Db).SaveAuthoringCheckpointAsync(f.Actor.TargetOrganizationId,f.Definition.Id,request.ExpectedConcurrencyToken,Draft() with{Name="Edited"},f.Actor);
        var replay=await service.QueueAsync(f.Actor.TargetOrganizationId,f.Definition.Id,request,Context(f));
        Assert.Equal(first,replay);Assert.Single(await f.Db.Set<ArtimationRecipeTestRun>().ToArrayAsync());Assert.Single(await f.Db.Set<ArtimationRecipeTestSnapshot>().ToArrayAsync());
        await Assert.ThrowsAsync<ArtimationConcurrencyException>(()=>service.QueueAsync(f.Actor.TargetOrganizationId,f.Definition.Id,request with{TimeoutSeconds=121},Context(f)));
    }
    [Theory]
    [InlineData("actor")][InlineData("target")][InlineData("grant")][InlineData("permission")][InlineData("action-permission")][InlineData("user")]
    public async Task Caller_authority_is_checked_before_admission_or_replay(string mutation)
    {
        await using var f=await ArtimationRecorderTenantServiceTests.Fixture.CreateAsync();var request=await Request(f);var current=Context(f);
        current=mutation switch {
            "actor"=>current with{ActorOrganizationId=Guid.NewGuid()},"target"=>current with{TargetOrganizationId=Guid.NewGuid()},
            "grant"=>current with{AccessGrantId=Guid.NewGuid()},"action-permission"=>current with{Permissions=new HashSet<string>([P.Automation.View,P.Validation.Test])},"permission"=>current with{Permissions=new HashSet<string>()},_=>current with{UserId=Guid.Empty}};
        await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>Service(f).QueueAsync(f.Actor.TargetOrganizationId,f.Definition.Id,request,current));
        Assert.Empty(await f.Db.Set<ArtimationRecipeTestRun>().ToArrayAsync());
    }
    [Theory]
    [InlineData("stale")][InlineData("foreign-recipe")][InlineData("foreign-connection")][InlineData("retired-connection")]
    [InlineData("version")][InlineData("hosts")][InlineData("timeout")][InlineData("secret")]
    public async Task Invalid_source_connection_or_runtime_inputs_never_create_history(string mutation)
    {
        await using var f=await ArtimationRecorderTenantServiceTests.Fixture.CreateAsync(mutation=="foreign-connection"?"connection-owner":null);var request=await Request(f);
        switch(mutation) {
            case "stale":request=request with{ExpectedConcurrencyToken=Guid.NewGuid()};break;
            case "foreign-recipe":f.Definition.OwnerOrganizationId=Guid.NewGuid();await f.Db.SaveChangesAsync();break;
            case "foreign-connection":break;
            case "retired-connection":f.Connection.Status="Retired";await f.Db.SaveChangesAsync();break;
            case "version":request=request with{ConnectionVersionId=Guid.NewGuid()};break;
            case "hosts":var saved=await new ArtimationRecipeTenantService(f.Db).SaveAuthoringCheckpointAsync(f.Actor.TargetOrganizationId,f.Definition.Id,request.ExpectedConcurrencyToken,Draft() with{DestinationHosts=["other.example.test"]},f.Actor);request=request with{ExpectedConcurrencyToken=saved.ConcurrencyToken};break;
            case "timeout":request=request with{TimeoutSeconds=601};break;
            case "secret":request=request with{InitialVariablesJson="""{"password":"sensitive-sentinel"}"""};break;
        }
        var error=await Assert.ThrowsAnyAsync<Exception>(()=>Service(f).QueueAsync(f.Actor.TargetOrganizationId,f.Definition.Id,request,Context(f)));
        Assert.DoesNotContain("sensitive-sentinel",error.Message);Assert.Empty(await f.Db.Set<ArtimationRecipeTestRun>().ToArrayAsync());Assert.Empty(await f.Db.Set<ArtimationRecipeTestSnapshot>().ToArrayAsync());
    }
    [Fact]
    public async Task Cancel_uses_server_owner_and_concurrency_and_settles_only_the_queued_test()
    {
        await using var f=await ArtimationRecorderTenantServiceTests.Fixture.CreateAsync();var request=await Request(f);var service=Service(f);
        var state=await service.QueueAsync(f.Actor.TargetOrganizationId,f.Definition.Id,request,Context(f));
        await Assert.ThrowsAsync<ArtimationConcurrencyException>(()=>service.CancelAsync(f.Actor.TargetOrganizationId,f.Definition.Id,state.Id,Guid.NewGuid(),Context(f)));
        var cancelled=await service.CancelAsync(f.Actor.TargetOrganizationId,f.Definition.Id,state.Id,state.ConcurrencyToken,Context(f));
        Assert.Equal("Cancelled",cancelled.State);Assert.True(cancelled.CancellationRequested);Assert.NotNull(cancelled.CompletedAtUtc);Assert.Null(cancelled.CompletionFingerprint);
        await Assert.ThrowsAsync<ArtimationConcurrencyException>(()=>service.CancelAsync(f.Actor.TargetOrganizationId,f.Definition.Id,state.Id,cancelled.ConcurrencyToken,Context(f)));
        Assert.Equal(cancelled,(await service.ListAsync(f.Actor.TargetOrganizationId,f.Definition.Id,Context(f))).Single());
        var other=Guid.NewGuid();await Assert.ThrowsAsync<ArtimationNotFoundException>(()=>service.GetAsync(other,f.Definition.Id,state.Id,Context(f.Actor.UserId!.Value,other)));
    }
    [Theory]
    [InlineData("snapshot")][InlineData("snapshot-delete")][InlineData("owner")][InlineData("deadline")]
    [InlineData("run-delete")][InlineData("fake-success")][InlineData("terminal")]
    public async Task Persistence_guards_reject_mutable_identity_snapshot_deadline_and_terminal_receipts(string mutation)
    {
        await using var f=await ArtimationRecorderTenantServiceTests.Fixture.CreateAsync();var request=await Request(f);
        var state=await Service(f).QueueAsync(f.Actor.TargetOrganizationId,f.Definition.Id,request,Context(f));
        if(mutation=="terminal")await Service(f).CancelAsync(f.Actor.TargetOrganizationId,f.Definition.Id,state.Id,state.ConcurrencyToken,Context(f));
        var run=await f.Db.Set<ArtimationRecipeTestRun>().SingleAsync();var snapshot=await f.Db.Set<ArtimationRecipeTestSnapshot>().SingleAsync();
        switch(mutation){case "snapshot":snapshot.PayloadJson="{}";break;case "snapshot-delete":f.Db.ChangeTracker.Clear();f.Db.Attach(snapshot);f.Db.Remove(snapshot);break;
            case "owner":run.TargetOrganizationId=Guid.NewGuid();break;case "deadline":run.AdmittedNotAfterUtc=run.AdmittedNotAfterUtc.AddMinutes(1);break;
            case "run-delete":f.Db.Remove(run);break;case "fake-success":run.State="Succeeded";run.CompletedAtUtc=f.Clock.Now;run.CompletionFingerprint=new('a',64);break;
            case "terminal":run.FailureCode="changed";break;}
        await Assert.ThrowsAsync<InvalidOperationException>(()=>f.Db.SaveChangesAsync());
    }
    [Theory]
    [InlineData("draft")][InlineData("targetOrganizationId")][InlineData("snapshotId")][InlineData("plan")][InlineData("succeeded")][InlineData("leaseToken")]
    public void Browser_cannot_submit_snapshot_authority_runtime_or_results(string property)
    {
        var json=$"{{\"requestId\":\"{Guid.NewGuid()}\",\"expectedConcurrencyToken\":\"{Guid.NewGuid()}\",\"mode\":\"Run\",\"initialVariables\":{{}},\"{property}\":true}}";
        Assert.Throws<JsonException>(()=>JsonSerializer.Deserialize<ArtimationRecipeTestRunEndpoints.QueueRequest>(json,new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }
    [Fact]
    public async Task Queued_test_cannot_admit_an_action_or_accept_a_fabricated_journal()
    {
        await using var f=await ArtimationRecorderTenantServiceTests.Fixture.CreateAsync();var request=await Request(f);
        var state=await Service(f).QueueAsync(f.Actor.TargetOrganizationId,f.Definition.Id,request,Context(f));
        var invocation=new ArtimationRecipeTestInvocation{TestRunId=state.Id,AttemptId=Guid.NewGuid(),FramePath="root/a",NodeId="a",ActionType="browser.wait",ActionVersion=1,InputsJson="{}",InputFingerprint=ArtimationInvocationRules.Hash("{}"),StartedAtUtc=f.Clock.Now,NotAfterUtc=f.Clock.Now.AddSeconds(60)};
        invocation.AdmissionToken=invocation.ConcurrencyToken;f.Db.Add(invocation);
        await Assert.ThrowsAsync<InvalidOperationException>(()=>f.Db.SaveChangesAsync());
        await using var restart=f.Open();Assert.Empty(await restart.Set<ArtimationRecipeTestInvocation>().ToArrayAsync());
    }
    [Fact]
    public void Test_routes_require_separate_read_and_test_permissions()
    {
        using var factory=new WebApplicationFactory<Program>();_=factory.CreateClient();
        var routes=factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();
        var prefix="/api/organizations/{organizationId:guid}/artimation/recipes/{recipeId:guid}/test-runs";
        foreach(var(method,suffix,permission) in new[]{("GET","",P.Automation.View),("GET","/{testRunId:guid}",P.Automation.View),("POST","",P.Validation.Test),("POST","/{testRunId:guid}/cancel",P.Validation.Test)}) {
            var endpoint=Assert.Single(routes,x=>x.RoutePattern.RawText?.TrimEnd('/')==prefix+suffix&&x.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods.Contains(method));
            Assert.Contains(permission,endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Select(x=>x.Policy));
        }
    }
}