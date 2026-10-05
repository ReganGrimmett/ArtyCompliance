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
    [InlineData("password",false)][InlineData("unscoped",false)][InlineData("authentication-host",false)]
    public async Task Readiness_requires_a_unique_visible_Tenant_ID_field_and_never_reads_credentials(string cause,bool expected)
    {
        using var playwright=await Playwright.CreateAsync();await using var browser=await playwright.Chromium.LaunchAsync(new(){Headless=true});
        await using var context=await browser.NewContextAsync();var page=await context.NewPageAsync();var request=Request();var binding=Binding(request);
        var proof=$"<section><span>Tenant ID</span><span>{binding.DirectoryTenantId:D}</span></section>";
        var html=cause switch {"wrong"=>"<section><span>Tenant ID</span><span>Wrong directory</span></section>","ambiguous"=>proof+proof,
            "hidden"=>$"<section hidden><span>Tenant ID</span><span>{binding.DirectoryTenantId:D}</span></section>",
            "password"=>proof+"<input type='password' value='test-only-private-do-not-read'>", "unscoped"=>$"<div>Tenant ID</div><aside>{binding.DirectoryTenantId:D}</aside>",_=>proof};
        await page.RouteAsync("**/*",route=>route.FulfillAsync(new(){ContentType="text/html",Body=html}));
        await page.GotoAsync(cause=="authentication-host"?"https://login.microsoftonline.com/test-only":WebMicrosoftAuthenticationRules.Overview(binding).AbsoluteUri);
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
    private static ArtimationNativeActionRequest Request()=>new(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),
        Guid.NewGuid(),Guid.NewGuid(),null,Guid.NewGuid(),Guid.NewGuid(),WebMicrosoftAuthenticationRules.ActionType,1,"{}",10,DateTime.UtcNow.AddSeconds(15),
        [WebMicrosoftAuthenticationRules.PortalHost,WebMicrosoftAuthenticationRules.AuthorityHost],[],[]);
    private static WebMicrosoftAuthenticationBinding Binding(ArtimationNativeActionRequest request)
    {
        var value=new WebMicrosoftAuthenticationBinding(request.ExecutionId,request.AttemptId,request.RunnerInstanceId,request.ActorOrganizationId,request.TargetOrganizationId,
            request.AssessmentId,request.ArtimationDefinitionId,request.ArtimationVersionId,Guid.NewGuid(),Guid.NewGuid(),new string('a',64),Guid.NewGuid(),Guid.NewGuid(),"Commercial",request.NotAfterUtc,"");
        return value with{BindingFingerprint=WebMicrosoftAuthenticationRules.Fingerprint(value)};
    }
}