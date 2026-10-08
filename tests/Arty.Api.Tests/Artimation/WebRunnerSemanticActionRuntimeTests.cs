using System.Text.Json;
using Arty.Application.Artimation.Workflow;
using Arty.Artimation.WebRunner;
using Microsoft.Playwright;

namespace Arty.Api.Tests.Artimation;

public sealed class WebRunnerSemanticActionRuntimeTests
{
    [Fact]
    public async Task Human_intent_resolves_roles_labels_text_and_visible_context_in_real_Chromium()
    {
        await using var fixture = await BrowserFixture.CreateAsync();
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        var authority = Request("browser.click", 3, new { target = "Policies", area = "Conditional Access" });

        Assert.True((await Execute("browser.click", 3, new { target = "Policies", area = "Conditional Access" })).Succeeded);
        Assert.Equal("conditional", await fixture.Page.Locator("#clicked").InnerTextAsync());

        Assert.True((await Execute("browser.fill", 3, new { field = "Policy name", value = "Require MFA" })).Succeeded);
        Assert.Equal("Require MFA", await fixture.Page.GetByLabel("Policy name").InputValueAsync());

        Assert.True((await Execute("browser.fill", 3, new { field = "Policy name", value = " - reviewed", replaceExisting = false })).Succeeded);
        Assert.Equal("Require MFA - reviewed", await fixture.Page.GetByLabel("Policy name").InputValueAsync());

        Assert.True((await Execute("browser.select-option", 3, new { field = "Grant control", option = "Require multifactor authentication" })).Succeeded);
        Assert.Equal("mfa", await fixture.Page.GetByLabel("Grant control").InputValueAsync());

        Assert.True((await Execute("browser.find", 1, new { itemKind = "Text", target = "Grant controls", match = "Exact name" })).Succeeded);
        Assert.True((await Execute("browser.assert-text", 3, new { text = "Require multifactor authentication" })).Succeeded);

        async Task<ArtimationNativeActionResult> Execute(string action, int version, object inputs) =>
            await session.ExecuteAsync(authority with
            {
                InvocationId = Guid.NewGuid(),
                InvocationConcurrencyToken = Guid.NewGuid(),
                ActionType = action,
                ActionVersion = version,
                InputsJson = JsonSerializer.Serialize(inputs)
            });
    }

    [Fact]
    public async Task Ambiguity_fails_in_human_terms_without_exposing_locator_mechanics()
    {
        await using var fixture = await BrowserFixture.CreateAsync();
        await using var session = new PlaywrightWorkflowSession(fixture.Page);

        var result = await session.ExecuteAsync(Request("browser.click", 3, new { target = "Policies" }));

        Assert.False(result.Succeeded);
        Assert.Contains("more than one visible item named 'Policies'", result.FailureMessage);
        Assert.DoesNotContain("locator", result.FailureMessage, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("selector", result.FailureMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Semantic_screenshot_captures_named_visible_area_through_canonical_evidence_adapter()
    {
        await using var fixture = await BrowserFixture.CreateAsync();
        await using var session = new PlaywrightWorkflowSession(fixture.Page);

        var result = await session.ExecuteAsync(Request("browser.screenshot", 4,
            new { capture = "Policy details", captureMode = "Named area", area = "Policy details" }));

        Assert.True(result.Succeeded, result.FailureMessage);
        var output = Assert.Single(result.CapturedOutputs!);
        Assert.Equal("file", output.OutputKey);
        Assert.NotEmpty(output.Content);
        Assert.True(ArtimationWorkflowActionCatalog.HasCanonicalEvidenceManifestAdapter("browser.screenshot", 4));
    }

    [Fact]
    public async Task Semantic_screenshot_modes_preserve_full_page_visible_application_and_legacy_contracts()
    {
        await using var fixture = await BrowserFixture.CreateAsync();
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        await fixture.Page.EvaluateAsync("document.body.style.minHeight = '2400px'");
        var authority = Request("browser.screenshot", 5,
            new { capture = "Visible application", captureMode = "Visible application window" });

        var result = await Execute(5,
            new { capture = "Visible application", captureMode = "Visible application window" });

        Assert.True(result.Succeeded, result.FailureMessage);
        var content = Assert.Single(result.CapturedOutputs!).Content;
        Assert.NotEmpty(content);
        var height = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(content.AsSpan(20, 4));
        Assert.Equal(720, height);

        var fullPage = await Execute(5,
            new { capture = "Complete document", captureMode = "Full page" });

        Assert.True(fullPage.Succeeded, fullPage.FailureMessage);
        var fullPageContent = Assert.Single(fullPage.CapturedOutputs!).Content;
        var fullPageHeight = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(fullPageContent.AsSpan(20, 4));
        Assert.True(fullPageHeight >= 2400);

        var legacy = await Execute(4,
            new { capture = "Published Microsoft Recipe", captureMode = "Full Microsoft window" });

        Assert.True(legacy.Succeeded, legacy.FailureMessage);
        Assert.Equal(720, System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(
            Assert.Single(legacy.CapturedOutputs!).Content.AsSpan(20, 4)));

        async Task<ArtimationNativeActionResult> Execute(int version, object inputs) =>
            await session.ExecuteAsync(authority with
            {
                InvocationId = Guid.NewGuid(),
                InvocationConcurrencyToken = Guid.NewGuid(),
                ActionVersion = version,
                InputsJson = JsonSerializer.Serialize(inputs)
            });
    }

    private static ArtimationNativeActionRequest Request(string action, int version, object inputs) => new(
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        action, version, JsonSerializer.Serialize(inputs), 10, DateTime.UtcNow.AddSeconds(15),
        ["portal.example.com"], [], []);

    private sealed class BrowserFixture : IAsyncDisposable
    {
        private readonly IPlaywright _playwright;
        private readonly IBrowser _browser;
        public IPage Page { get; }

        private BrowserFixture(IPlaywright playwright, IBrowser browser, IPage page) =>
            (_playwright, _browser, Page) = (playwright, browser, page);

        public static async Task<BrowserFixture> CreateAsync()
        {
            var playwright = await Playwright.CreateAsync();
            var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
            var context = await browser.NewContextAsync(new()
            {
                AcceptDownloads = false,
                ServiceWorkers = ServiceWorkerPolicy.Block,
                ViewportSize = new() { Width = 1280, Height = 720 }
            });
            var page = await context.NewPageAsync();
            await page.SetContentAsync("""
                <!doctype html><html><body>
                <section role="region" aria-label="Conditional Access">
                  <button onclick="document.querySelector('#clicked').textContent='conditional'">Policies</button>
                </section>
                <section role="region" aria-label="Identity Protection"><button>Policies</button></section>
                <div id="clicked"></div>
                <label for="policy-name">Policy name</label><input id="policy-name">
                <label for="grant-control">Grant control</label>
                <select id="grant-control"><option value="none">Not configured</option><option value="mfa">Require multifactor authentication</option></select>
                <section role="region" aria-label="Policy details"><h2>Grant controls</h2><p>Require multifactor authentication</p></section>
                </body></html>
                """);
            return new(playwright, browser, page);
        }

        public async ValueTask DisposeAsync()
        {
            await _browser.CloseAsync();
            _playwright.Dispose();
        }
    }
}
