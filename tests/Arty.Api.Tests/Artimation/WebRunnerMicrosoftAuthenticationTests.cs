using System.Text.Json;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Workflow;
using Arty.Artimation.WebRunner;
using Microsoft.Playwright;
namespace Arty.Api.Tests.Artimation;
public sealed class WebRunnerMicrosoftAuthenticationTests
{
    [Theory]
    [InlineData("target")][InlineData("actor")][InlineData("attempt")][InlineData("runner")][InlineData("assessment")]
    [InlineData("recipe")][InlineData("version")][InlineData("connection")][InlineData("directory")]
    [InlineData("cloud")][InlineData("expiry")][InlineData("fingerprint")][InlineData("hosts")]
    public void Authentication_binding_rejects_foreign_incomplete_or_changed_authority(string cause)
    {
        var request=Request();var binding=Binding(request);
        binding=cause switch {"target"=>binding with{TargetOrganizationId=Guid.NewGuid()},"actor"=>binding with{ActorOrganizationId=Guid.NewGuid()},
            "attempt"=>binding with{AttemptId=Guid.NewGuid()},"runner"=>binding with{RunnerInstanceId=Guid.NewGuid()},"assessment"=>binding with{AssessmentId=Guid.NewGuid()},
            "recipe"=>binding with{RecipeDefinitionId=Guid.NewGuid()},"version"=>binding with{RecipeVersionId=Guid.NewGuid()},
            "connection"=>binding with{ConnectionVersionId=Guid.Empty},"directory"=>binding with{DirectoryTenantId=Guid.Empty},
            "cloud"=>binding with{CloudEnvironment="Unsupported"},"expiry"=>binding with{NotAfterUtc=DateTime.UtcNow.AddSeconds(-1)},_=>binding};
        if(cause=="hosts")request=request with{AllowedHosts=[WebMicrosoftAuthenticationRules.AuthorityHost]};
        binding=binding with{BindingFingerprint=cause=="fingerprint"?new string('0',64):WebMicrosoftAuthenticationRules.Fingerprint(binding)};
        Assert.Throws<WebRunnerValidationException>(()=>WebMicrosoftAuthenticationRules.Require(binding,request));
    }
    [Theory]
    [InlineData("correct",true)][InlineData("wrong",false)][InlineData("ambiguous",false)][InlineData("hidden",false)]
    [InlineData("frame-password",false)][InlineData("popup-password",false)][InlineData("password",false)][InlineData("unscoped",false)][InlineData("authentication-host",false)]
    public async Task Readiness_requires_a_unique_visible_Tenant_ID_field_and_never_reads_credentials(string cause,bool expected)
    {
        using var playwright=await Playwright.CreateAsync();await using var browser=await playwright.Chromium.LaunchAsync(new(){Headless=true});
        await using var context=await browser.NewContextAsync();var page=await context.NewPageAsync();var request=Request();var binding=Binding(request);
        var proof=$"<section><span>Tenant ID</span><span>{binding.DirectoryTenantId:D}</span></section>";
        var html=cause switch {"wrong"=>"<section><span>Tenant ID</span><span>Wrong directory</span></section>","ambiguous"=>proof+proof,
            "frame-password"=>proof+"<iframe srcdoc=\"&lt;input type=&apos;password&apos;&gt;\"></iframe>", "hidden"=>$"<section hidden><span>Tenant ID</span><span>{binding.DirectoryTenantId:D}</span></section>",
            "password"=>proof+"<input type='password' value='test-only-private-do-not-read'>", "unscoped"=>$"<div>Tenant ID</div><aside>{binding.DirectoryTenantId:D}</aside>",_=>proof};
        await page.RouteAsync("**/*",route=>route.FulfillAsync(new(){ContentType="text/html",Body=html}));
        await page.GotoAsync(cause=="authentication-host"?"https://login.microsoftonline.com/test-only":WebMicrosoftAuthenticationRules.Overview(binding).AbsoluteUri);
        if (cause == "popup-password") { var popup = await context.NewPageAsync(); await popup.SetContentAsync("<input type='password'>"); }
        Assert.Equal(expected,await PlaywrightMicrosoftAuthentication.IsReadyAsync(page,binding,CancellationToken.None));
    }
    [Fact]
    public async Task Human_checkpoint_waits_for_directory_proof_and_retains_only_an_empty_receipt()
    {
        using var playwright=await Playwright.CreateAsync();await using var browser=await playwright.Chromium.LaunchAsync(new(){Headless=true});
        await using var context=await browser.NewContextAsync();var page=await context.NewPageAsync();var request=Request();var binding=Binding(request);
        var proof=$"<section><span>Tenant ID</span><span>{binding.DirectoryTenantId:D}</span></section>";
        await page.RouteAsync("**/*",route=>route.FulfillAsync(new(){ContentType="text/html",Body="<input type='password' value='test-only-private-do-not-read'><button id='human'>Complete human sign-in</button><script>document.querySelector('#human').onclick=()=>document.body.innerHTML="+JsonSerializer.Serialize(proof)+"</script>"}));
        request=request with{MicrosoftAuthentication=binding};await using var session=new PlaywrightWorkflowSession(page,allowInteractiveAuthentication:true);
        var work=session.ExecuteAsync(request);await page.GetByRole(AriaRole.Button,new(){Name="Complete human sign-in",Exact=true}).WaitForAsync();
        Assert.False(work.IsCompleted);await page.GetByRole(AriaRole.Button,new(){Name="Complete human sign-in",Exact=true}).ClickAsync();
        var result=await work.WaitAsync(TimeSpan.FromSeconds(5));Assert.True(result.Succeeded,result.FailureMessage);Assert.Equal("{}",result.OutputsJson);Assert.Null(result.CapturedOutputs);
        Assert.DoesNotContain("test-only-private",JsonSerializer.Serialize(result));
        var next=request with{InvocationId=Guid.NewGuid(),InvocationConcurrencyToken=Guid.NewGuid(),ActionType="browser.assert-text",InputsJson=JsonSerializer.Serialize(new{selector="section span:first-child",text="Tenant ID"})};
        Assert.True((await session.ExecuteAsync(next)).Succeeded);
        var changed=binding with{DirectoryTenantId=Guid.NewGuid()};changed=changed with{BindingFingerprint=WebMicrosoftAuthenticationRules.Fingerprint(changed)};
        Assert.False((await session.ExecuteAsync(next with{MicrosoftAuthentication=changed})).Succeeded);
        Assert.False((await session.ExecuteAsync(next with{MicrosoftAuthentication=null})).Succeeded);
    }
    [Fact]
    public async Task Human_checkpoint_version_two_opens_the_validated_Microsoft_destination_after_target_proof()
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        var request = Request() with
        {
            ActionVersion = 2,
            InputsJson = JsonSerializer.Serialize(new
            {
                destination = "https://entra.microsoft.com/",
                continueWhen = "Microsoft sign-in completes and the destination opens"
            })
        };
        var binding = Binding(request);
        request = request with { MicrosoftAuthentication = binding };
        var proof = $"<section><span>Tenant ID</span><span>{binding.DirectoryTenantId:D}</span></section>";
        await page.RouteAsync("**/*", route => route.FulfillAsync(new() { ContentType = "text/html", Body = proof }));
        await using var session = new PlaywrightWorkflowSession(page, allowInteractiveAuthentication: true);

