using System.Buffers.Binary;
using System.Text.Json;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Workflow;
using Arty.Artimation.WebRunner;
using Microsoft.Playwright;
namespace Arty.Api.Tests.Artimation;
public sealed class WebRunnerBoundedEvidenceTests
{
    [Fact]
    public async Task Element_capture_returns_only_the_unique_region_as_private_hashed_png()
    {
        using var playwright=await Playwright.CreateAsync();await using var browser=await playwright.Chromium.LaunchAsync(new(){Headless=true});
        await using var context=await browser.NewContextAsync(new(){ViewportSize=new(){Width=640,Height=480}});var page=await context.NewPageAsync();
        await page.SetContentAsync("<html><body><section id='proof' style='width:220px;height:100px;background:#fff'>Require MFA</section><aside>Unrelated tenant content</aside></body></html>");
        await using var session=new PlaywrightWorkflowSession(page);var result=await session.ExecuteAsync(Request("browser.screenshot",new{selector="#proof"}));
        Assert.True(result.Succeeded,result.FailureMessage);var capture=Assert.Single(result.CapturedOutputs!);
        Assert.Equal(220,BinaryPrimitives.ReadInt32BigEndian(capture.Content.AsSpan(16,4)));Assert.Equal(100,BinaryPrimitives.ReadInt32BigEndian(capture.Content.AsSpan(20,4)));
        Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(capture.Content)).ToLowerInvariant(),capture.Sha256Hex);
        Assert.DoesNotContain("Unrelated tenant content",JsonSerializer.Serialize(result));Assert.DoesNotContain(Convert.ToBase64String(capture.Content),JsonSerializer.Serialize(result));
    }
    [Theory]
    [InlineData("missing")][InlineData("ambiguous")][InlineData("hidden")][InlineData("password")][InlineData("full-page-region")]
    public async Task Invalid_or_authentication_region_never_returns_evidence_bytes(string cause)
    {
        using var playwright=await Playwright.CreateAsync();await using var browser=await playwright.Chromium.LaunchAsync(new(){Headless=true});
        await using var context=await browser.NewContextAsync();var page=await context.NewPageAsync();
        var html=cause switch{"missing"=>"<p>No proof</p>","ambiguous"=>"<section class='proof'>One</section><section class='proof'>Two</section>",
            "hidden"=>"<section class='proof' hidden>Hidden</section>","password"=>"<section class='proof'>Sign in</section><input type='password'>",_=>"<section class='proof'>Proof</section>"};
        await page.SetContentAsync(html);await using var session=new PlaywrightWorkflowSession(page);
        var result=await session.ExecuteAsync(Request("browser.screenshot",new{selector=".proof",fullPage=cause=="full-page-region"}));
        Assert.False(result.Succeeded);Assert.Null(result.CapturedOutputs);Assert.Equal(WebRunnerFailureCodes.OutputValidationFailed,result.FailureCode);
    }
    [Fact]
    public async Task Microsoft_authentication_page_cannot_be_captured_even_without_a_visible_password_field()
    {
        using var playwright=await Playwright.CreateAsync();await using var browser=await playwright.Chromium.LaunchAsync(new(){Headless=true});
        await using var context=await browser.NewContextAsync();var page=await context.NewPageAsync();
        await page.RouteAsync("**/*",route=>route.FulfillAsync(new(){ContentType="text/html",Body="<p>Approve MFA</p>"}));
        await page.GotoAsync("https://login.microsoftonline.com/test-only");await using var session=new PlaywrightWorkflowSession(page);
        var result=await session.ExecuteAsync(Request("browser.screenshot",new{fullPage=false}));Assert.False(result.Succeeded);Assert.Null(result.CapturedOutputs);
    }
    [Theory]
    [InlineData("browser.assert-text")][InlineData("browser.assert-checked")]
    public async Task Policy_and_checked_MFA_assertions_produce_only_an_empty_success_receipt(string action)
    {
        using var playwright=await Playwright.CreateAsync();await using var browser=await playwright.Chromium.LaunchAsync(new(){Headless=true});
        await using var context=await browser.NewContextAsync();var page=await context.NewPageAsync();
        await page.SetContentAsync("<h1 id='policy'>Require MFA</h1><input id='mfa' type='checkbox' checked><label for='mfa'>Require multifactor authentication</label>");
        await using var session=new PlaywrightWorkflowSession(page);
        var inputs=action=="browser.assert-text"?(object)new{selector="#policy",text="Require MFA",exact=true}:new{selector="#mfa",@checked=true};
        var result=await session.ExecuteAsync(Request(action,inputs));Assert.True(result.Succeeded,result.FailureMessage);Assert.Equal("{}",result.OutputsJson);Assert.Null(result.CapturedOutputs);
    }
    [Theory]
    [InlineData("wrong-policy")][InlineData("ambiguous-policy")][InlineData("unchecked-MFA")][InlineData("not-checkbox")][InlineData("hidden-policy")]
    public async Task Wrong_ambiguous_or_unchecked_configuration_fails_without_persisting_page_content(string cause)
    {
        using var playwright=await Playwright.CreateAsync();await using var browser=await playwright.Chromium.LaunchAsync(new(){Headless=true});
        await using var context=await browser.NewContextAsync();var page=await context.NewPageAsync();
        var html=cause switch{"wrong-policy"=>"<h1 class='policy'>Wrong policy private content</h1>","ambiguous-policy"=>"<h1 class='policy'>Require MFA</h1><h1 class='policy'>Require MFA</h1>",
            "unchecked-MFA"=>"<input class='mfa' type='checkbox'>","not-checkbox"=>"<p class='mfa'>Private page content</p>",_=>"<h1 class='policy' hidden>Require MFA</h1>"};
        await page.SetContentAsync(html);await using var session=new PlaywrightWorkflowSession(page);
        var control=cause is "unchecked-MFA" or "not-checkbox";
        var result=await session.ExecuteAsync(Request(control?"browser.assert-checked":"browser.assert-text",control?(object)new{selector=".mfa",@checked=true}:new{selector=".policy",text="Require MFA"}));
        Assert.False(result.Succeeded);Assert.Equal(WebRunnerFailureCodes.OutputValidationFailed,result.FailureCode);Assert.Null(result.CapturedOutputs);
        Assert.DoesNotContain("private content",JsonSerializer.Serialize(result),StringComparison.OrdinalIgnoreCase);Assert.DoesNotContain("Private page",JsonSerializer.Serialize(result));
    }
    private static ArtimationNativeActionRequest Request(string action,object inputs)=>new(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),
        Guid.NewGuid(),Guid.NewGuid(),null,Guid.NewGuid(),Guid.NewGuid(),action,1,JsonSerializer.Serialize(inputs),10,DateTime.UtcNow.AddSeconds(15),["portal.example.test","login.microsoftonline.com"],[],[]);
}