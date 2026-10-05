using System.Text;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Microsoft.EntityFrameworkCore;
using Row=Arty.Api.Data.Tenant.Entities.ArtimationLiveRecordingCommand;
namespace Arty.Api.Tests.Artimation;
public sealed class ArtimationLiveRecorderTenantTests
{
    internal sealed class Protector:IArtimationScriptContentProtector
    {
        public Task<ArtimationProtectedScriptContent> ProtectAsync(Guid owner,Guid id,string purpose,string text,CancellationToken ct=default)=>
            Task.FromResult(new ArtimationProtectedScriptContent(Convert.ToBase64String(Encoding.UTF8.GetBytes(text)),"synthetic","synthetic"));
        public Task<string> UnprotectAsync(Guid owner,Guid id,string purpose,string text,string key,string algorithm,CancellationToken ct=default)=>
            Task.FromResult(Encoding.UTF8.GetString(Convert.FromBase64String(text)));
    }
    [Fact]
    public async Task Queue_is_durable_idempotent_and_does_not_claim_browser_success()
    {
        await using var f=await ArtimationRecorderTenantServiceTests.Fixture.CreateAsync();var original=await f.Service.StartAsync(f.Command);
        original=await f.Service.EnableLiveAsync(original.SessionId,original.ConcurrencyToken,f.Actor,default);
        var body=new ArtimationLiveRecordingQueueRequest(original.ConcurrencyToken,ArtimationRecorderTenantServiceTests.Action(1));
        var queued=await f.Service.QueueLiveAsync(original.SessionId,body,f.Actor,new Protector(),default);
        Assert.Equal("Queued",queued.State);Assert.Equal(original.SessionId,queued.SessionId);Assert.Empty((await f.Service.GetAsync(original.SessionId,f.Actor)).Snapshot.Entries);
        await using var restart=f.Open();var service=new ArtimationRecorderTenantService(restart,f.Clock);
        Assert.Equal(queued,await service.QueueLiveAsync(original.SessionId,body,f.Actor,new Protector(),default));
        await Assert.ThrowsAsync<ArtimationConcurrencyException>(()=>service.QueueLiveAsync(original.SessionId,body with{Action=body.Action with{InputsJson="{\"selector\":\"#changed\"}"}},f.Actor,new Protector(),default));
    }
    [Theory]
    [InlineData("user")][InlineData("target")][InlineData("draft")][InlineData("connection")][InlineData("expiry")][InlineData("token")][InlineData("host")]
    public async Task Live_queue_rejects_changed_owner_source_deadline_and_request(string mutation)
    {
        await using var f=await ArtimationRecorderTenantServiceTests.Fixture.CreateAsync();var original=await f.Service.StartAsync(f.Command);
        original=await f.Service.EnableLiveAsync(original.SessionId,original.ConcurrencyToken,f.Actor,default);
        var actor=f.Actor;var body=new ArtimationLiveRecordingQueueRequest(original.ConcurrencyToken,ArtimationRecorderTenantServiceTests.Action(1));
        switch(mutation) {
            case "user":actor=actor with{UserId=Guid.NewGuid()};break;
            case "target":actor=actor with{TargetOrganizationId=Guid.NewGuid(),ActorOrganizationId=Guid.NewGuid()};break;
            case "draft":f.Definition.ConcurrencyToken=Guid.NewGuid();await f.Db.SaveChangesAsync();break;
            case "connection":f.Connection.Status="Retired";await f.Db.SaveChangesAsync();break;
            case "expiry":f.Clock.Now=original.Context.ExpiresAtUtc;break;
            case "token":body=body with{ExpectedConcurrencyToken=Guid.NewGuid()};break;
            case "host":body=body with{Action=body.Action with{ActionType="browser.navigate",InputsJson="{\"url\":\"https://foreign.example.test\"}"}};break;
        }
        await Assert.ThrowsAnyAsync<Exception>(()=>f.Service.QueueLiveAsync(original.SessionId,body,actor,new Protector(),default));
        Assert.Empty(await f.Db.Set<Row>().ToArrayAsync());
    }
    [Fact]
    public async Task Live_session_rejects_manual_receipts_and_completion_with_unsettled_native_work()
    {
        await using var f=await ArtimationRecorderTenantServiceTests.Fixture.CreateAsync();var original=await f.Service.StartAsync(f.Command);
        original=await f.Service.EnableLiveAsync(original.SessionId,original.ConcurrencyToken,f.Actor,default);
        await Assert.ThrowsAsync<ArtimationValidationException>(()=>f.Service.AppendAsync(original.SessionId,original.ConcurrencyToken,ArtimationRecorderTenantServiceTests.Action(1),f.Actor));
        await f.Service.QueueLiveAsync(original.SessionId,new(original.ConcurrencyToken,ArtimationRecorderTenantServiceTests.Action(1)),f.Actor,new Protector(),default);
        await Assert.ThrowsAnyAsync<Exception>(()=>f.Service.CompleteAsync(original.SessionId,original.ConcurrencyToken,f.Actor));
        var current=await f.Service.GetAsync(original.SessionId,f.Actor);
        await f.Service.CancelAsync(original.SessionId,current.ConcurrencyToken,f.Actor);
        Assert.Null((await f.Db.Set<Row>().SingleAsync()).ProtectedVariablesJson);
    }
    [Theory]
    [InlineData("{}")] [InlineData("{\"other\":\"sample\"}")] [InlineData("{\"name\":1}")] [InlineData("{\"name\":\"sample\",\"other\":\"value\"}")]
    public void Fill_requires_exact_private_variable_binding(string values)
    {
        var action=new ArtimationRecordedAction(Guid.NewGuid(),1,"browser.fill","{\"selector\":\"#name\",\"value\":{\"$ref\":\"variables.name\"}}");
        Assert.Throws<ArtimationValidationException>(()=>ArtimationLiveRecordingRules.NormalizeVariables(action,values));
    }
}