        var result = await session.ExecuteAsync(request);

        Assert.True(result.Succeeded, result.FailureMessage);
        Assert.Equal("https://entra.microsoft.com/", page.Url);
        Assert.Equal("{}", result.OutputsJson);
    }
    [Fact]
    public async Task Human_checkpoint_uses_the_admitted_action_deadline_instead_of_the_page_navigation_default()
    {
        using var playwright=await Playwright.CreateAsync();await using var browser=await playwright.Chromium.LaunchAsync(new(){Headless=true});
        await using var context=await browser.NewContextAsync();var page=await context.NewPageAsync();page.SetDefaultNavigationTimeout(25);
        var request=Request();var binding=Binding(request);request=request with{MicrosoftAuthentication=binding};
        await page.RouteAsync("**/*",async route=>{await Task.Delay(100);await route.FulfillAsync(new(){ContentType="text/html",Body=$"<section><span>Tenant ID</span><span>{binding.DirectoryTenantId:D}</span></section>"});});
        await using var session=new PlaywrightWorkflowSession(page,allowInteractiveAuthentication:true);
        var result=await session.ExecuteAsync(request);Assert.True(result.Succeeded,result.FailureMessage);Assert.Equal("{}",result.OutputsJson);
    }
    [Theory]
    [InlineData("missing")][InlineData("disabled")][InlineData("identity-input")][InlineData("action-before-auth")]
    public async Task Missing_admission_opt_in_or_untrusted_inputs_cannot_open_or_use_an_authenticated_browser(string cause)
    {
        using var playwright=await Playwright.CreateAsync();await using var browser=await playwright.Chromium.LaunchAsync(new(){Headless=true});
        await using var context=await browser.NewContextAsync();var page=await context.NewPageAsync();var request=Request();
        request=request with{MicrosoftAuthentication=cause=="missing"?null:Binding(request),InputsJson=cause=="identity-input"?"{\"directoryTenantId\":\"untrusted\"}":"{}",ActionType=cause=="action-before-auth"?"browser.screenshot":request.ActionType};
        await using var session=new PlaywrightWorkflowSession(page,allowInteractiveAuthentication:cause!="disabled");
        var result=await session.ExecuteAsync(request);Assert.False(result.Succeeded);Assert.Null(result.CapturedOutputs);Assert.Equal("about:blank",page.Url);
        Assert.Equal(ArtimationNativeActionFailureCodes.SessionMismatch,result.FailureCode);
    }
    [Fact]
    public async Task Cancellation_closes_the_pending_browser_and_cannot_resume_a_later_invocation()
    {
        using var playwright=await Playwright.CreateAsync();await using var browser=await playwright.Chromium.LaunchAsync(new(){Headless=true});
        await using var context=await browser.NewContextAsync();var page=await context.NewPageAsync();var request=Request();request=request with{MicrosoftAuthentication=Binding(request)};
        await page.RouteAsync("**/*",route=>route.FulfillAsync(new(){ContentType="text/html",Body="<p>Human sign-in required</p>"}));
        await using var session=new PlaywrightWorkflowSession(page,allowInteractiveAuthentication:true);using var stop=new CancellationTokenSource();
        var work=session.ExecuteAsync(request,stop.Token);await page.GetByText("Human sign-in required",new(){Exact=true}).WaitForAsync();stop.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>work);Assert.True(page.IsClosed);
        await Assert.ThrowsAsync<ObjectDisposedException>(()=>session.ExecuteAsync(request));
    }
    [Fact]
    public async Task A_preexisting_noninteractive_session_cannot_gain_authentication_authority()
    {
        using var playwright=await Playwright.CreateAsync();await using var browser=await playwright.Chromium.LaunchAsync(new(){Headless=true});
        await using var context=await browser.NewContextAsync();var page=await context.NewPageAsync();var request=Request();
        await page.SetContentAsync("<p id='ready'>Ready</p>");
        await using var session=new PlaywrightWorkflowSession(page,allowInteractiveAuthentication:true);
        Assert.True((await session.ExecuteAsync(request with{ActionType="browser.assert-text",InputsJson="{\"selector\":\"#ready\",\"text\":\"Ready\"}"})).Succeeded);
        var upgraded=await session.ExecuteAsync(request with{MicrosoftAuthentication=Binding(request)});
        Assert.False(upgraded.Succeeded);Assert.Equal(ArtimationNativeActionFailureCodes.SessionMismatch,upgraded.FailureCode);
        Assert.Equal("about:blank",page.Url);
    }
    [Fact]
    public async Task Authoring_step_tests_authenticate_with_the_exact_admitted_connection_before_the_selected_step()
    {
        using var playwright=await Playwright.CreateAsync();await using var browser=await playwright.Chromium.LaunchAsync(new(){Headless=true});
        await using var context=await browser.NewContextAsync();var page=await context.NewPageAsync();
        var request=ArtimationNativePurposeTests.Authoring(Request());var binding=Binding(request);
        request=request with{MicrosoftAuthentication=binding,ActionType="browser.assert-text",InputsJson="{\"selector\":\"section span:first-child\",\"text\":\"Tenant ID\"}"};
        await page.RouteAsync("**/*",route=>route.FulfillAsync(new(){ContentType="text/html",Body=$"<section><span>Tenant ID</span><span>{binding.DirectoryTenantId:D}</span></section>"}));
        await using var session=new PlaywrightWorkflowSession(page,allowInteractiveAuthentication:true);
        var result=await session.ExecuteAsync(request);Assert.True(result.Succeeded,result.FailureMessage);Assert.Equal("{}",result.OutputsJson);
        Assert.Equal(WebMicrosoftAuthenticationRules.Overview(binding).AbsoluteUri,page.Url);
    }
    [Fact]
    public async Task Redirecting_to_authentication_cannot_return_url_outputs_or_capture_login_screens()
    {
        using var playwright=await Playwright.CreateAsync();await using var browser=await playwright.Chromium.LaunchAsync(new(){Headless=true});
        await using var context=await browser.NewContextAsync();var page=await context.NewPageAsync();var request=Request();var binding=Binding(request);
        request=request with{MicrosoftAuthentication=binding};
        await page.RouteAsync("**/*",route=>route.FulfillAsync(new(){ContentType="text/html",Body=$"<section><span>Tenant ID</span><span>{binding.DirectoryTenantId:D}</span></section>"}));
        await using var session=new PlaywrightWorkflowSession(page,allowInteractiveAuthentication:true);Assert.True((await session.ExecuteAsync(request)).Succeeded);
        await page.GotoAsync("https://login.microsoftonline.com/test-only-private-auth-state");
        var result=await session.ExecuteAsync(request with{ActionType="browser.screenshot",InputsJson="{}"});
        Assert.False(result.Succeeded);Assert.Null(result.CapturedOutputs);Assert.DoesNotContain("test-only-private",JsonSerializer.Serialize(result));
        await Assert.ThrowsAsync<WebRunnerOutputValidationException>(()=>PlaywrightMicrosoftAuthentication.RequireNotAuthenticationScreenAsync(page,CancellationToken.None));
    }
    [Fact]
    public async Task Disposing_an_attempt_destroys_its_authenticated_browser_context()
    {
        using var playwright=await Playwright.CreateAsync();
        await using var browser=await playwright.Chromium.LaunchAsync(new(){Headless=true});
        var context=await browser.NewContextAsync();var page=await context.NewPageAsync();
        await page.RouteAsync("**/*",route=>route.FulfillAsync(new(){ContentType="text/html",Body="<main>isolated session</main>"}));
        await page.GotoAsync("https://session.example.test/");
        await context.AddCookiesAsync([new(){Name="arty_session",Value="attempt-only",Domain="session.example.test",Path="/",HttpOnly=true,Secure=true}]);
        await page.EvaluateAsync("localStorage.setItem('arty-session','attempt-only')");
        var session=new PlaywrightWorkflowSession(page);

        await session.DisposeAsync();

        await Assert.ThrowsAnyAsync<PlaywrightException>(()=>context.CookiesAsync());
        await using var fresh=await browser.NewContextAsync();var freshPage=await fresh.NewPageAsync();
        await freshPage.RouteAsync("**/*",route=>route.FulfillAsync(new(){ContentType="text/html",Body="<main>fresh session</main>"}));
        await freshPage.GotoAsync("https://session.example.test/");
        Assert.Empty(await fresh.CookiesAsync());
        Assert.Null(await freshPage.EvaluateAsync<string?>("localStorage.getItem('arty-session')"));
    }
    [Fact]
    public void Interactive_runner_opt_in_is_explicit_and_isolated_to_one_Web_target()
    {
        var options=new Arty.Infrastructure.Artimation.Runner.ArtimationRunnerHostOptions("https://api.example.test/",Guid.NewGuid(),"Web","1.0.0",new string('a',64),[Guid.NewGuid()]);
        Assert.False(options.AllowInteractiveMicrosoftAuthentication);
        Assert.DoesNotContain("allowInteractiveMicrosoftAuthentication",JsonSerializer.Serialize(options,new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        Assert.True((options with{AllowInteractiveMicrosoftAuthentication=true}).Validate().AllowInteractiveMicrosoftAuthentication);
        Assert.Throws<Arty.Infrastructure.Artimation.Runner.ArtimationRunnerHostException>(()=>(options with{AllowInteractiveMicrosoftAuthentication=true,TargetOrganizationIds=[Guid.NewGuid(),Guid.NewGuid()]}).Validate());
        Assert.Throws<Arty.Infrastructure.Artimation.Runner.ArtimationRunnerHostException>(()=>(options with{AllowInteractiveMicrosoftAuthentication=true,RunnerType="Windows",TargetMachineId=Guid.NewGuid()}).Validate());
    }
    [Theory]
    [InlineData("correct", true)][InlineData("wrong", false)][InlineData("foreign-origin", false)]
    [InlineData("not-admitted", false)][InlineData("duplicate", false)][InlineData("hidden", false)]
    [InlineData("unscoped", false)][InlineData("password", false)]
    public async Task Framed_directory_proof_requires_unique_visible_exact_identity_on_finite_admitted_Microsoft_hosts(string cause, bool expected)
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync(); var binding = Binding(Request());
        var frameHost = cause == "foreign-origin" ? "foreign.example.test" : WebMicrosoftAuthenticationRules.PortalFrameHosts[1];
        var proof = cause == "unscoped" ? $"<div>Tenant ID</div><aside>{binding.DirectoryTenantId:D}</aside>" :
            $"<section><label>Tenant ID</label><div><span>{(cause == "wrong" ? Guid.NewGuid() : binding.DirectoryTenantId):D}</span></div></section>";
        if (cause == "password") proof += "<input type='password' value='private-test-value-never-read'>";
        var main = $"<iframe id='proof' {(cause == "hidden" ? "hidden" : "")} src='https://{frameHost}/proof'></iframe>";
        if (cause == "duplicate") main += $"<iframe src='https://{frameHost}/proof'></iframe>";
        await page.RouteAsync("**/*", route => route.FulfillAsync(new() { ContentType = "text/html", Body = new Uri(route.Request.Url).Host == WebMicrosoftAuthenticationRules.PortalHost ? main : proof }));
        await page.GotoAsync(WebMicrosoftAuthenticationRules.Overview(binding).AbsoluteUri);
        var hosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { WebMicrosoftAuthenticationRules.PortalHost };
        if (cause != "not-admitted") hosts.Add(frameHost);
        Assert.Equal(expected, await PlaywrightMicrosoftAuthentication.IsReadyAsync(page, binding, CancellationToken.None, hosts));
    }
    private static ArtimationNativeActionRequest Request()=>new(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),
        Guid.NewGuid(),Guid.NewGuid(),null,Guid.NewGuid(),Guid.NewGuid(),WebMicrosoftAuthenticationRules.ActionType,1,"{}",10,DateTime.UtcNow.AddSeconds(15),
        [WebMicrosoftAuthenticationRules.PortalHost,WebMicrosoftAuthenticationRules.AuthorityHost],[],[]);
    private static WebMicrosoftAuthenticationBinding Binding(ArtimationNativeActionRequest request)
    {
        var value=new WebMicrosoftAuthenticationBinding(request.ExecutionId,request.AttemptId,request.RunnerInstanceId,request.ActorOrganizationId,request.TargetOrganizationId,
            request.AssessmentId,request.ArtimationDefinitionId,request.ArtimationVersionId,request.AuthoringTest?.ConnectionId??Guid.NewGuid(),request.AuthoringTest?.ConnectionVersionId??Guid.NewGuid(),request.AuthoringTest?.ConnectionFingerprint??new string('a',64),Guid.NewGuid(),Guid.NewGuid(),"Commercial",request.AuthoringTest?.AdmittedNotAfterUtc??request.NotAfterUtc,"");
        return value with{BindingFingerprint=WebMicrosoftAuthenticationRules.Fingerprint(value)};
    }
}
