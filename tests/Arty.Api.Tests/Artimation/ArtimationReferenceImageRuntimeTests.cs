using System.Net;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Arty.Artimation.WebRunner;
using Microsoft.Playwright;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationReferenceImageRuntimeTests
{
    [Fact]
    public async Task Browser_reference_frame_masks_form_controls_and_marked_sensitive_regions()
    {
        await using var fixture = await Fixture.CreateAsync();
        var engine = new PlaywrightReferenceImageCapture(new WebRunnerNetworkPolicy(new Dns()));
        var first = await engine.CaptureAsync(fixture.Page, fixture.Context, "recorded-0001");
        await fixture.Page.Locator("#text").FillAsync("changed secret-like text");
        await fixture.Page.Locator("#password").FillAsync("changed password");
        await fixture.Page.Locator("#notes").FillAsync("changed notes");
        await fixture.Page.Locator("#sensitive").EvaluateAsync("element => element.textContent = 'changed confidential text'");
        var second = await engine.CaptureAsync(fixture.Page, fixture.Context, "recorded-0001");
        Assert.Equal(first.Version.Sha256Hex, second.Version.Sha256Hex);
        Assert.NotEqual(first.Version.ImageVersionId, second.Version.ImageVersionId);
        Assert.Equal(800, first.Version.Width);
        Assert.Equal(600, first.Version.Height);
        ArtimationReferenceImageRules.Validate(first, fixture.Context.TargetOrganizationId,
            fixture.Context.RecipeDefinitionId, "recorded-0001");
    }

    [Theory]
    [InlineData("owner")]
    [InlineData("actor")]
    [InlineData("expired")]
    [InlineData("viewport")]
    public async Task Invalid_capture_context_is_not_a_reference_asset(string mutation)
    {
        await using var fixture = await Fixture.CreateAsync();
        var context = mutation switch
        {
            "owner" => fixture.Context with { RecipeOwnerOrganizationId = Guid.NewGuid() },
            "actor" => fixture.Context with { ActorOrganizationId = Guid.NewGuid() },
            "expired" => fixture.Context with { ExpiresAtUtc = DateTime.UtcNow.AddSeconds(-1) },
            "host" => fixture.Context with { AllowedHosts = ["other.example.test"] },
            _ => fixture.Context
        };
        if (mutation == "viewport") await fixture.Page.SetViewportSizeAsync(3841, 600);
        var engine = new PlaywrightReferenceImageCapture(new WebRunnerNetworkPolicy(new Dns(mutation == "dns")));
        await Assert.ThrowsAsync<ArtimationValidationException>(() => engine.CaptureAsync(fixture.Page, context, "recorded-0001"));
    }

    [Fact]
    public async Task Destination_metadata_and_private_resolution_do_not_block_reference_capture()
    {
        await using var fixture = await Fixture.CreateAsync();
        var context = fixture.Context with { AllowedHosts = ["other.example.test"] };
        var engine = new PlaywrightReferenceImageCapture(new WebRunnerNetworkPolicy(new Dns(true)));

        var capture = await engine.CaptureAsync(fixture.Page, context, "recorded-0001");

        Assert.NotEmpty(capture.Content);
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public required IPlaywright Playwright { get; init; }
        public required IBrowser Browser { get; init; }
        public required IPage Page { get; init; }
        public required ArtimationRecordingContext Context { get; init; }
        public static async Task<Fixture> CreateAsync()
        {
            var playwright = await Microsoft.Playwright.Playwright.CreateAsync();
            var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
            var browserContext = await browser.NewContextAsync(new() { AcceptDownloads = false,
                ViewportSize = new() { Width = 800, Height = 600 }, DeviceScaleFactor = 2,
                ServiceWorkers = ServiceWorkerPolicy.Block });
            var page = await browserContext.NewPageAsync();
            await page.RouteAsync("**/*", route => route.FulfillAsync(new()
            {
                ContentType = "text/html",
                Body = "<style>input,textarea,#sensitive {width:240px;height:40px;display:block}</style>" +
                    "<h1>Reference frame</h1><input id='text' value='first text'><input id='password' type='password' value='first password'>" +
                    "<textarea id='notes'>First notes</textarea><div id='sensitive' data-arty-sensitive>First confidential text</div>"
            }));
            await page.GotoAsync("https://portal.example.test/");
            var owner = Guid.NewGuid();
            var now = DateTime.UtcNow;
            return new() { Playwright = playwright, Browser = browser, Page = page,
                Context = new(Guid.NewGuid(), Guid.NewGuid(), owner, owner, owner, Guid.NewGuid(), Guid.NewGuid(),
                    Guid.NewGuid(), Guid.NewGuid(), new('a', 64), "portal", "Commercial",
                    ["portal.example.test"], now, now.AddMinutes(10)) };
        }
        public async ValueTask DisposeAsync() { await Browser.DisposeAsync(); Playwright.Dispose(); }
    }
    private sealed class Dns(bool deny = false) : IWebRunnerDnsResolver
    {
        public Task<IPAddress[]> ResolveAsync(string host, CancellationToken cancellationToken = default) =>
            Task.FromResult(new[] { deny ? IPAddress.Loopback : IPAddress.Parse("8.8.8.8") });
    }
}
