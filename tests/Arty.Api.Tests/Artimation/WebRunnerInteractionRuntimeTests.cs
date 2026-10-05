using System.Text.Json;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Workflow;
using Arty.Artimation.WebRunner;
using Microsoft.Playwright;

namespace Arty.Api.Tests.Artimation;

public sealed class WebRunnerInteractionRuntimeTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Both_runner_paths_perform_real_bounded_interactions(bool legacy)
    {
        await using var fixture = await BrowserFixture.CreateAsync();
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        var request = Request("browser.clear", new { selector = "#field" });
        await Perform("browser.clear", new WebRunnerStep("clear", WebRunnerStepKind.Clear, Selector: "#field"),
            new { selector = "#field" });
        Assert.Equal("", await fixture.Page.Locator("#field").InputValueAsync());
        await fixture.Page.Locator("#field").FillAsync("entered");
        await Perform("browser.keyboard", new WebRunnerStep("key", WebRunnerStepKind.Keyboard, Selector: "#field", Value: "Enter"),
            new { selector = "#field", key = "Enter" });
        Assert.Equal("entered", await fixture.Page.Locator("#key-result").InnerTextAsync());
        await Perform("browser.hover", new WebRunnerStep("hover", WebRunnerStepKind.Hover, Selector: "#hover"),
            new { selector = "#hover" });
        Assert.True(await fixture.Page.Locator("#hint").IsVisibleAsync());
        await Perform("browser.double-click", new WebRunnerStep("double", WebRunnerStepKind.DoubleClick, Selector: "#double"),
            new { selector = "#double" });
        Assert.Equal("double", await fixture.Page.Locator("#double-result").InnerTextAsync());
        await Perform("browser.scroll", new WebRunnerStep("scroll", WebRunnerStepKind.ScrollIntoView, Selector: "#bottom"),
            new { selector = "#bottom" });
        Assert.True(await fixture.Page.EvaluateAsync<double>("window.scrollY") > 0);

        async Task Perform(string action, WebRunnerStep step, object inputs)
        {
            if (legacy)
                await PlaywrightWebRunner.ExecuteStepAsync(fixture.Page, step,
                    new Dictionary<string, string>(), new List<WebRunnerCapturedFile>(), CancellationToken.None);
            else
            {
                var result = await session.ExecuteAsync(request with
                {
                    InvocationId = Guid.NewGuid(), InvocationConcurrencyToken = Guid.NewGuid(),
                    ActionType = action, InputsJson = JsonSerializer.Serialize(inputs)
                });
                Assert.True(result.Succeeded, result.FailureMessage);
                Assert.Equal("{}", result.OutputsJson);
            }
        }
    }

    [Theory]
    [InlineData("attached")]
    [InlineData("detached")]
    [InlineData("visible")]
    [InlineData("hidden")]
    public async Task Selector_waits_observe_real_dom_state(string state)
    {
        await using var fixture = await BrowserFixture.CreateAsync();
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        if (state is "attached" or "hidden")
            await fixture.Page.Locator("#field").EvaluateAsync("element => element.style.display = 'none'");
        if (state == "detached")
            await fixture.Page.EvaluateAsync("setTimeout(() => document.querySelector('#field').remove(), 100)");
        var result = await session.ExecuteAsync(Request("browser.wait-state", new { selector = "#field", state }));
        Assert.True(result.Succeeded, result.FailureMessage);
        if (state == "detached") Assert.Equal(0, await fixture.Page.Locator("#field").CountAsync());
        if (state == "hidden") Assert.False(await fixture.Page.Locator("#field").IsVisibleAsync());
    }

    [Theory]
    [InlineData("load")]
    [InlineData("domcontentloaded")]
    public async Task Page_load_waits_complete_against_real_chromium(string state)
    {
        await using var fixture = await BrowserFixture.CreateAsync();
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        var result = await session.ExecuteAsync(Request("browser.wait-load", new { state }));
        Assert.True(result.Succeeded, result.FailureMessage);
    }

    [Theory]
    [InlineData("target")]
    [InlineData("actor")]
    [InlineData("assessment")]
    [InlineData("recipe")]
    [InlineData("version")]
    [InlineData("execution")]
    [InlineData("attempt")]
    [InlineData("runner")]
    [InlineData("hosts")]
    public async Task Browser_session_rejects_changed_authority_before_page_mutation(string boundary)
    {
        await using var fixture = await BrowserFixture.CreateAsync();
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        var request = Request("browser.hover", new { selector = "#hover" });
        Assert.True((await session.ExecuteAsync(request)).Succeeded);
        var changed = request with
        {
            InvocationId = Guid.NewGuid(), InvocationConcurrencyToken = Guid.NewGuid(),
            ActionType = "browser.clear", InputsJson = """{"selector":"#field"}"""
        };
        changed = boundary switch
        {
            "target" => changed with { TargetOrganizationId = Guid.NewGuid() },
            "actor" => changed with { ActorOrganizationId = Guid.NewGuid() },
            "assessment" => changed with { AssessmentId = Guid.NewGuid() },
            "recipe" => changed with { ArtimationDefinitionId = Guid.NewGuid() },
            "version" => changed with { ArtimationVersionId = Guid.NewGuid() },
            "execution" => changed with { ExecutionId = Guid.NewGuid() },
            "attempt" => changed with { AttemptId = Guid.NewGuid() },
            "runner" => changed with { RunnerInstanceId = Guid.NewGuid() },
            _ => changed with { AllowedHosts = ["other.example.com"] }
        };
        var denied = await session.ExecuteAsync(changed);
        Assert.False(denied.Succeeded);
        Assert.Equal(ArtimationNativeActionFailureCodes.SessionMismatch, denied.FailureCode);
        Assert.Equal("initial", await fixture.Page.Locator("#field").InputValueAsync());
    }

    [Theory]
    [InlineData("browser.keyboard", """{"selector":"#field","key":"F12"}""")]
    [InlineData("browser.keyboard", """{"selector":"#field","key":"ControlOrMeta+V"}""")]
    [InlineData("browser.keyboard", """{"selector":"#field","key":"arbitrary-code"}""")]
    [InlineData("browser.keyboard", """{"selector":"#field","key":123}""")]
    [InlineData("browser.wait-state", """{"selector":"#field","state":"networkidle"}""")]
    [InlineData("browser.wait-state", """{"selector":"#field","state":"Visible"}""")]
    [InlineData("browser.wait-load", """{"state":"networkidle"}""")]
    [InlineData("browser.clear", """{"selector":null}""")]
    public async Task Invalid_bound_interaction_fails_closed_without_mutation(string action, string json)
    {
        await using var fixture = await BrowserFixture.CreateAsync();
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        var result = await session.ExecuteAsync(Request(action, new { }) with { InputsJson = json });
        Assert.False(result.Succeeded);
        Assert.Equal(ArtimationNativeActionFailureCodes.ExecutionFailed, result.FailureCode);
        Assert.Equal("initial", await fixture.Page.Locator("#field").InputValueAsync());
        Assert.DoesNotContain("arbitrary-code", result.FailureMessage);
    }

    [Fact]
    public async Task Missing_selector_has_a_bounded_real_browser_timeout()
    {
        await using var fixture = await BrowserFixture.CreateAsync();
        var step = new WebRunnerStep("wait", WebRunnerStepKind.WaitForSelector,
            Selector: "#missing", TimeoutMilliseconds: 100);
        await Assert.ThrowsAsync<TimeoutException>(() => PlaywrightWebRunner.ExecuteStepAsync(
            fixture.Page, step, new Dictionary<string, string>(), new List<WebRunnerCapturedFile>(), CancellationToken.None));
    }

    [Fact]
    public async Task Cancelled_wait_releases_the_browser_context()
    {
        await using var fixture = await BrowserFixture.CreateAsync();
        var session = new PlaywrightWorkflowSession(fixture.Page);
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(150));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => session.ExecuteAsync(
            Request("browser.wait-state", new { selector = "#missing", state = "visible" }), cancellation.Token));
        Assert.True(fixture.Page.IsClosed);
        await session.DisposeAsync();
    }

    [Fact]
    public async Task Deadline_expiry_closes_the_context_and_rejects_reuse()
    {
        await using var fixture = await BrowserFixture.CreateAsync();
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        var request = Request("browser.wait-state", new { selector = "#missing", state = "visible" }) with
        {
            NotAfterUtc = DateTime.UtcNow.AddMilliseconds(150)
        };
        var result = await session.ExecuteAsync(request);
        Assert.False(result.Succeeded);
        Assert.Equal(ArtimationNativeActionFailureCodes.DeadlineExceeded, result.FailureCode);
        Assert.True(fixture.Page.IsClosed);
        await Assert.ThrowsAsync<ObjectDisposedException>(() => session.ExecuteAsync(request));
    }
    [Fact]
    public async Task Authoring_test_session_executes_real_actions_and_rejects_snapshot_or_purpose_switches()
    {
        await using var fixture=await BrowserFixture.CreateAsync();await using var session=new PlaywrightWorkflowSession(fixture.Page);
        var request=ArtimationNativePurposeTests.Authoring(Request("browser.clear",new{selector="#field"}));
        Assert.True((await session.ExecuteAsync(request)).Succeeded);Assert.Equal("",await fixture.Page.Locator("#field").InputValueAsync());
        var changed=request with{InvocationId=Guid.NewGuid(),AuthoringTest=request.AuthoringTest! with{SnapshotId=Guid.NewGuid()}};
        var rejected=await session.ExecuteAsync(changed);Assert.False(rejected.Succeeded);Assert.Equal(ArtimationNativeActionFailureCodes.SessionMismatch,rejected.FailureCode);
        rejected=await session.ExecuteAsync(request with{InvocationId=Guid.NewGuid(),AuthoringTest=null,ArtimationVersionId=Guid.NewGuid()});
        Assert.False(rejected.Succeeded);Assert.Equal(ArtimationNativeActionFailureCodes.SessionMismatch,rejected.FailureCode);
    }
    private static ArtimationNativeActionRequest Request(string action, object inputs) => new(
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        action, 1, JsonSerializer.Serialize(inputs), 10, DateTime.UtcNow.AddSeconds(15),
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
                AcceptDownloads = false, ServiceWorkers = ServiceWorkerPolicy.Block,
                ViewportSize = new() { Width = 1280, Height = 720 }
            });
            var page = await context.NewPageAsync();
            await page.SetContentAsync("""
                <!doctype html><html><head><style>
                #hint { display:none } #hover:hover #hint { display:block }
                </style></head><body>
                <input id="field" value="initial"
                    onkeydown="if(event.key==='Enter')document.querySelector('#key-result').textContent=this.value">
                <div id="key-result"></div>
                <div id="hover" style="width:200px;height:100px">Hover<span id="hint">Hint</span></div>
                <button id="double" ondblclick="document.querySelector('#double-result').textContent='double'">Double</button>
                <div id="double-result"></div><div style="height:2000px"></div><div id="bottom">Bottom</div>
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
