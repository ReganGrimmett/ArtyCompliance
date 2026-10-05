using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Arty.Api.Data;
using Arty.Api.Data.Entities;
using Arty.Api.Data.Identity.Entities;
using Arty.Api.Data.Tenant.Artimation;
using Arty.Api.Services.Artimation;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using P=Arty.Application.Security.ArtyPermissions.Artimation;
namespace Arty.Api.Tests.Artimation;
[Collection(ArtimationRunnerSignedProgramCollection.Name)]
public sealed class ArtimationLiveRecorderRunnerTests
{
    private sealed class Fixture(ArtimationRunnerLeaseOperationSignedFixture original,ArtimationRecordingState state):IAsyncDisposable
    {
        internal ArtimationRunnerLeaseOperationSignedFixture Original=>original;
        internal ArtimationRecordingState State=>state;
        internal ArtimationLiveRecordingClaimRequest Claim=new(Guid.NewGuid(),original.Body.ProtocolVersion,original.Body.ApplicationVersion,original.Body.BuildSha256,Guid.NewGuid());
        internal ArtimationLiveRecordingLease? Lease;
        internal static async Task<Fixture> CreateAsync()
        {
            var f=await ArtimationRunnerLeaseOperationSignedFixture.CreateAsync(unclaimed:true);
            try {
                await using var scope=f.App.Services.CreateAsyncScope();var sp=scope.ServiceProvider;var central=sp.GetRequiredService<ArtyDbContext>();
                var runner=await central.ArtimationRunnerRegistrations.SingleAsync(x=>x.RunnerInstanceId==f.RunnerId);runner.RunnerType="Web";runner.ConcurrencyToken=Guid.NewGuid();
                var member=await central.OrganizationMemberships.SingleAsync();
                foreach(var name in new[]{P.Automation.Edit,P.Validation.Test}) {
                    var permission=new Permission{Name=name,Module="Artimation",Description="Synthetic recorder permission"};
                    central.AddRange(permission,new RolePermission{RoleId=member.RoleId,PermissionId=permission.Id});
                }
                await central.SaveChangesAsync();await using var db=f.OpenTenant();var binding=await db.ArtimationExecutionBindings.SingleAsync();
                var connectionVersion=await db.ArtimationConnectionVersions.SingleAsync(x=>x.Id==binding.ConnectionVersionId);
                var destinationHosts=JsonSerializer.Deserialize<string[]>(connectionVersion.ApprovedHostsJson)!;
                var recipes=new ArtimationRecipeTenantService(db,sp.GetRequiredService<IArtimationScriptContentProtector>());
                var created=await recipes.CreateAsync(new("live.recorder.test","Organization",f.Target,f.Target,f.Actor));
                var saved=await recipes.SaveAuthoringCheckpointAsync(f.Target,created.Id,created.ConcurrencyToken,new("Live recorder",null,2,"Web","microsoft.graph",
                    """{"graphVersion":2,"entryNodeId":"root","nodes":[{"id":"root","type":"action","actionType":"browser.navigate","actionVersion":1,"inputs":{"url":"https://graph.microsoft.com/"}}]}""",["Commercial"],destinationHosts),f.Actor);
                var service=new ArtimationRecorderTenantService(db);
                var recording=await service.StartAsync(new(Guid.NewGuid(),created.Id,saved.ConcurrencyToken,binding.ConnectionId,binding.ConnectionVersionId,f.Actor));
                recording=await service.EnableLiveAsync(recording.SessionId,recording.ConcurrencyToken,f.Actor,default);
                await service.QueueLiveAsync(recording.SessionId,new(recording.ConcurrencyToken,new(Guid.NewGuid(),1,"browser.navigate","{\"url\":\"https://graph.microsoft.com/\"}")),f.Actor,
                    sp.GetRequiredService<IArtimationScriptContentProtector>(),default);
                return new(f,recording);
            }catch{await f.DisposeAsync();throw;}
        }
        internal ArtimationLiveRecordingEnvelope Envelope=>new(Lease!.LeaseToken,Claim.ProtocolVersion,Claim.ApplicationVersion,Claim.BuildSha256);
        internal async Task<HttpResponseMessage> Post(string suffix,object? body=null,Guid? target=null,string? token=null)
        {
            using var request=new HttpRequestMessage(HttpMethod.Post,$"/api/artimation/runner/targets/{target??original.Target:D}/recordings/{suffix}"){Content=JsonContent.Create(body??Envelope)};
            request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token??original.Authentication.Token());return await original.Client.SendAsync(request);
        }
        internal string Path(string suffix)=>$"{state.SessionId:D}/{suffix}";
        internal async Task<ArtimationLiveRecordingLease> ClaimAsync() {
            using var response=await Post("claim",Claim);Assert.Equal(HttpStatusCode.OK,response.StatusCode);
            Lease=(await response.Content.ReadFromJsonAsync<ArtimationLiveRecordingLease>())!;return Lease;
        }
        public ValueTask DisposeAsync()=>original.DisposeAsync();
    }
    [Fact]
    public async Task Signed_claim_admits_once_settles_original_action_and_replays_receipt_without_reexecution()
    {
        await using var f=await Fixture.CreateAsync();var lease=await f.ClaimAsync();Assert.False(lease.IsReplay);
        using(var repeated=await f.Post("claim",f.Claim)) {Assert.Equal(HttpStatusCode.OK,repeated.StatusCode);Assert.True((await repeated.Content.ReadFromJsonAsync<ArtimationLiveRecordingLease>())!.IsReplay);}
        ArtimationLiveRecordingDelivery delivery;
        using(var next=await f.Post(f.Path("next"))) {Assert.Equal(HttpStatusCode.OK,next.StatusCode);delivery=(await next.Content.ReadFromJsonAsync<ArtimationLiveRecordingDelivery>())!;Assert.NotNull(delivery.Command);}
        using(var repeated=await f.Post(f.Path("next")))Assert.Equal(HttpStatusCode.Conflict,repeated.StatusCode);
        foreach(var replay in new[]{false,true}) {
            using var response=await f.Post(f.Path($"commands/{delivery.Command!.CommandId:D}/outcome"),new ArtimationLiveRecordingObservation(f.Envelope,true));
            Assert.Equal(HttpStatusCode.OK,response.StatusCode);Assert.Equal("Succeeded",(await response.Content.ReadFromJsonAsync<ArtimationLiveRecordingCommandState>())!.State);
        }
        await using var db=f.Original.OpenTenant();var recovered=await new ArtimationRecorderTenantService(db).GetAsync(f.State.SessionId,f.Original.Actor);
        Assert.Single(recovered.Snapshot.Entries);Assert.Single(await db.Set<Arty.Api.Data.Tenant.Entities.ArtimationLiveRecordingClaim>().ToArrayAsync());
        Assert.Null((await db.Set<Arty.Api.Data.Tenant.Entities.ArtimationLiveRecordingCommand>().SingleAsync()).ProtectedVariablesJson);
    }
    private sealed class PublicDns:Arty.Artimation.WebRunner.IWebRunnerDnsResolver {
        public Task<IPAddress[]> ResolveAsync(string host,CancellationToken ct=default)=>Task.FromResult(new[]{IPAddress.Parse("8.8.8.8")});
    }
    [Fact]
    public async Task Actual_Playwright_frame_crosses_signed_runner_transport_and_remains_private_to_original_owner()
    {
        await using var f=await Fixture.CreateAsync();var lease=await f.ClaimAsync();
        using var next=await f.Post(f.Path("next"));Assert.Equal(HttpStatusCode.OK,next.StatusCode);
        var command=(await next.Content.ReadFromJsonAsync<ArtimationLiveRecordingDelivery>())!.Command!;
        using var playwright=await Microsoft.Playwright.Playwright.CreateAsync();await using var browser=await playwright.Chromium.LaunchAsync(new(){Headless=true});
        var context=await browser.NewContextAsync(new(){AcceptDownloads=false,ServiceWorkers=Microsoft.Playwright.ServiceWorkerPolicy.Block,ViewportSize=new(){Width=800,Height=600}});
        var page=await context.NewPageAsync();await page.RouteAsync("**/*",route=>route.FulfillAsync(new(){ContentType="text/html",Body="<h1>Live authoring</h1><input value='synthetic private form'><input type='password' value='synthetic private password'>"}));
        await using var native=new Arty.Artimation.WebRunner.PlaywrightLiveRecordingSession(lease.Context,page,new(new PublicDns()));
        var png=await native.ExecuteRecordingAsync(command,default);Assert.NotNull(png);var frame=Convert.ToBase64String(png);
        using(var observe=await f.Post(f.Path($"commands/{command.CommandId:D}/outcome"),new ArtimationLiveRecordingObservation(f.Envelope,true,frame)))Assert.Equal(HttpStatusCode.OK,observe.StatusCode);
        using(var changed=await f.Post(f.Path($"commands/{command.CommandId:D}/outcome"),new ArtimationLiveRecordingObservation(f.Envelope,true,"different-frame")))Assert.Equal(HttpStatusCode.Conflict,changed.StatusCode);
        await using var scope=f.Original.App.Services.CreateAsyncScope();await using var db=f.Original.OpenTenant();
        var protector=scope.ServiceProvider.GetRequiredService<IArtimationScriptContentProtector>();var service=new ArtimationRecorderTenantService(db);
        Assert.Equal(frame,(await service.GetLiveAsync(f.State.SessionId,f.Original.Actor,protector,default))!.FrameBase64);
        var row=await db.Set<Arty.Api.Data.Tenant.Entities.ArtimationLiveRecordingCommand>().SingleAsync();Assert.NotNull(row.ProtectedFrameJson);Assert.DoesNotContain(frame,row.ProtectedFrameJson);
        await Assert.ThrowsAnyAsync<Exception>(()=>service.GetLiveAsync(f.State.SessionId,f.Original.Actor with{UserId=Guid.NewGuid()},protector,default));
        var current=await service.GetAsync(f.State.SessionId,f.Original.Actor);await service.CancelAsync(current.SessionId,current.ConcurrencyToken,f.Original.Actor);
        Assert.Null((await service.GetLiveAsync(f.State.SessionId,f.Original.Actor,protector,default))!.FrameBase64);Assert.Null(row.ProtectedFrameJson);
    }
    [Fact]
    public async Task Fresh_request_after_crash_cannot_reassign_original_browser_session_or_admitted_command()
    {
        await using var f=await Fixture.CreateAsync();await f.ClaimAsync();
        using var next=await f.Post(f.Path("next"));Assert.Equal(HttpStatusCode.OK,next.StatusCode);
        using var newRequest=await f.Post("claim",f.Claim with{RequestId=Guid.NewGuid()});Assert.Equal(HttpStatusCode.NoContent,newRequest.StatusCode);
        using var oldRequest=await f.Post("claim",f.Claim);Assert.Equal(HttpStatusCode.OK,oldRequest.StatusCode);Assert.True((await oldRequest.Content.ReadFromJsonAsync<ArtimationLiveRecordingLease>())!.IsReplay);
        using var oldNext=await f.Post(f.Path("next"));Assert.Equal(HttpStatusCode.Conflict,oldNext.StatusCode);
    }
    [Theory]
    [InlineData("target")][InlineData("lease")][InlineData("protocol")][InlineData("human")][InlineData("source")][InlineData("draft")][InlineData("permission")][InlineData("action-permission")][InlineData("workload")]
    public async Task Signed_live_handoff_fails_closed_for_wrong_or_revoked_authority(string mutation)
    {
        await using var f=await Fixture.CreateAsync();await f.ClaimAsync();var body=f.Envelope;Guid? target=null;string? token=null;
        switch(mutation) {
            case "target":target=Guid.NewGuid();break;
            case "lease":body=body with{LeaseToken=Guid.NewGuid()};break;
            case "protocol":body=body with{ProtocolVersion=999};break;
            case "human":token=f.Original.HumanToken;break;
            case "source":await f.Original.RevokeSourceAsync();break;
            case "draft":await using(var db=f.Original.OpenTenant()) {var root=await db.ArtimationDefinitions.SingleAsync(x=>x.Id==f.State.Context.RecipeDefinitionId);root.ConcurrencyToken=Guid.NewGuid();await db.SaveChangesAsync();}break;
            case "action-permission":
            case "permission":await using(var scope=f.Original.App.Services.CreateAsyncScope()) {var central=scope.ServiceProvider.GetRequiredService<ArtyDbContext>();var p=await central.Permissions.SingleAsync(x=>x.Name==(mutation=="permission"?P.Validation.Test:P.Collection.Collect));central.RemoveRange(await central.RolePermissions.Where(x=>x.PermissionId==p.Id).ToArrayAsync());await central.SaveChangesAsync();}break;
            case "workload":await f.Original.DisableWorkloadAsync();break;
        }
        using var response=await f.Post(f.Path("next"),body,target,token);Assert.True(response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized or HttpStatusCode.Conflict);
        await using var tenant=f.Original.OpenTenant();Assert.Empty((await new ArtimationRecorderTenantService(tenant).GetAsync(f.State.SessionId,f.Original.Actor)).Snapshot.Entries);
        Assert.Equal("Queued",(await tenant.Set<Arty.Api.Data.Tenant.Entities.ArtimationLiveRecordingCommand>().SingleAsync()).State);
    }
}