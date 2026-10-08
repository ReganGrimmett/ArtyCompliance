using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Workflow;
using Arty.Infrastructure.Artimation.Runner;
using Microsoft.Playwright;
namespace Arty.Artimation.WebRunner;
/// <summary>Fresh manual browser context, original 15-minute fence, masked authoring frames and governed action catalog.</summary>
public sealed class PlaywrightLiveRecordingSession:IArtimationLiveRecordingExecutor
{
    private readonly ArtimationRecordingContext _recording;
    private readonly WebRunnerNetworkPolicy _policy;
    private IPlaywright? _playwright;private IBrowser? _browser;private IBrowserContext? _context;private IPage? _page;private ICDPSession? _zoomSession;private int _pageZoomPercent=100;
    private readonly HashSet<Guid> _admitted=[];
    private readonly SemaphoreSlim _gate=new(1,1);
    public PlaywrightLiveRecordingSession(ArtimationRecordingContext context,WebRunnerNetworkPolicy? policy=null) {
        _recording=context;_policy=policy??new();ArtimationRecordingRules.ValidateContext(context,DateTime.UtcNow);
    }
    internal PlaywrightLiveRecordingSession(ArtimationRecordingContext context,IPage page,WebRunnerNetworkPolicy policy):this(context,policy){_page=page;_context=page.Context;}
    private async Task OpenAsync(CancellationToken ct)
    {
        if(_page is not null)return;
        _playwright=await Playwright.CreateAsync().WaitAsync(ct);
        _browser=await _playwright.Chromium.LaunchAsync(new(){Headless=true}).WaitAsync(ct);
        _context=await _browser.NewContextAsync(new(){AcceptDownloads=false,IgnoreHTTPSErrors=false,
            JavaScriptEnabled=true,Locale="en-US",TimezoneId="UTC",ServiceWorkers=ServiceWorkerPolicy.Block,ViewportSize=new(){Width=1440,Height=900}}).WaitAsync(ct);
        _context.SetDefaultTimeout(30000);_context.SetDefaultNavigationTimeout(30000);
        var hosts=WebRunnerRules.NormalizeAllowedHosts(_recording.AllowedHosts);
        await _context.RouteAsync("**/*",async route=> {
            if(await _policy.IsHttpRequestAllowedAsync(route.Request.Url,hosts,ct))await route.ContinueAsync();else await route.AbortAsync("blockedbyclient");
        });
        await _context.RouteWebSocketAsync("**/*",socket=> {
            if(_policy.IsWebSocketAllowedWithResolution(socket.Url,hosts,ct))socket.ConnectToServer();
            else _=socket.CloseAsync(new(){Code=1008,Reason="Blocked by Artimation network policy."});
        });
        _page=await _context.NewPageAsync().WaitAsync(ct);
        _context.Page+=(_,page)=> {if(page!=_page)_=page.CloseAsync();}; // No ungoverned popups.
        _page.Download+=(_,download)=>_=download.CancelAsync();
    }
    public async Task<byte[]?> ExecuteRecordingAsync(ArtimationLiveRecordingCommand command,CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try {
            ArtimationRecordingRules.ValidateContext(_recording,DateTime.UtcNow);
            if(command.CommandId!=command.Action.ClientEventId||command.ExpectedRecordingConcurrencyToken==Guid.Empty||!_admitted.Add(command.CommandId))throw ArtimationLiveRecordingRules.Invalid();
            var normalized=ArtimationRecordingRules.NormalizeInputs(_recording,command.Action);
            var values=ArtimationLiveRecordingRules.NormalizeVariables(command.Action,command.VariablesJson);
            using var deadline=CancellationTokenSource.CreateLinkedTokenSource(ct);
            deadline.CancelAfter(new[]{TimeSpan.FromSeconds(30),_recording.ExpiresAtUtc-DateTime.UtcNow}.Min());
            await OpenAsync(deadline.Token);var page=_page!;var allowedHosts=WebRunnerRules.NormalizeAllowedHosts(_recording.AllowedHosts);
            using var cancel=deadline.Token.Register(()=>{_=page.CloseAsync();});
            using var inputs=JsonDocument.Parse(normalized);
            string Text(string name)=>inputs.RootElement.GetProperty(name).GetString()!;
            string? Optional(string name)=>inputs.RootElement.TryGetProperty(name,out var property)&&property.ValueKind==JsonValueKind.String&&!string.IsNullOrWhiteSpace(property.GetString())?property.GetString():null;
            var semantic=ArtimationWorkflowActionCatalog.IsSemanticBrowserAction(command.Action.ActionType,command.Action.ActionVersion);
            var interaction=semantic?null:WebRunnerInteractionRules.FromWorkflowInputs(command.Action.ActionType,inputs.RootElement);
            if(interaction is not null)await PlaywrightWebInteractions.TryExecuteAsync(page,interaction,deadline.Token);
            else switch(command.Action.ActionType) {
                case "browser.navigate":
                    var destination=command.Action.ActionVersion==2?Destination(Text("destination")):Text("url");
                    if(!await _policy.IsHttpRequestAllowedAsync(destination,WebRunnerRules.NormalizeAllowedHosts(_recording.AllowedHosts),deadline.Token))throw ArtimationLiveRecordingRules.Invalid();
                    await page.GotoAsync(destination,new(){WaitUntil=WaitUntilState.DOMContentLoaded}).WaitAsync(deadline.Token);break;
                case "browser.click" when semantic:await (await PlaywrightSemanticLocator.ResolveAsync(page,allowedHosts,Text("target"),Optional("area"),deadline.Token,selection:Optional("selection"))).ClickAsync().WaitAsync(deadline.Token);break;
                case "browser.click":await page.Locator(Text("selector")).ClickAsync().WaitAsync(deadline.Token);break;
                case "browser.conditional-access.open-setting" when command.Action.ActionVersion==ArtimationConditionalAccessNavigationRules.GuidedVersion:
                    _=await PlaywrightConditionalAccessNavigator.NavigateAsync(page,allowedHosts,ArtimationConditionalAccessNavigationRules.Parse(inputs.RootElement),deadline.Token);break;
                case "browser.conditional-access.open-setting":await (await PlaywrightSemanticLocator.ResolveConditionalAccessSettingAsync(page,allowedHosts,Text("setting"),deadline.Token)).ClickAsync().WaitAsync(deadline.Token);break;
                case "browser.page-zoom":
                    if(!inputs.RootElement.TryGetProperty("zoomLevel",out var zoom)||!zoom.TryGetInt32(out var zoomLevel))throw ArtimationLiveRecordingRules.Invalid();
                    var zoomResult=await PlaywrightPageZoom.ApplyAsync(page,_zoomSession,zoomLevel,deadline.Token);_zoomSession=zoomResult.Session;_pageZoomPercent=zoomResult.AppliedPercent;break;
                case "browser.wait" when semantic:
                case "browser.find":_=await PlaywrightSemanticLocator.ResolveAsync(page,allowedHosts,Text("target"),Optional("area"),deadline.Token);break;
                case "browser.wait":await page.Locator(Text("selector")).WaitForAsync(new(){State=WaitForSelectorState.Visible}).WaitAsync(deadline.Token);break;
                case "browser.select-option" when semantic:await (await PlaywrightSemanticLocator.ResolveFieldAsync(page,allowedHosts,Text("field"),Optional("area"),deadline.Token)).SelectOptionAsync(new SelectOptionValue{Label=Text("option")}).WaitAsync(deadline.Token);break;
                case "browser.assert-checked" when semantic:
                    var control=await PlaywrightSemanticLocator.ResolveFieldAsync(page,allowedHosts,Text("control"),Optional("area"),deadline.Token);
                    var expected=!string.Equals(Optional("state"),"Not selected",StringComparison.Ordinal);
                    if(await control.IsCheckedAsync().WaitAsync(deadline.Token)!=expected)throw new PlaywrightSemanticTargetException($"'{Text("control")}' does not have the expected selection state.");
                    break;
                case "browser.select-option":await page.Locator(Text("selector")).SelectOptionAsync(Text("value")).WaitAsync(deadline.Token);break;
                case "browser.fill":
                    var locator=semantic?await PlaywrightSemanticLocator.ResolveFieldAsync(page,allowedHosts,Text("field"),Optional("area"),deadline.Token):page.Locator(Text("selector"));
                    var type=await locator.GetAttributeAsync("type").WaitAsync(deadline.Token);
                    if(string.Equals(type,"password",StringComparison.OrdinalIgnoreCase)||await locator.Locator("xpath=ancestor-or-self::*[@data-arty-sensitive]").CountAsync().WaitAsync(deadline.Token)>0)
                        throw ArtimationLiveRecordingRules.Invalid();
                    using(var variables=JsonDocument.Parse(values)) {
                        var name=ArtimationRecordingRules.FillVariable(inputs.RootElement.GetProperty("value"));
                        await locator.FillAsync(variables.RootElement.GetProperty(name).GetString()!).WaitAsync(deadline.Token);
                    }
                    break;
                default:throw ArtimationLiveRecordingRules.Invalid();
            }
            deadline.Token.ThrowIfCancellationRequested();
            var capture=await new PlaywrightReferenceImageCapture(_policy).CaptureAsync(page,_recording,$"recorded-{command.Action.Sequence}",deadline.Token);
            if(_pageZoomPercent!=100){var restored=await PlaywrightPageZoom.ApplyAsync(page,_zoomSession,_pageZoomPercent,deadline.Token);_zoomSession=restored.Session;}
            return capture.Content;
        }catch(OperationCanceledException){if(_page is not null)await _page.CloseAsync();throw;}
        finally{_gate.Release();}
    }
    private static string Destination(string value)=>string.Equals(value,"Microsoft Entra",StringComparison.OrdinalIgnoreCase)?"https://entra.microsoft.com/":value;
    public async ValueTask DisposeAsync() {
        try{if(_context is not null)await _context.CloseAsync();}finally{try{if(_browser is not null)await _browser.CloseAsync();}finally{_playwright?.Dispose();_gate.Dispose();}}
    }
}
