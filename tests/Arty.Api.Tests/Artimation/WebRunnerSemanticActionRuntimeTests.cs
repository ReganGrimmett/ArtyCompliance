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

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Blocked_click_uses_authored_deadline_and_never_escapes_as_an_unhandled_timeout(bool opens)
    {
        await using var fixture = await BrowserFixture.CreateAsync();
        await fixture.Page.SetContentAsync("<button onclick=\"this.textContent='Clicked'\">Continue</button><div id='overlay' style='position:fixed;inset:0;background:white'></div>");
        fixture.Page.SetDefaultTimeout(25);
        if (opens) await fixture.Page.EvaluateAsync("() => setTimeout(() => document.querySelector('#overlay').remove(), 200)");
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        var request = Request("browser.click", 3, new { target = "Continue" }) with
            { TimeoutSeconds = 1, NotAfterUtc = DateTime.UtcNow.AddSeconds(5) };
        var result = await session.ExecuteAsync(request);
        Assert.Equal(opens, result.Succeeded);
        if (opens) Assert.Equal("Clicked", await fixture.Page.GetByRole(AriaRole.Button).InnerTextAsync());
        else
        {
            Assert.Equal(ArtimationNativeActionFailureCodes.DeadlineExceeded, result.FailureCode);
            Assert.True(fixture.Page.IsClosed);
        }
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
    public async Task Explicit_screen_position_disambiguates_repeated_visible_controls_without_authored_locators()
    {
        await using var fixture = await BrowserFixture.CreateAsync();
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        var framed = fixture.Page.FrameLocator("iframe[title='Microsoft application']");

        var result = await session.ExecuteAsync(Request("browser.click", 4,
            new { target = "Edit", selection = "Topmost visible" }));

        Assert.True(result.Succeeded, result.FailureMessage);
        Assert.Equal("selected", await framed.Locator("#top-edit-clicked").InnerTextAsync());
    }

    [Theory]
    [InlineData("Users", "#users-setting-opened")]
    [InlineData("Grant", "#grant-setting-opened")]
    public async Task Conditional_Access_setting_opens_the_structurally_associated_value_without_authored_value_text(
        string setting,
        string resultSelector)
    {
        await using var fixture = await BrowserFixture.CreateAsync();
        await using var session = new PlaywrightWorkflowSession(fixture.Page);

        var result = await session.ExecuteAsync(Request("browser.conditional-access.open-setting", 1,
            new { setting }));

        Assert.True(result.Succeeded, result.FailureMessage);
        Assert.Equal("opened", await fixture.Page.FrameLocator("iframe[title='Microsoft application']")
            .Locator(resultSelector).InnerTextAsync());
    }

    [Theory]
    [InlineData("Users", null, "Include", "Users > Include", false)]
    [InlineData("Users", null, "Include", "Users > Include", true)]
    [InlineData("Users", null, "Exclude", "Users > Exclude", false)]
    [InlineData("Users", null, "Exclude", "Users > Exclude", true)]
    [InlineData("Target resources", null, "Include", "Target resources > Include", false)]
    [InlineData("Target resources", null, "Include", "Target resources > Include", true)]
    [InlineData("Target resources", null, "Exclude", "Target resources > Exclude", false)]
    [InlineData("Target resources", null, "Exclude", "Target resources > Exclude", true)]
    [InlineData("Network", null, "Include", "Network > Include", false)]
    [InlineData("Network", null, "Include", "Network > Include", true)]
    [InlineData("Network", null, "Exclude", "Network > Exclude", false)]
    [InlineData("Network", null, "Exclude", "Network > Exclude", true)]
    [InlineData("Conditions", "Device platforms", "Include", "Device platforms > Include", false)]
    [InlineData("Conditions", "Device platforms", "Include", "Device platforms > Include", true)]
    [InlineData("Conditions", "Device platforms", "Exclude", "Device platforms > Exclude", false)]
    [InlineData("Conditions", "Device platforms", "Exclude", "Device platforms > Exclude", true)]
    [InlineData("Conditions", "Locations", "Include", "Locations > Include", false)]
    [InlineData("Conditions", "Locations", "Include", "Locations > Include", true)]
    [InlineData("Conditions", "Locations", "Exclude", "Locations > Exclude", false)]
    [InlineData("Conditions", "Locations", "Exclude", "Locations > Exclude", true)]
    [InlineData("Conditions", "Client apps", null, "Client apps", false)]
    [InlineData("Conditions", "Client apps", null, "Client apps", true)]
    [InlineData("Conditions", "Filter for devices", null, "Filter for devices", false)]
    [InlineData("Conditions", "Filter for devices", null, "Filter for devices", true)]
    [InlineData("Conditions", "Authentication flows", null, "Authentication flows", false)]
    [InlineData("Conditions", "Authentication flows", null, "Authentication flows", true)]
    [InlineData("Grant", null, null, "Grant", false)]
    [InlineData("Grant", null, null, "Grant", true)]
    [InlineData("Session", null, null, "Session", false)]
    [InlineData("Session", null, null, "Session", true)]
    public async Task Guided_Conditional_Access_opens_every_supported_leaf_without_changing_policy(
        string section,
        string? condition,
        string? view,
        string expected,
        bool inlinePanels)
    {
        await using var fixture = await GuidedConditionalAccessFixture.CreateAsync(inlinePanels: inlinePanels);
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        var inputs = new Dictionary<string, object?>
        {
            ["policyName"] = "Require MFA",
            ["section"] = section
        };
        if (condition is not null) inputs["condition"] = condition;
        if (view is not null) inputs["view"] = view;

        var result = await session.ExecuteAsync(Request(
            "browser.conditional-access.open-setting", 2, inputs));

        Assert.True(result.Succeeded, result.FailureMessage);
        Assert.Equal(expected, await fixture.Page.Locator("#current-path").InnerTextAsync());
        Assert.Equal("0", await fixture.Page.Locator("#mutations").InnerTextAsync());
        AssertBackendAccepts(Request("browser.conditional-access.open-setting", 2, inputs), result);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public async Task Guided_Conditional_Access_waits_for_delayed_nested_locations_with_the_builder_deadline(
        bool inlinePanels, bool includeLocations)
    {
        await using var fixture = await GuidedConditionalAccessFixture.CreateAsync(
            inlinePanels: inlinePanels, includeLocations: includeLocations, panelDelayMs: 2600);
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        var request = Request("browser.conditional-access.open-setting", 2,
            new { policyName = "Require MFA", section = "Conditions", condition = "Locations", view = "Include" })
            with { TimeoutSeconds = 20, NotAfterUtc = DateTime.UtcNow.AddSeconds(25) };

        var result = await session.ExecuteAsync(request);

        Assert.True(result.Succeeded, result.FailureMessage);
        Assert.Equal((includeLocations ? "Locations" : "Network") + " > Include",
            await fixture.Page.Locator("#current-path").InnerTextAsync());
        Assert.Equal("0", await fixture.Page.Locator("#mutations").InnerTextAsync());
        AssertBackendAccepts(request, result);
    }

    [Fact]
    public async Task Guided_Conditional_Access_stops_at_the_authored_deadline_when_a_nested_panel_never_arrives()
    {
        await using var fixture = await GuidedConditionalAccessFixture.CreateAsync(inlinePanels: true, panelDelayMs: 10000);
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        var request = Request("browser.conditional-access.open-setting", 2,
            new { policyName = "Require MFA", section = "Conditions", condition = "Locations", view = "Include" })
            with { TimeoutSeconds = 1, NotAfterUtc = DateTime.UtcNow.AddSeconds(2) };

        var result = await session.ExecuteAsync(request);

        Assert.False(result.Succeeded);
        Assert.Contains("deadline", result.FailureMessage, StringComparison.OrdinalIgnoreCase);
        Assert.True(fixture.Page.IsClosed);
    }

    [Fact]
    public async Task Guided_Conditional_Access_rejects_duplicate_views_inside_the_requested_panel()
    {
        await using var fixture = await GuidedConditionalAccessFixture.CreateAsync();
        await fixture.Page.EvaluateAsync("""
            () => { const original=showPanel; showPanel=name=>{ original(name); if(name==='Users'){
              const panel=document.querySelector('[data-panel="Users"]');panel.append(panel.querySelector('[role="tab"]').cloneNode(true));
            }}; }
            """);
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        var result = await session.ExecuteAsync(Request("browser.conditional-access.open-setting", 2,
            new { policyName = "Require MFA", section = "Users", view = "Include" }));
        Assert.False(result.Succeeded);
        Assert.Contains("more than one visible Include", result.FailureMessage);
        Assert.Equal("Users", await fixture.Page.Locator("#current-path").InnerTextAsync());
    }

    [Fact]
    public async Task Guided_Conditional_Access_deduplicates_a_view_in_nested_accessible_scopes()
    {
        await using var fixture = await GuidedConditionalAccessFixture.CreateAsync();
        await fixture.Page.EvaluateAsync("""
            () => { const original=showPanel; showPanel=name=>{ original(name); if(name==='Users'){
              const panel=document.querySelector('[data-panel="Users"]');const group=document.createElement('div');
              group.setAttribute('role','group');group.setAttribute('aria-label','Users');group.append(...panel.children);panel.append(group);
            }}; }
            """);
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        var result = await session.ExecuteAsync(Request("browser.conditional-access.open-setting", 2,
            new { policyName = "Require MFA", section = "Users", view = "Exclude" }));
        Assert.True(result.Succeeded, result.FailureMessage);
        Assert.Equal("Users > Exclude", await fixture.Page.Locator("#current-path").InnerTextAsync());
    }
    [Fact]
    public async Task Guided_Conditional_Access_reuses_the_open_Conditions_menu_between_navigation_steps()
    {
        await using var fixture = await GuidedConditionalAccessFixture.CreateAsync(inlinePanels: true);
        await fixture.Page.EvaluateAsync("""
            () => { const original=showPanel; showPanel=name=>{
              const card=[...document.querySelectorAll('.fxc-pricing-control')].find(c=>c.querySelector('label')?.textContent===name);
              if(name==='Conditions' && card.classList.contains('ext-alternate-selector-active')){
                document.querySelector('[data-panel="Conditions"]').hidden=true;return;
              }original(name);
            }; }
            """);
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        var request = Request("browser.conditional-access.open-setting", 2,
            new { policyName = "Require MFA", section = "Conditions", condition = "Device platforms", view = "Include" });
        Assert.True((await session.ExecuteAsync(request)).Succeeded);
        var second = await session.ExecuteAsync(request with
        {
            InvocationId = Guid.NewGuid(), InvocationConcurrencyToken = Guid.NewGuid(),
            InputsJson = JsonSerializer.Serialize(new
            { policyName = "Require MFA", section = "Conditions", condition = "Locations", view = "Exclude" })
        });
        Assert.True(second.Succeeded, second.FailureMessage);
        Assert.Equal("Locations > Exclude", await fixture.Page.Locator("#current-path").InnerTextAsync());
        Assert.Equal("0", await fixture.Page.Locator("#mutations").InnerTextAsync());
    }
    [Fact]
    public async Task Guided_Conditional_Access_waits_for_policy_editor_entry_to_receive_input()
    {
        await using var fixture = await GuidedConditionalAccessFixture.CreateAsync(
            openMode: "view-or-edit", editorOverlayMs: 750, inlinePanels: true);
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        var request = Request("browser.conditional-access.open-setting", 2,
            new { policyName = "Require MFA", section = "Conditions", condition = "Locations", view = "Include" });
        var result = await session.ExecuteAsync(request);
        Assert.True(result.Succeeded, result.FailureMessage);
        Assert.Equal("Locations > Include", await fixture.Page.Locator("#current-path").InnerTextAsync());
        Assert.Equal("0", await fixture.Page.Locator("#mutations").InnerTextAsync());
        AssertBackendAccepts(request, result);
    }
    [Fact]
    public async Task Guided_Conditional_Access_opens_the_policy_inventory_from_the_current_approved_portal_origin()
    {
        await using var fixture = await GuidedConditionalAccessFixture.CreateAsync(startFromPortalHome: true);
        await using var session = new PlaywrightWorkflowSession(fixture.Page);

        var result = await session.ExecuteAsync(Request("browser.conditional-access.open-setting", 2,
            new { policyName = "Require MFA", section = "Grant" }));

        Assert.True(result.Succeeded, result.FailureMessage);
        Assert.Equal("Grant", await fixture.Page.Locator("#current-path").InnerTextAsync());
        Assert.Contains("Microsoft_AAD_ConditionalAccess/ConditionalAccessBlade/~/Policies", fixture.Page.Url);
    }

    [Fact]
    public async Task Guided_Conditional_Access_waits_for_the_policy_settings_to_finish_rendering()
    {
        await using var fixture = await GuidedConditionalAccessFixture.CreateAsync(settingsDelayMs: 750);
        await using var session = new PlaywrightWorkflowSession(fixture.Page);

        var result = await session.ExecuteAsync(Request("browser.conditional-access.open-setting", 2,
            new { policyName = "Require MFA", section = "Grant" }));

        Assert.True(result.Succeeded, result.FailureMessage);
        Assert.Equal("Grant", await fixture.Page.Locator("#current-path").InnerTextAsync());
        Assert.Equal("0", await fixture.Page.Locator("#mutations").InnerTextAsync());
    }

    [Fact]
    public async Task Guided_Conditional_Access_outcomes_allow_zoom_wait_and_screenshot_to_finish()
    {
        await using var fixture = await GuidedConditionalAccessFixture.CreateAsync(
            panelDelayMs: 3000,
            fluentPanelControls: true);
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        var authority = Request("browser.conditional-access.open-setting", 2,
            new { policyName = "Require MFA", section = "Grant" });
        using var navigationDeadline = new CancellationTokenSource(TimeSpan.FromMilliseconds(2500));

        var navigation = await session.ExecuteAsync(authority, navigationDeadline.Token);

        Assert.True(navigation.Succeeded, navigation.FailureMessage);
        Assert.Equal(string.Empty, await fixture.Page.Locator("#panel-ready").InnerTextAsync());
        AssertBackendAccepts(authority, navigation);
        var zoomRequest = authority with
        {
            InvocationId = Guid.NewGuid(), InvocationConcurrencyToken = Guid.NewGuid(),
            ActionType = "browser.page-zoom", ActionVersion = 1,
            InputsJson = JsonSerializer.Serialize(new { zoomLevel = 80 })
        };
        var zoom = await session.ExecuteAsync(zoomRequest);
        Assert.True(zoom.Succeeded, zoom.FailureMessage);
        AssertBackendAccepts(zoomRequest, zoom);

        var wait = await session.ExecuteAsync(authority with
        {
            InvocationId = Guid.NewGuid(),
            InvocationConcurrencyToken = Guid.NewGuid(),
            ActionType = "browser.wait",
            ActionVersion = 3,
            InputsJson = JsonSerializer.Serialize(new
            {
                target = "Require multifactor authentication",
                condition = "Visible text or control appears"
            })
        });

        Assert.True(wait.Succeeded, wait.FailureMessage);
        Assert.Equal("ready", await fixture.Page.Locator("#panel-ready").InnerTextAsync());
        Assert.True(await fixture.Page.GetByRole(AriaRole.Dialog, new() { Name = "Grant controls" }).IsVisibleAsync());
        var capture = await session.ExecuteAsync(authority with
        {
            InvocationId = Guid.NewGuid(), InvocationConcurrencyToken = Guid.NewGuid(),
            ActionType = "browser.screenshot", ActionVersion = 5,
            InputsJson = JsonSerializer.Serialize(new { capture = "Grant controls", captureMode = "Visible application window" })
        });
        Assert.True(capture.Succeeded, capture.FailureMessage);
        Assert.NotEmpty(Assert.Single(capture.CapturedOutputs!).Content);
        Assert.False(fixture.Page.IsClosed);
    }

    [Fact]
    public async Task Guided_Conditional_Access_hands_started_navigation_to_the_reusable_wait_step()
    {
        await using var fixture = await GuidedConditionalAccessFixture.CreateAsync(
            grantNavigationDelayMs: 3000);
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        var authority = Request("browser.conditional-access.open-setting", 2,
            new { policyName = "Require MFA", section = "Grant" });
        using var navigationDeadline = new CancellationTokenSource(TimeSpan.FromMilliseconds(2000));

        var navigation = await session.ExecuteAsync(authority, navigationDeadline.Token);

        Assert.True(navigation.Succeeded, navigation.FailureMessage);

        var wait = await session.ExecuteAsync(authority with
        {
            InvocationId = Guid.NewGuid(),
            InvocationConcurrencyToken = Guid.NewGuid(),
            ActionType = "browser.wait",
            ActionVersion = 3,
            InputsJson = JsonSerializer.Serialize(new
            {
                target = "Require multifactor authentication",
                condition = "Visible text or control appears"
            })
        });

        Assert.True(wait.Succeeded, wait.FailureMessage);
        Assert.True(await fixture.Page.GetByText("Require multifactor authentication", new() { Exact = true }).IsVisibleAsync());
    }

    [Fact]
    public async Task Reusable_wait_uses_the_builder_action_deadline_for_a_delayed_Conditional_Access_panel()
    {
        await using var fixture = await GuidedConditionalAccessFixture.CreateAsync(panelDelayMs: 5500);
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        var authority = Request("browser.conditional-access.open-setting", 2,
            new { policyName = "Require MFA", section = "Grant" });

        var navigation = await session.ExecuteAsync(authority);
        var wait = await session.ExecuteAsync(authority with
        {
            InvocationId = Guid.NewGuid(),
            InvocationConcurrencyToken = Guid.NewGuid(),
            ActionType = "browser.wait",
            ActionVersion = 3,
            InputsJson = JsonSerializer.Serialize(new
            {
                target = "Grant control",
                condition = "Visible text or control appears"
            })
        });

        Assert.True(navigation.Succeeded, navigation.FailureMessage);
        Assert.True(wait.Succeeded, wait.FailureMessage);
        Assert.Equal("ready", await fixture.Page.Locator("#panel-ready").InnerTextAsync());
    }

    [Fact]
    public async Task Guided_Conditional_Access_uses_explicit_Locations_to_Network_compatibility_without_guessing_policy()
    {
        await using var fixture = await GuidedConditionalAccessFixture.CreateAsync(includeLocations: false);
        await using var session = new PlaywrightWorkflowSession(fixture.Page);

        var result = await session.ExecuteAsync(Request("browser.conditional-access.open-setting", 2,
            new { policyName = "Require MFA", section = "Conditions", condition = "Locations", view = "Exclude" }));

        Assert.True(result.Succeeded, result.FailureMessage);
        Assert.Equal("Network > Exclude", await fixture.Page.Locator("#current-path").InnerTextAsync());
        AssertBackendAccepts(Request("browser.conditional-access.open-setting", 2,
            new { policyName = "Require MFA", section = "Conditions", condition = "Locations", view = "Exclude" }), result);
    }

    [Theory]
    [InlineData("already-open")]
    [InlineData("view-or-edit")]
    [InlineData("stable-edit")]
    public async Task Guided_Conditional_Access_supports_existing_and_read_only_policy_opening_variants(string mode)
    {
        await using var fixture = await GuidedConditionalAccessFixture.CreateAsync(openMode: mode);
        await using var session = new PlaywrightWorkflowSession(fixture.Page);

        var result = await session.ExecuteAsync(Request("browser.conditional-access.open-setting", 2,
            new { policyName = "Require MFA", section = "Grant" }));

        Assert.True(result.Succeeded, result.FailureMessage);
        Assert.Equal("Grant", await fixture.Page.Locator("#current-path").InnerTextAsync());
        Assert.Equal("0", await fixture.Page.Locator("#mutations").InnerTextAsync());
    }

    [Fact]
    public async Task Guided_Conditional_Access_supports_the_current_Microsoft_floated_policy_blade()
    {
        await using var fixture = await GuidedConditionalAccessFixture.CreateAsync(openMode: "portal-blade");
        await using var session = new PlaywrightWorkflowSession(fixture.Page);

        var result = await session.ExecuteAsync(Request("browser.conditional-access.open-setting", 2,
            new { policyName = "Require MFA", section = "Grant" }));

        Assert.True(result.Succeeded, result.FailureMessage);
        Assert.Equal("Grant", await fixture.Page.Locator("#current-path").InnerTextAsync());
        Assert.Equal("0", await fixture.Page.Locator("#mutations").InnerTextAsync());
        Assert.False(await fixture.Page.Locator("#list").IsHiddenAsync());
    }

    [Theory]
    [InlineData("missing", "could not find the exact Conditional Access policy")]
    [InlineData("denied", "denied access to Conditional Access policies")]
    [InlineData("ambiguous", "more than one visible Conditional Access item")]
    public async Task Guided_Conditional_Access_reports_policy_lookup_failures_in_human_terms(
        string state,
        string expected)
    {
        await using var fixture = await GuidedConditionalAccessFixture.CreateAsync(policyState: state);
        await using var session = new PlaywrightWorkflowSession(fixture.Page);

        var result = await session.ExecuteAsync(Request("browser.conditional-access.open-setting", 2,
            new { policyName = "Require MFA", section = "Grant" }));

        Assert.False(result.Succeeded);
        Assert.Contains(expected, result.FailureMessage);
        Assert.DoesNotContain("selector", result.FailureMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(80)]
    [InlineData(100)]
    [InlineData(125)]
    [InlineData(137)]
    public async Task Page_Zoom_applies_the_requested_browser_scale_and_preserves_following_actions(int percent)
    {
        await using var fixture = await BrowserFixture.CreateAsync();
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        var authority = Request("browser.page-zoom", 1, new { zoomLevel = percent });

        var zoom = await session.ExecuteAsync(authority);
        var expectedLayoutWidth = (int)Math.Round(1280 / (percent / 100d));
        Assert.Equal(expectedLayoutWidth, await fixture.Page.EvaluateAsync<int>("() => window.innerWidth"));
        var click = await session.ExecuteAsync(authority with
        {
            InvocationId = Guid.NewGuid(),
            InvocationConcurrencyToken = Guid.NewGuid(),
            ActionType = "browser.click",
            ActionVersion = 3,
            InputsJson = JsonSerializer.Serialize(new { target = "Policies", area = "Conditional Access" })
        });
        Assert.Equal(expectedLayoutWidth, await fixture.Page.EvaluateAsync<int>("() => window.innerWidth"));
        var screenshot = await session.ExecuteAsync(authority with
        {
            InvocationId = Guid.NewGuid(),
            InvocationConcurrencyToken = Guid.NewGuid(),
            ActionType = "browser.screenshot",
            ActionVersion = 5,
            InputsJson = JsonSerializer.Serialize(new { capture = "Zoomed policy", captureMode = "Visible application window" })
        });

        Assert.True(zoom.Succeeded, zoom.FailureMessage);
        AssertBackendAccepts(authority, zoom);
        Assert.True(click.Succeeded, click.FailureMessage);
        Assert.True(screenshot.Succeeded, screenshot.FailureMessage);
        Assert.NotEmpty(Assert.Single(screenshot.CapturedOutputs!).Content);
        Assert.Equal(expectedLayoutWidth, await fixture.Page.EvaluateAsync<int>("() => window.innerWidth"));
    }

    [Theory]
    [InlineData(24)]
    [InlineData(201)]
    public async Task Page_Zoom_rejects_unsupported_runtime_values(int percent)
    {
        await using var fixture = await BrowserFixture.CreateAsync();
        await using var session = new PlaywrightWorkflowSession(fixture.Page);

        var result = await session.ExecuteAsync(Request("browser.page-zoom", 1, new { zoomLevel = percent }));

        Assert.False(result.Succeeded);
        Assert.Contains("between 25% and 200%", result.FailureMessage);
    }

    [Fact]
    public async Task Verify_selection_confirms_actual_control_state_without_an_authored_selector()
    {
        await using var fixture = await BrowserFixture.CreateAsync();
        await using var session = new PlaywrightWorkflowSession(fixture.Page);

        var authority = Request("browser.assert-checked", 3,
            new { control = "Require multifactor authentication", state = "Selected", area = "Policy details" });
        var selected = await session.ExecuteAsync(authority);
        var wrongState = await session.ExecuteAsync(authority with
        {
            InvocationId = Guid.NewGuid(),
            InvocationConcurrencyToken = Guid.NewGuid(),
            InputsJson = JsonSerializer.Serialize(new
            {
                control = "Require multifactor authentication",
                state = "Not selected",
                area = "Policy details"
            })
        });

        Assert.True(selected.Succeeded, selected.FailureMessage);
        Assert.False(wrongState.Succeeded);
        Assert.Contains("Browser action exceeded", wrongState.FailureMessage);
        Assert.DoesNotContain("selector", selected.OutputsJson, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Verify_selection_waits_for_the_requested_state_before_the_next_action_can_run()
    {
        await using var fixture = await BrowserFixture.CreateAsync();
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        await fixture.Page.GetByLabel("Require multifactor authentication").UncheckAsync();
        await fixture.Page.EvaluateAsync(
            "setTimeout(() => { document.querySelector('#mfa').checked = true; document.querySelector('#selection-ready').textContent = 'ready'; }, 750)");

        var result = await session.ExecuteAsync(Request("browser.assert-checked", 3,
            new { control = "Require multifactor authentication", state = "Selected", area = "Policy details" }));

        Assert.True(result.Succeeded, result.FailureMessage);
        Assert.Equal("ready", await fixture.Page.Locator("#selection-ready").InnerTextAsync());
    }

    [Fact]
    public async Task Human_intent_resolves_visible_targets_and_fields_inside_application_frames()
    {
        await using var fixture = await BrowserFixture.CreateAsync();
        await using var session = new PlaywrightWorkflowSession(fixture.Page);
        var framed = fixture.Page.FrameLocator("iframe[title='Microsoft application']");
        var authority = Request("browser.wait", 3,
            new { target = "Block legacy authentication", condition = "Control becomes available" });

        var wait = await Execute("browser.wait", 3,
            new { target = "Block legacy authentication", condition = "Control becomes available" });
        Assert.True(wait.Succeeded, wait.FailureMessage);
        var click = await Execute("browser.click", 3,
            new { target = "Block legacy authentication" });
        Assert.True(click.Succeeded, click.FailureMessage);
        Assert.Equal("selected", await framed.Locator("#frame-clicked").InnerTextAsync());

        var stableAction = await Execute("browser.click", 3,
            new { target = "Edit Microsoft-managed policy" });
        Assert.True(stableAction.Succeeded, stableAction.FailureMessage);
        Assert.Equal("selected", await framed.Locator("#stable-clicked").InnerTextAsync());

        Assert.True((await Execute("browser.fill", 3,
            new { field = "Policy description", value = "Legacy controls" })).Succeeded);
        Assert.Equal("Legacy controls", await framed.GetByLabel("Policy description").InputValueAsync());

        Assert.True((await Execute("browser.select-option", 3,
            new { field = "Policy state", option = "Report-only" })).Succeeded);
        Assert.Equal("report", await framed.GetByLabel("Policy state").InputValueAsync());

        Assert.True((await Execute("browser.find", 1,
            new { itemKind = "Text", target = "Policy settings", match = "Exact name" })).Succeeded);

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
    public async Task Human_intent_rejects_ambiguous_targets_across_visible_application_frames()
    {
        await using var fixture = await BrowserFixture.CreateAsync(duplicateApplicationFrame: true);
        await using var session = new PlaywrightWorkflowSession(fixture.Page);

        var result = await session.ExecuteAsync(Request("browser.click", 3,
            new { target = "Block legacy authentication" }));

        Assert.False(result.Succeeded);
        Assert.Contains("more than one visible item named 'Block legacy authentication'", result.FailureMessage);
        Assert.DoesNotContain("iframe", result.FailureMessage, StringComparison.OrdinalIgnoreCase);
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

        public static async Task<BrowserFixture> CreateAsync(bool duplicateApplicationFrame = false)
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
            var applicationFrame = """
                <iframe title="Microsoft application" srcdoc="
                  <main aria-label='Conditional Access policies'>
                    <h2>Policy settings</h2>
                    <button onclick=&quot;document.querySelector('#frame-clicked').textContent='selected'&quot;>Block legacy authentication</button>
                    <button style='display:block' onclick=&quot;document.querySelector('#top-edit-clicked').textContent='selected'&quot;>Edit</button><div id='top-edit-clicked'></div>
                    <button style='display:block;margin-top:20px'>Edit</button>
                    <button style='display:block;margin-top:20px' data-telemetryname='Edit Microsoft-managed policy' onclick=&quot;document.querySelector('#stable-clicked').textContent='selected'&quot;>Edit</button>
                    <div id='frame-clicked'></div><div id='stable-clicked'></div>
                    <label id='conditional-access-users'>Users</label>
                    <span role='button' tabindex='0' aria-labelledby='conditional-access-users users-current-value' onclick=&quot;document.querySelector('#users-setting-opened').textContent='opened'&quot;>Current tenant-wide assignment</span>
                    <div id='users-setting-opened'></div>
                    <label id='conditional-access-grant'>Grant *</label>
                    <span role='button' tabindex='0' aria-labelledby='conditional-access-grant grant-current-value' onclick=&quot;document.querySelector('#grant-setting-opened').textContent='opened'&quot;>Current access decision</span>
                    <div id='grant-setting-opened'></div>
                    <label for='policy-description'>Policy description</label><input id='policy-description'>
                    <label for='policy-state'>Policy state</label>
                    <select id='policy-state'><option value='off'>Off</option><option value='report'>Report-only</option></select>
                  </main>">
                </iframe>
                """;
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
                <section role="region" aria-label="Policy details"><h2>Grant controls</h2><input id="mfa" type="checkbox" checked><label for="mfa">Require multifactor authentication</label><output id="selection-ready"></output></section>
                </body></html>
                """ + applicationFrame + (duplicateApplicationFrame ? applicationFrame : string.Empty));
            await page.Locator("iframe[title='Microsoft application']").First.WaitForAsync();
            return new(playwright, browser, page);
        }

        public async ValueTask DisposeAsync()
        {
            await _browser.CloseAsync();
            _playwright.Dispose();
        }
    }

    private static void AssertBackendAccepts(ArtimationNativeActionRequest request, ArtimationNativeActionResult result)
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(request.InputsJson)!.AsObject();
        node["id"] = "action";
        node["type"] = "action";
        node["actionType"] = request.ActionType;
        node["actionVersion"] = request.ActionVersion;
        var graph = new System.Text.Json.Nodes.JsonObject
        {
            ["graphVersion"] = 2,
            ["entryNodeId"] = "action",
            ["variables"] = new System.Text.Json.Nodes.JsonArray(),
            ["outputs"] = new System.Text.Json.Nodes.JsonArray(),
            ["nodes"] = new System.Text.Json.Nodes.JsonArray(node)
        };
        var plan = ArtimationWorkflowCompiler.Compile(2, graph.ToJsonString(), "Web", "browser.microsoft-entra").Plan;
        var model = ArtimationSchedulingModel.Create(plan);
        var started = DateTime.UtcNow;
        var action = Assert.Single(ArtimationWorkflowScheduler.PlanNext(model, "{}", [], started, started).Actions);
        var canonical = ArtimationInvocationRules.CanonicalObject(result.OutputsJson, 65536);
        var observation = new ArtimationScheduleObservation(action.FramePath, action.NodeId,
            action.ActionType, action.ActionVersion, action.InputFingerprint, "Succeeded", canonical,
            ArtimationInvocationRules.OutcomeFingerprint(true, canonical, null, null), null, null, started, started);
        // Both official collection and Recipe Test Run replay native outcomes against this immutable contract.
        Assert.Equal("Succeeded", ArtimationWorkflowScheduler.PlanNext(model, "{}", [observation], started, started).State);
    }
    private sealed class GuidedConditionalAccessFixture : IAsyncDisposable
    {
        private readonly IPlaywright _playwright;
        private readonly IBrowser _browser;
        public IPage Page { get; }

        private GuidedConditionalAccessFixture(IPlaywright playwright, IBrowser browser, IPage page) =>
            (_playwright, _browser, Page) = (playwright, browser, page);

        public static async Task<GuidedConditionalAccessFixture> CreateAsync(
            bool includeLocations = true,
            string openMode = "direct",
            string policyState = "available",
            bool startFromPortalHome = false,
            int settingsDelayMs = 0,
            int panelDelayMs = 0,
            bool fluentPanelControls = false,
            int grantNavigationDelayMs = 0, bool inlinePanels = false, int editorOverlayMs = 0)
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
            var locationControl = includeLocations
                ? "<label id='ca-locations'>Locations</label><span role='button' tabindex='0' aria-labelledby='ca-locations' onclick=\"showPanel('Locations')\">Configured locations</span>"
                : string.Empty;
            var policyList = policyState switch
            {
                "missing" => "<button>Policies</button><div role='status'>No policies found</div>",
                "denied" => "<button>Policies</button><div role='alert'>Access denied</div>",
                "ambiguous" => "<button onclick=\"openPolicy()\">Require MFA</button><button onclick=\"openPolicy()\">Require MFA</button>",
                _ => "<button id='policy' onclick=\"openPolicy()\">Require MFA</button>"
            };
            var alreadyOpen = openMode == "already-open" ? string.Empty : "hidden";
            var settingsHidden = settingsDelayMs > 0 ? "hidden" : string.Empty;
            var revealSettings = settingsDelayMs > 0
                ? $";setTimeout(()=>document.querySelector('#settings').hidden=false,{settingsDelayMs})"
                : string.Empty;
            var policyOpen = openMode switch
            {
                "view-or-edit" => "document.querySelector('#detail').hidden=false" + revealSettings,
                "stable-edit" => "document.querySelector('#stable-detail').hidden=false" + revealSettings,
                "portal-blade" => "document.querySelector('#portal-detail').hidden=false" + revealSettings,
                _ => "document.querySelector('#editor').hidden=false" + revealSettings
            };
            if (editorOverlayMs > 0)
                policyOpen += $";document.querySelector('#editor-overlay').hidden=false;setTimeout(()=>document.querySelector('#editor-overlay').hidden=true,{editorOverlayMs})";
            var editorIdentity = openMode == "portal-blade"
                ? "<label for='policy-name'>Name</label><input id='policy-name' value='Require MFA'>"
                : "<h1>Require MFA</h1>";
            var grantControl = grantNavigationDelayMs > 0
                ? "<label id='ca-grant'>Grant *</label><a role='button' aria-labelledby='ca-grant' href='https://portal.example.com/grant-panel'>1 control selected</a>"
                : openMode == "portal-blade"
                ? "<div class='fxc-pricing-control msportalfx-form-formelement'><label>Grant * required</label><span role='button' tabindex='0' onclick=\"showPanel('Grant')\">1 control selected</span></div>"
                : "<label id='ca-grant'>Grant *</label><span role='button' tabindex='0' aria-labelledby='ca-grant' onclick=\"showPanel('Grant')\">Current grant</span>";
            var hidePolicyList = openMode == "portal-blade"
                ? string.Empty
                : "document.querySelector('#list').hidden=true;";
            var markup = """
                <!doctype html><html><body>
                <div id="list">__POLICY_LIST__</div>
                <div id="editor-overlay" style="position:fixed;inset:0;z-index:999;background:transparent" hidden></div>
                <section id="detail" hidden><h1>Require MFA</h1><button onclick="showEditor()">View or edit</button></section>
                <section id="stable-detail" hidden><h1>Require MFA</h1><button data-telemetryname="Edit Microsoft-managed policy" onclick="showEditor()">Edit</button><button>Edit</button></section>
                <section id="portal-detail" hidden><div>Require MFA</div><span tabindex="0" onclick="showEditor()">View or Edit</span></section>
                <main id="editor" __EDITOR_HIDDEN__>
                  __EDITOR_IDENTITY__
                  <div id="settings" __SETTINGS_HIDDEN__>
                  <label id="ca-users">Users</label><span role="button" tabindex="0" aria-labelledby="ca-users" onclick="showPanel('Users')">Current users</span>
                  <label id="ca-targets">Target resources</label><span role="button" tabindex="0" aria-labelledby="ca-targets" onclick="showPanel('Target resources')">Current resources</span>
                  <label id="ca-network">Network</label><span role="button" tabindex="0" aria-labelledby="ca-network" onclick="showPanel('Network')">Current network</span>
                  <label id="ca-conditions">Conditions</label><span role="button" tabindex="0" aria-labelledby="ca-conditions" onclick="showPanel('Conditions')">Configured conditions</span>
                  __GRANT_CONTROL__
                  <label id="ca-session">Session *</label><span role="button" tabindex="0" aria-labelledby="ca-session" onclick="showPanel('Session')">Current session</span>
                  <section role="region" aria-label="Conditions" data-panel="Conditions" hidden>
                    <label id="ca-platforms">Device platforms</label><span role="button" tabindex="0" aria-labelledby="ca-platforms" onclick="showPanel('Device platforms')">Configured platforms</span>
                    __LOCATION_CONTROL__
                    <label id="ca-client-apps">Client apps</label><span role="button" tabindex="0" aria-labelledby="ca-client-apps" onclick="showPanel('Client apps')">Configured clients</span>
                    <label id="ca-device-filter">Filter for devices</label><span role="button" tabindex="0" aria-labelledby="ca-device-filter" onclick="showPanel('Filter for devices')">Not configured</span>
                    <label id="ca-auth-flows">Authentication flows</label><span role="button" tabindex="0" aria-labelledby="ca-auth-flows" onclick="showPanel('Authentication flows')">Not configured</span>
                  </section>
                  <div id="panels"></div><output id="panel-ready"></output>
                  <output id="current-path"></output><output id="mutations">0</output>
                  </div>
                </main>
                <script>
                  const withViews=new Set(['Users','Target resources','Network','Device platforms','Locations']);
                  function openPolicy(){__HIDE_POLICY_LIST____POLICY_OPEN__}
                  function showEditor(){document.querySelector('#detail').hidden=true;document.querySelector('#stable-detail').hidden=true;document.querySelector('#portal-detail').hidden=true;document.querySelector('#editor').hidden=false}
                  function showPanel(name){
                    const render=()=>{document.querySelectorAll('[data-panel]').forEach(panel=>panel.hidden=true);
                      let panel=document.querySelector('[data-panel="'+name+'"]');
                      if(!panel){panel=document.createElement(__FLUENT_PANEL__?'div':'section');panel.setAttribute('role',__FLUENT_PANEL__?'dialog':'region');panel.setAttribute('aria-label',__FLUENT_PANEL__?name+' controls':name);panel.dataset.panel=name;
                        if(__FLUENT_PANEL__){const title=document.createElement('div');title.textContent=name+' controls';panel.append(title);const control=document.createElement('span');control.tabIndex=0;control.textContent='Require multifactor authentication';panel.append(control)}
                        else if(withViews.has(name)){for(const view of ['Include','Exclude']){const button=document.createElement('button');button.setAttribute('role','tab');button.textContent=view;button.onclick=()=>document.querySelector('#current-path').textContent=name+' > '+view;panel.append(button)}}
                        else {const control=document.createElement('input');control.type='checkbox';control.setAttribute('aria-label',name+' control');panel.append(control)}
                        document.querySelector('#panels').append(panel)}
                      panel.hidden=false;document.querySelector('#current-path').textContent=name;document.querySelector('#panel-ready').textContent='ready';};
                    if(__PANEL_DELAY__>0)setTimeout(render,__PANEL_DELAY__);else render();
                  }
                </script>
                </body></html>
                """;
            markup = markup.Replace("__LOCATION_CONTROL__", locationControl, StringComparison.Ordinal)
                .Replace("__POLICY_LIST__", policyList, StringComparison.Ordinal)
                .Replace("__EDITOR_HIDDEN__", alreadyOpen, StringComparison.Ordinal)
                .Replace("__SETTINGS_HIDDEN__", settingsHidden, StringComparison.Ordinal)
                .Replace("__EDITOR_IDENTITY__", editorIdentity, StringComparison.Ordinal)
                .Replace("__GRANT_CONTROL__", grantControl, StringComparison.Ordinal)
                .Replace("__PANEL_DELAY__", panelDelayMs.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal)
                .Replace("__FLUENT_PANEL__", fluentPanelControls ? "true" : "false", StringComparison.Ordinal)
                .Replace("__HIDE_POLICY_LIST__", hidePolicyList, StringComparison.Ordinal)
                .Replace("__POLICY_OPEN__", policyOpen, StringComparison.Ordinal);
            if (inlinePanels)
            {
                // Entra's inline editor uses unnamed sibling panes and active setting cards.
                var inlineMarkup = """
                    <script>
                    const settings=document.querySelector('#settings');
                    for(const label of [...settings.querySelectorAll('label')]){
                      const action=label.nextElementSibling;
                      const card=document.createElement('div');card.className='fxc-pricing-control';
                      label.before(card);card.append(label,action);
                    }
                    const conditionsPane=settings.querySelector('[data-panel="Conditions"]');
                    conditionsPane.removeAttribute('role');conditionsPane.removeAttribute('aria-label');
                    conditionsPane.className='ext-policyblade-pane';
                    const group=document.createElement('div');group.className='ext-policyblade-panegroup';
                    const rootPane=document.createElement('div');rootPane.className='ext-policyblade-pane';
                    const cards=[...settings.children].filter(n=>n.classList.contains('fxc-pricing-control'));
                    rootPane.append(...cards);group.append(rootPane,conditionsPane);settings.prepend(group);
                    const unrelated=document.createElement('aside');
                    unrelated.innerHTML='<button role="tab">Include</button><button role="tab">Exclude</button>';
                    unrelated.onclick=()=>document.querySelector('#mutations').textContent='1';settings.append(unrelated);
                    showPanel=function(name){
                      const card=[...group.querySelectorAll('.fxc-pricing-control')].find(c=>c.querySelector('label')?.textContent.replace(' *','')===name);
                      const parent=card.closest('.ext-policyblade-pane');
                      [...parent.querySelectorAll('.fxc-pricing-control')].forEach(c=>c.classList.remove('ext-alternate-selector-active'));
                      card.classList.add('ext-alternate-selector-active');
                      const render=()=>{
                        let pane=conditionsPane;
                        if(name!=='Conditions'){
                          pane=document.createElement('div');pane.className='ext-policyblade-pane';pane.dataset.panel=name;
                          if(withViews.has(name)){
                            const tabs=document.createElement('div');tabs.setAttribute('role','tablist');
                            for(const view of ['Include','Exclude']){
                              const tab=document.createElement('button');tab.setAttribute('role','tab');tab.textContent=view;
                              tab.onclick=()=>{document.querySelector('#current-path').textContent=name+' > '+view;tab.setAttribute('aria-selected','true')};tabs.append(tab);
                            }pane.append(tabs);
                          }else{const input=document.createElement('input');input.type='checkbox';input.setAttribute('aria-label',name+' control');pane.append(input)}
                        }
                        for(let n=parent.nextElementSibling;n;n=n.nextElementSibling)n.hidden=true;
                        parent.after(pane);pane.hidden=false;
                        document.querySelector('#current-path').textContent=name;document.querySelector('#panel-ready').textContent='ready';
                      };
                      if(__PANEL_DELAY__>0)setTimeout(render,__PANEL_DELAY__);else render();
                    };
                    </script>
                    """;
                markup = markup.Replace("</body>", inlineMarkup.Replace("__PANEL_DELAY__",
                    panelDelayMs.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal) + "</body>", StringComparison.Ordinal);
            }
            if (grantNavigationDelayMs > 0)
            {
                await page.RouteAsync("https://portal.example.com/grant-panel", async route =>
                {
                    await Task.Delay(grantNavigationDelayMs);
                    await route.FulfillAsync(new()
                    {
                        Status = 200,
                        ContentType = "text/html",
                        Body = "<!doctype html><html><body><main><h1>Grant controls</h1><span>Require multifactor authentication</span></main></body></html>"
                    });
                });
            }
            if (startFromPortalHome)
            {
                await page.RouteAsync("https://portal.example.com/**", async route =>
                {
                    var path = new Uri(route.Request.Url).AbsolutePath;
                    await route.FulfillAsync(new()
                    {
                        Status = 200,
                        ContentType = "text/html",
                        Body = path == "/home" ? "<!doctype html><html><body><h1>Microsoft portal home</h1></body></html>" : markup
                    });
                });
                await page.GotoAsync("https://portal.example.com/home", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
            }
            else
                await page.SetContentAsync(markup);
            return new(playwright, browser, page);
        }

        public async ValueTask DisposeAsync()
        {
            await _browser.CloseAsync();
            _playwright.Dispose();
        }
    }
}
