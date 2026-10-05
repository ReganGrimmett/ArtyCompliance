using System.Buffers.Binary;
using System.Text.Json;
using Arty.Application.Artimation.Workflow;
using Arty.Artimation.WebRunner;
using Microsoft.Playwright;
namespace Arty.Api.Tests.Artimation;
public sealed class WebRunnerBoundedCaptureTests
{
    [Fact]
    public async Task Capture_contains_exact_anchor_envelope_and_private_integrity_output()
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
        await using var context = await browser.NewContextAsync(new() { ViewportSize = new() { Width = 640, Height = 480 } });
        var page = await context.NewPageAsync();
        await page.SetContentAsync(Markup);
        await using var session = new PlaywrightWorkflowSession(page);
        var result = await session.ExecuteAsync(Request(new { selector = "#mfa", contextSelectors = "#brand\n#policy\n#grant" }));
        Assert.True(result.Succeeded, result.FailureMessage);
        var capture = Assert.Single(result.CapturedOutputs!);
        Assert.Equal(340, BinaryPrimitives.ReadInt32BigEndian(capture.Content.AsSpan(16, 4)));
        Assert.Equal(180, BinaryPrimitives.ReadInt32BigEndian(capture.Content.AsSpan(20, 4)));
        Assert.DoesNotContain("Require MFA", result.OutputsJson);
        Assert.DoesNotContain(Convert.ToBase64String(capture.Content), JsonSerializer.Serialize(result));
    }
    [Theory]
    [InlineData("missing")][InlineData("hidden")][InlineData("duplicate")][InlineData("offscreen")]
    [InlineData("password")][InlineData("popup-password")][InlineData("empty")][InlineData("too-many")]
    [InlineData("duplicate-anchor")][InlineData("wrong-type")][InlineData("legacy")][InlineData("full-page")]
    [InlineData("without-primary")][InlineData("unknown-version")]
    public async Task Invalid_or_unsafe_anchor_capture_returns_no_bytes(string cause)
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
        await using var context = await browser.NewContextAsync(new() { ViewportSize = new() { Width = 640, Height = 480 } });
        var page = await context.NewPageAsync();
        await page.SetContentAsync(Markup + (cause switch {
            "duplicate" => "<div id='brand'>Other</div>", "password" => "<input type='password' value='private-test-value'>", _ => "" }));
        if (cause == "hidden") await page.Locator("#brand").EvaluateAsync("e=>e.style.display='none'");
        if (cause == "offscreen") await page.Locator("#brand").EvaluateAsync("e=>e.style.top='600px'");
        if (cause == "popup-password") { var popup = await page.Context.NewPageAsync(); await popup.SetContentAsync("<input type='password' value='private-test-value'>"); }
        var inputs = new Dictionary<string, object> { ["selector"] = "#mfa", ["contextSelectors"] = cause switch {
            "missing" => "#absent", "empty" => "", "too-many" => "#a\n#b\n#c\n#d\n#e", "duplicate-anchor" => "#mfa", _ => "#brand\n#policy" } };
        if (cause == "wrong-type") inputs["contextSelectors"] = true;
        if (cause == "full-page") inputs["fullPage"] = true;
        if (cause == "without-primary") inputs.Remove("selector");
        await using var session = new PlaywrightWorkflowSession(page);
        var result = await session.ExecuteAsync(Request(inputs) with { ActionVersion = cause switch { "legacy" => 2, "unknown-version" => 4, _ => 3 } });
        Assert.False(result.Succeeded); Assert.Null(result.CapturedOutputs);
        Assert.DoesNotContain("private-test-value", JsonSerializer.Serialize(result));
    }
    private const string Markup = "<div id='brand' style='position:absolute;left:20px;top:20px;width:200px;height:20px'>Microsoft Entra</div><h2 id='policy' style='position:absolute;margin:0;left:50px;top:70px;width:200px;height:30px'>Require MFA</h2><h2 id='grant' style='position:absolute;margin:0;left:300px;top:90px;width:60px;height:30px'>Grant</h2><div id='mfa' role='checkbox' aria-checked='true' style='position:absolute;left:300px;top:180px;width:60px;height:20px'>MFA</div>";
    private static ArtimationNativeActionRequest Request(object inputs) => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        Guid.NewGuid(), Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(), "browser.screenshot", 3, JsonSerializer.Serialize(inputs), 10,
        DateTime.UtcNow.AddSeconds(15), ["portal.example.test"], [], []);
}