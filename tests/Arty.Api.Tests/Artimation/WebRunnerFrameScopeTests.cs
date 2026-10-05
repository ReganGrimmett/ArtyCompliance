using System.Text.Json;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Workflow;
using Arty.Artimation.WebRunner;
using Microsoft.Playwright;
namespace Arty.Api.Tests.Artimation;

public sealed class WebRunnerFrameScopeTests
{
    [Theory]
    [InlineData("browser.click")][InlineData("browser.fill")][InlineData("browser.clear")]
    [InlineData("browser.keyboard")][InlineData("browser.hover")][InlineData("browser.double-click")]
    [InlineData("browser.scroll")][InlineData("browser.wait")][InlineData("browser.wait-state")]
    [InlineData("browser.select-option")][InlineData("browser.extract-text")][InlineData("browser.extract-attribute")]
    [InlineData("browser.extract-table")][InlineData("browser.assert-text")][InlineData("browser.assert-checked")]
    [InlineData("browser.screenshot")]
    public async Task Canonical_actions_operate_only_in_the_explicit_admitted_frame(string action)
    {
        await using var f = await Fixture.CreateAsync();
        var inputs = new Dictionary<string, object> { ["frameSelector"] = "iframe#scope", ["selector"] = "#proof" };
        switch (action)
        {
            case "browser.fill": inputs["selector"] = "#value"; inputs["value"] = "Approved input"; break;
            case "browser.clear": inputs["selector"] = "#value"; break;
            case "browser.keyboard": inputs["selector"] = "#value"; inputs["key"] = "Tab"; break;
            case "browser.select-option": inputs["selector"] = "select"; inputs["value"] = "one"; break;
            case "browser.extract-attribute": inputs["attributeName"] = "data-proof"; inputs["outputKey"] = "value"; break;
            case "browser.extract-text": inputs["outputKey"] = "value"; break;
            case "browser.extract-table": inputs["selector"] = "table"; inputs["outputKey"] = "table"; break;
            case "browser.wait-state": inputs["state"] = "visible"; break;
            case "browser.assert-text": inputs["text"] = "Require MFA"; break;
            case "browser.assert-checked": inputs["selector"] = "#mfa"; inputs["checked"] = true; break;
        }
        var result = await f.Session.ExecuteAsync(Request(action, inputs));
        Assert.True(result.Succeeded, result.FailureMessage);
        Assert.DoesNotContain("Unrelated outer content", JsonSerializer.Serialize(result));
        if (action == "browser.screenshot") Assert.NotEmpty(Assert.Single(result.CapturedOutputs!).Content);
    }

