using System.Net;
using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Arty.Artimation.WebRunner;
using Microsoft.Playwright;
namespace Arty.Api.Tests.Artimation;
public sealed class PlaywrightLiveRecordingTests
{
    private sealed class Dns(bool denied=false):IWebRunnerDnsResolver {
        public Task<IPAddress[]> ResolveAsync(string host,CancellationToken ct=default)=>Task.FromResult(new[]{denied?IPAddress.Loopback:IPAddress.Parse("8.8.8.8")});
    }
    private sealed class Fixture:IAsyncDisposable {
        internal required IPlaywright Playwright;internal required IBrowser Browser;internal required IPage Page;internal required ArtimationRecordingContext Context;
        internal static async Task<Fixture> CreateAsync() {
            var playwright=await Microsoft.Playwright.Playwright.CreateAsync();var browser=await playwright.Chromium.LaunchAsync(new(){Headless=true});
            var context=await browser.NewContextAsync(new(){AcceptDownloads=false,ServiceWorkers=ServiceWorkerPolicy.Block,ViewportSize=new(){Width=800,Height=600}});
            var page=await context.NewPageAsync();await page.RouteAsync("**/*",route=>route.FulfillAsync(new(){ContentType="text/html",Body="<label for='name'>Policy name</label><input id='name'><input id='password' type='password'><div data-arty-sensitive><input id='sensitive'></div><section aria-label='Conditional Access'><button id='click' onclick='this.dataset.clicked=\"yes\"'>Policies</button><label id='users-setting'>Users</label><span role='button' tabindex='0' aria-labelledby='users-setting current-users' onclick='this.dataset.opened=\"yes\"'>Current assignment wording</span><label for='grant'>Grant control</label><select id='grant'><option>Block access</option><option>Require multifactor authentication</option></select><p>Require MFA</p></section>"}));
            await page.GotoAsync("https://portal.example.test/");var owner=Guid.NewGuid();var now=DateTime.UtcNow;
            return new(){Playwright=playwright,Browser=browser,Page=page,Context=new(Guid.NewGuid(),Guid.NewGuid(),owner,owner,owner,Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),new('a',64),"portal","Commercial",["portal.example.test"],now,now.AddMinutes(15))};
        }
        public async ValueTask DisposeAsync(){await Browser.DisposeAsync();Playwright.Dispose();}
    }
    private static ArtimationLiveRecordingCommand Command(string type,object inputs,string variables="{}",int sequence=1,int version=1) {
        var id=Guid.NewGuid();return new(id,Guid.NewGuid(),new(id,sequence,type,JsonSerializer.Serialize(inputs),version),variables);
    }
    [Fact]
    public async Task Semantic_recording_executes_visible_intent_without_authored_locators() {
        await using var f=await Fixture.CreateAsync();await using var recorder=new PlaywrightLiveRecordingSession(f.Context,f.Page,new(new Dns()));
        var fill=Command("browser.fill",new{field="Policy name",value=new Dictionary<string,string>{{"$ref","variables.policyName"}}},"{\"policyName\":\"Require MFA\"}",version:3);
        Assert.NotNull(await recorder.ExecuteRecordingAsync(fill,default));
        Assert.Equal("Require MFA",await f.Page.GetByLabel("Policy name").InputValueAsync());
        Assert.NotNull(await recorder.ExecuteRecordingAsync(Command("browser.click",new{target="Policies",area="Conditional Access"},sequence:2,version:3),default));
        Assert.Equal("yes",await f.Page.GetByRole(AriaRole.Button,new(){Name="Policies",Exact=true}).GetAttributeAsync("data-clicked"));
        Assert.NotNull(await recorder.ExecuteRecordingAsync(Command("browser.conditional-access.open-setting",new{setting="Users"},sequence:3),default));
        Assert.Equal("yes",await f.Page.GetByText("Current assignment wording",new(){Exact=true}).GetAttributeAsync("data-opened"));
        Assert.NotNull(await recorder.ExecuteRecordingAsync(Command("browser.select-option",new{field="Grant control",option="Require multifactor authentication",area="Conditional Access"},sequence:4,version:3),default));
        Assert.Equal("Require multifactor authentication",await f.Page.GetByLabel("Grant control").InputValueAsync());
        Assert.NotNull(await recorder.ExecuteRecordingAsync(Command("browser.find",new{target="Require MFA",area="Conditional Access"},sequence:5),default));
        Assert.DoesNotContain("selector",fill.Action.InputsJson,StringComparison.OrdinalIgnoreCase);
    }
    [Fact]
    public async Task Page_Zoom_recording_applies_custom_percentage_and_reset() {
        await using var f=await Fixture.CreateAsync();await using var recorder=new PlaywrightLiveRecordingSession(f.Context,f.Page,new(new Dns()));
        Assert.NotNull(await recorder.ExecuteRecordingAsync(Command("browser.page-zoom",new{zoomLevel=80},version:1),default));
        Assert.Equal(1000,await f.Page.EvaluateAsync<int>("() => window.innerWidth"));
        Assert.NotNull(await recorder.ExecuteRecordingAsync(Command("browser.page-zoom",new{zoomLevel=100},sequence:2,version:1),default));
        Assert.Equal(800,await f.Page.EvaluateAsync<int>("() => window.innerWidth"));
    }
    [Fact]
    public async Task Real_manual_browser_fills_named_variable_and_returns_masked_PNG_without_replaying_action() {
        await using var f=await Fixture.CreateAsync();await using var recorder=new PlaywrightLiveRecordingSession(f.Context,f.Page,new(new Dns()));
        var command=Command("browser.fill",new{selector="#name",value=new{ @ref="variables.name"}},"{\"name\":\"private sample\"}");
        command=command with{Action=command.Action with{InputsJson="{\"selector\":\"#name\",\"value\":{\"$ref\":\"variables.name\"}}"}};
        var first=await recorder.ExecuteRecordingAsync(command,default);Assert.Equal("private sample",await f.Page.Locator("#name").InputValueAsync());Assert.NotNull(first);
        await f.Page.Locator("#name").FillAsync("changed private sample");
        var second=await new PlaywrightReferenceImageCapture(new(new Dns())).CaptureAsync(f.Page,f.Context,"recorded-0001");Assert.Equal(first,second.Content);
        await Assert.ThrowsAsync<ArtimationValidationException>(()=>recorder.ExecuteRecordingAsync(command,default));
    }
    [Theory]
    [InlineData("#password")][InlineData("#sensitive")]
    public async Task Password_and_sensitive_fields_cannot_be_filled(string selector) {
        await using var f=await Fixture.CreateAsync();await using var recorder=new PlaywrightLiveRecordingSession(f.Context,f.Page,new(new Dns()));
        var command=Command("browser.fill",new{selector},"{\"name\":\"private sample\"}");
        command=command with{Action=command.Action with{InputsJson=JsonSerializer.Serialize(new Dictionary<string,object>{{"selector",selector},{"value",new Dictionary<string,string>{{"$ref","variables.name"}}}})}};
        await Assert.ThrowsAsync<ArtimationValidationException>(()=>recorder.ExecuteRecordingAsync(command,default));Assert.Equal("",await f.Page.Locator(selector).InputValueAsync());
    }
    [Fact]
    public async Task Unknown_wait_cancellation_closes_browser_before_another_effect() {
        await using var f=await Fixture.CreateAsync();await using var recorder=new PlaywrightLiveRecordingSession(f.Context,f.Page,new(new Dns()));
        using var stop=new CancellationTokenSource(200);await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>recorder.ExecuteRecordingAsync(Command("browser.wait",new{selector="#missing"}),stop.Token));
        for(var i=0;i<20&&!f.Page.IsClosed;i++)await Task.Delay(20);Assert.True(f.Page.IsClosed);
    }
    [Theory]
    [InlineData(false)][InlineData(true)]
    public async Task Destination_host_and_private_DNS_do_not_restrict_native_navigation(bool privateDns) {
        await using var f=await Fixture.CreateAsync();await using var recorder=new PlaywrightLiveRecordingSession(f.Context,f.Page,new(new Dns(privateDns)));
        var command=Command("browser.navigate",new{url=privateDns?"https://portal.example.test/":"https://foreign.example.test/"});
        Assert.NotNull(await recorder.ExecuteRecordingAsync(command,default));
        Assert.Equal(privateDns?"https://portal.example.test/":"https://foreign.example.test/",f.Page.Url);
    }
}