    [Theory]
    [InlineData("missing")][InlineData("duplicate")][InlineData("hidden")][InlineData("not-iframe")]
    [InlineData("foreign-origin")][InlineData("opaque-origin")][InlineData("authentication-origin")]
    [InlineData("password-frame")][InlineData("password-popup")][InlineData("empty")][InlineData("too-long")]
    [InlineData("without-region")][InlineData("full-page")][InlineData("detached")]
    public async Task Invalid_scope_or_authentication_state_cannot_return_evidence(string cause)
    {
        await using var f = await Fixture.CreateAsync(cause);
        var selector = cause switch { "missing" => "#absent", "not-iframe" => "#outer", "empty" => "", "too-long" => new string('x', 2001), _ => "iframe#scope" };
        var inputs = new Dictionary<string, object> { ["frameSelector"] = selector };
        if (cause != "without-region") inputs["selector"] = "#proof";
        if (cause == "full-page") inputs["fullPage"] = true;
        if (cause == "detached") await f.Page.Locator("iframe#scope").EvaluateAsync("element=>element.remove()");
        if (cause == "password-popup") { var popup = await f.Page.Context.NewPageAsync(); await popup.SetContentAsync("<input type='password'>"); }
        var result = await f.Session.ExecuteAsync(Request("browser.screenshot", inputs));
        Assert.False(result.Succeeded); Assert.Null(result.CapturedOutputs);
        Assert.DoesNotContain("private-test-value", JsonSerializer.Serialize(result));
    }
    [Fact]
    public async Task Each_action_rechecks_frame_origin_after_navigation()
    {
        await using var f = await Fixture.CreateAsync();
        var request = Request("browser.assert-text", new { frameSelector = "iframe#scope", selector = "#proof", text = "Require MFA" });
        Assert.True((await f.Session.ExecuteAsync(request)).Succeeded);
        var frame = await (await f.Page.Locator("iframe#scope").ElementHandleAsync())!.ContentFrameAsync();
        await frame!.GotoAsync("https://foreign.example.test/frame");
        var next = request with { InvocationId = Guid.NewGuid(), InvocationConcurrencyToken = Guid.NewGuid() };
        Assert.False((await f.Session.ExecuteAsync(next)).Succeeded);
    }
    [Theory]
    [InlineData(1)][InlineData(3)]
    public async Task Legacy_and_unapproved_versions_cannot_gain_frame_scope(int version)
    {
        await using var f = await Fixture.CreateAsync();
        var result = await f.Session.ExecuteAsync(Request("browser.assert-text", new { frameSelector = "iframe#scope", selector = "#proof", text = "Require MFA" }) with { ActionVersion = version });
        Assert.False(result.Succeeded); Assert.Null(result.CapturedOutputs);
    }
    [Theory]
    [InlineData("valid")][InlineData("foreign-origin")][InlineData("password-frame")]
    public async Task Bounded_capture_reuses_exact_frame_and_authentication_authority(string cause)
    {
        await using var f = await Fixture.CreateAsync(cause);
        var result = await f.Session.ExecuteAsync(Request("browser.screenshot", new { frameSelector = "iframe#scope", selector = "#mfa", contextSelectors = "#proof" }) with { ActionVersion = 3 });
        Assert.Equal(cause == "valid", result.Succeeded);
        if (cause == "valid") Assert.NotEmpty(Assert.Single(result.CapturedOutputs!).Content); else Assert.Null(result.CapturedOutputs);
    }
    private static ArtimationNativeActionRequest Request(string action, object inputs) => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        Guid.NewGuid(), Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(), action, 2, JsonSerializer.Serialize(inputs), 10,
        DateTime.UtcNow.AddSeconds(15), ["portal.example.test", "frame.example.test"], [], []);

    private sealed class Fixture(IPlaywright playwright, IBrowser browser, IPage page) : IAsyncDisposable
    {
        public IPage Page { get; } = page;
        public PlaywrightWorkflowSession Session { get; } = new(page);
        public static async Task<Fixture> CreateAsync(string cause = "valid")
        {
            var playwright = await Playwright.CreateAsync();
            var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
            var context = await browser.NewContextAsync(); var page = await context.NewPageAsync();
            var host = cause switch { "foreign-origin" => "foreign.example.test", "authentication-origin" => "login.microsoftonline.com", _ => "frame.example.test" };
            var proof = "<section id='proof' data-proof='verified' style='width:220px;height:100px'>Require MFA</section><input id='value' value='approved'><input id='mfa' type='checkbox' checked><select><option value='one'>One</option></select><table><thead><tr><th>Control</th></tr></thead><tbody><tr><td>MFA</td></tr></tbody></table>";
            if (cause == "password-frame") proof += "<input type='password' value='private-test-value'>";
            var main = $"<div id='outer'>Unrelated outer content</div><iframe id='scope' {(cause == "hidden" ? "hidden" : "")} src='https://{host}/frame'></iframe>";
            if (cause == "duplicate") main += $"<iframe id='scope' src='https://{host}/frame'></iframe>";
            if (cause == "opaque-origin") main = "<iframe id='scope' sandbox srcdoc='<section id=proof>Require MFA</section>'></iframe>";
            await page.RouteAsync("**/*", route => route.FulfillAsync(new() { ContentType = "text/html", Body = new Uri(route.Request.Url).Host == "portal.example.test" ? main : proof }));
            await page.GotoAsync("https://portal.example.test/workflow");
            return new(playwright, browser, page);
        }
        public async ValueTask DisposeAsync() { await Session.DisposeAsync(); await browser.DisposeAsync(); playwright.Dispose(); }
    }
}