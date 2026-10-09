using Arty.Application.Artimation.Workflow;
using Microsoft.Playwright;

namespace Arty.Artimation.WebRunner;

internal static class PlaywrightConditionalAccessNavigator
{
    private static readonly IReadOnlySet<string> Sections =
        new HashSet<string>(ArtimationConditionalAccessNavigationRules.Sections, StringComparer.OrdinalIgnoreCase);
    private static readonly IReadOnlySet<string> Conditions =
        new HashSet<string>(ArtimationConditionalAccessNavigationRules.Conditions, StringComparer.OrdinalIgnoreCase);

    internal static async Task<string> NavigateAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        ArtimationConditionalAccessNavigationIntent intent,
        CancellationToken cancellationToken)
    {
        var policyOpen = await IsPolicyIdentityVisibleAsync(
            page, allowedHosts, intent.PolicyName, cancellationToken);
        if (!policyOpen)
        {
            var policy = await TryResolvePolicyAsync(page, allowedHosts, intent.PolicyName, cancellationToken);
            if (policy is null)
            {
                await OpenPoliciesAsync(page, allowedHosts, cancellationToken);
                policy = await WaitForPolicyAsync(page, allowedHosts, intent.PolicyName, cancellationToken);
            }
            await policy.ClickAsync().WaitAsync(cancellationToken);
            await WaitForPolicyIdentityAsync(page, allowedHosts, intent.PolicyName, cancellationToken);
        }

        if (!await IsSectionAvailableAsync(
                page,
                allowedHosts,
                intent.Section,
                cancellationToken,
                TimeSpan.FromSeconds(2)))
            await OpenPolicyEditorAsync(page, allowedHosts, cancellationToken);

        await WaitForPolicyIdentityAsync(page, allowedHosts, intent.PolicyName, cancellationToken);

        var resolvedPath = new List<string> { intent.Section };
        var panel = intent.Section;
        if (intent.Section == "Conditions" && intent.Condition == "Locations")
        {
            if (await TryOpenSettingAsync(page, allowedHosts, "Conditions", Sections, cancellationToken, waitForPanelReady: true) &&
                await TryOpenSettingAsync(page, allowedHosts, "Locations", Conditions, cancellationToken, waitForPanelReady: intent.View is not null))
            {
                panel = "Locations";
                resolvedPath.Add("Locations");
            }
            else
            {
                if (!await TryOpenSettingAsync(page, allowedHosts, "Network", Sections, cancellationToken, waitForPanelReady: intent.View is not null))
                    throw new PlaywrightSemanticTargetException(
                        "The requested Locations view is unavailable in this Microsoft portal version.");
                panel = "Network";
                resolvedPath.Clear();
                resolvedPath.Add("Network (Locations compatibility)");
            }
        }
        else
        {
            await OpenSettingAsync(page, allowedHosts, intent.Section, Sections, cancellationToken,
                waitForPanelReady: intent.Condition is not null || intent.View is not null);
            if (intent.Condition is not null)
            {
                await OpenSettingAsync(page, allowedHosts, intent.Condition, Conditions, cancellationToken,
                    waitForPanelReady: intent.View is not null);
                panel = intent.Condition;
                resolvedPath.Add(intent.Condition);
            }
        }

        if (intent.View is not null)
        {
            var tab = await PlaywrightSemanticLocator.ResolveConditionalAccessViewAsync(
                page, allowedHosts, panel, intent.View, cancellationToken);
            await tab.ClickAsync().WaitAsync(cancellationToken);
            await tab.WaitForAsync(new() { State = WaitForSelectorState.Visible }).WaitAsync(cancellationToken);
            resolvedPath.Add(intent.View);
            await page.EvaluateAsync("() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))")
                .WaitAsync(cancellationToken);
        }

        return string.Join(" > ", resolvedPath);
    }

    private static async Task OpenPoliciesAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        CancellationToken cancellationToken)
    {
        if (await TryOpenPoliciesRouteAsync(page, allowedHosts, cancellationToken))
            return;

        var conditionalAccess = await TryResolveVisibleAsync(
            page, allowedHosts, "Conditional Access", cancellationToken, [AriaRole.Link, AriaRole.Button, AriaRole.Treeitem]);
        if (conditionalAccess is not null)
            await conditionalAccess.ClickAsync().WaitAsync(cancellationToken);

        var policies = await WaitForVisibleAsync(
            page, allowedHosts, "Policies", cancellationToken,
            [AriaRole.Link, AriaRole.Button, AriaRole.Tab, AriaRole.Treeitem],
            TimeSpan.FromSeconds(10),
            "ARTY could not open the Conditional Access policy inventory in the current Microsoft portal.");
        await policies.ClickAsync().WaitAsync(cancellationToken);
    }

    private static async Task<bool> TryOpenPoliciesRouteAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(page.Url, UriKind.Absolute, out var current) ||
            current.Scheme is not ("https" or "http") ||
            !await PlaywrightSemanticLocator.IsAdmittedAsync(page.MainFrame, allowedHosts, cancellationToken))
            return false;

        var destination = new UriBuilder(current)
        {
            Path = "/",
            Query = string.Empty,
            Fragment = "view/Microsoft_AAD_ConditionalAccess/ConditionalAccessBlade/~/Policies"
        }.Uri.AbsoluteUri;
        await page.GotoAsync(destination, new() { WaitUntil = WaitUntilState.DOMContentLoaded })
            .WaitAsync(cancellationToken);
        return true;
    }

    private static async Task<ILocator> WaitForPolicyAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string policyName,
        CancellationToken cancellationToken)
    {
        using var search = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        search.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            while (true)
            {
                search.Token.ThrowIfCancellationRequested();
                if (await HasExactVisibleTextAsync(page, allowedHosts, "Access denied", search.Token))
                    throw new PlaywrightSemanticTargetException(
                        "Microsoft Entra denied access to Conditional Access policies for the current user and tenant.");
                if (await HasExactVisibleTextAsync(page, allowedHosts, "No policies found", search.Token))
                    throw new PlaywrightSemanticTargetException(
                        $"ARTY could not find the exact Conditional Access policy '{Safe(policyName)}' in the current tenant.");
                var policy = await TryResolvePolicyAsync(page, allowedHosts, policyName, search.Token);
                if (policy is not null) return policy;
                await Task.Delay(150, search.Token);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new PlaywrightSemanticTargetException(
                $"ARTY could not find the exact Conditional Access policy '{Safe(policyName)}' in the current tenant.");
        }
    }

    private static Task<ILocator?> TryResolvePolicyAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string policyName,
        CancellationToken cancellationToken) =>
        TryResolveVisibleAsync(page, allowedHosts, policyName, cancellationToken,
            [AriaRole.Link, AriaRole.Button, AriaRole.Row]);

    private static async Task WaitForPolicyIdentityAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string policyName,
        CancellationToken cancellationToken)
    {
        using var probe = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        probe.CancelAfter(TimeSpan.FromSeconds(10));
        try
        {
            while (true)
            {
                probe.Token.ThrowIfCancellationRequested();
                if (await IsPolicyIdentityVisibleAsync(page, allowedHosts, policyName, probe.Token)) return;
                await Task.Delay(150, probe.Token);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new PlaywrightSemanticTargetException(
                $"ARTY opened the Conditional Access policy but could not confirm the exact policy '{Safe(policyName)}'.");
        }
    }

    private static async Task<bool> IsPolicyIdentityVisibleAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string policyName,
        CancellationToken cancellationToken)
    {
        foreach (var frame in page.Frames.ToArray())
        {
            if (!await PlaywrightSemanticLocator.IsAdmittedAsync(frame, allowedHosts, cancellationToken)) continue;

            var nameFields = frame.GetByRole(AriaRole.Textbox, new() { Name = "Name", Exact = true });
            var nameFieldCount = await nameFields.CountAsync().WaitAsync(cancellationToken);
            for (var index = 0; index < Math.Min(nameFieldCount, 20); index++)
            {
                var field = nameFields.Nth(index);
                if (!await field.IsVisibleAsync().WaitAsync(cancellationToken)) continue;
                if (string.Equals(
                        await field.InputValueAsync().WaitAsync(cancellationToken),
                        policyName,
                        StringComparison.Ordinal))
                    return true;
            }

            var headings = frame.GetByRole(AriaRole.Heading, new() { Name = policyName, Exact = true });
            var headingCount = await headings.CountAsync().WaitAsync(cancellationToken);
            for (var index = 0; index < Math.Min(headingCount, 20); index++)
                if (await headings.Nth(index).IsVisibleAsync().WaitAsync(cancellationToken)) return true;

            // The current Entra blade renders the selected policy title as a plain
            // non-interactive element while leaving the policy-list button visible
            // in a separate floated frame. Accept only the non-interactive title so
            // the list row cannot be mistaken for an opened policy.
            var exactText = frame.GetByText(policyName, new() { Exact = true });
            var exactTextCount = await exactText.CountAsync().WaitAsync(cancellationToken);
            for (var index = 0; index < Math.Min(exactTextCount, 50); index++)
            {
                var candidate = exactText.Nth(index);
                if (!await candidate.IsVisibleAsync().WaitAsync(cancellationToken)) continue;
                var interactive = await candidate.EvaluateAsync<bool>(
                    "element => { const role=(element.getAttribute('role')||'').toLowerCase(); const tag=element.tagName.toLowerCase(); return role==='button'||role==='link'||role==='row'||tag==='button'||tag==='a'; }")
                    .WaitAsync(cancellationToken);
                if (!interactive) return true;
            }
        }
        return false;
    }

    private static async Task OpenPolicyEditorAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        CancellationToken cancellationToken)
    {
        using var probe = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        probe.CancelAfter(TimeSpan.FromSeconds(10));
        try
        {
            while (true)
            {
                probe.Token.ThrowIfCancellationRequested();
                foreach (var name in new[] { "View or Edit", "View or edit", "Edit Microsoft-managed policy", "Edit" })
                {
                    var action = await TryResolveVisibleAsync(page, allowedHosts, name, probe.Token,
                        [AriaRole.Button, AriaRole.Link]);
                    if (action is null && name.StartsWith("View or ", StringComparison.Ordinal))
                        action = await TryResolveExactVisibleTextAsync(page, allowedHosts, name, probe.Token);
                    if (action is null) continue;
                    await action.ClickAsync().WaitAsync(probe.Token);
                    return;
                }
                await Task.Delay(150, probe.Token);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new PlaywrightSemanticTargetException(
                "ARTY opened the policy but could not find its read-only configuration view.");
        }
    }

    private static async Task<bool> IsSectionAvailableAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string section,
        CancellationToken cancellationToken,
        TimeSpan? timeout = null)
    {
        using var probe = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        probe.CancelAfter(timeout ?? TimeSpan.FromMilliseconds(500));
        try
        {
            _ = await PlaywrightSemanticLocator.ResolveConditionalAccessSettingAsync(
                page, allowedHosts, section, probe.Token, Sections);
            return true;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { return false; }
    }

    private static async Task OpenSettingAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string setting,
        IReadOnlySet<string> allowed,
        CancellationToken cancellationToken,
        bool waitForPanelReady)
    {
        if (!waitForPanelReady)
        {
            var finalControl = await PlaywrightSemanticLocator.ResolveConditionalAccessSettingAsync(
                page, allowedHosts, setting, cancellationToken, allowed);

            // The final semantic click selects the user-requested control and then yields to the
            // reusable Builder Wait For action, which owns readiness and its configured deadline.
            // Microsoft portal blades can keep a locator click's navigation signal open while the
            // selected panel is already visible. Dispatch the admitted visible target through the
            // page pointer so the following reusable Builder Wait For action owns readiness and time.
            await ClickAndYieldAsync(page, finalControl, cancellationToken);
            return;
        }

        var framesBeforeClick = page.Frames.ToHashSet();
        var controlsBeforeClick = await CaptureVisiblePanelControlSignaturesAsync(
            page, allowedHosts, cancellationToken);
        var control = await PlaywrightSemanticLocator.ResolveConditionalAccessSettingAsync(
            page, allowedHosts, setting, cancellationToken, allowed);
        await ClickAndYieldAsync(page, control, cancellationToken);
        await WaitForPanelReadyAsync(
            page, allowedHosts, setting, framesBeforeClick, controlsBeforeClick, cancellationToken);
    }

    private static async Task ClickAndYieldAsync(
        IPage page,
        ILocator control,
        CancellationToken cancellationToken)
    {
        await control.ScrollIntoViewIfNeededAsync().WaitAsync(cancellationToken);
        var bounds = await control.BoundingBoxAsync().WaitAsync(cancellationToken);
        if (bounds is null || bounds.Width <= 0 || bounds.Height <= 0)
            throw new PlaywrightSemanticTargetException(
                "The requested Conditional Access setting is not currently available to select.");

        await page.Mouse.ClickAsync(
                bounds.X + bounds.Width / 2,
                bounds.Y + bounds.Height / 2)
            .WaitAsync(cancellationToken);
    }

    private static async Task WaitForPanelReadyAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string panel,
        IReadOnlySet<IFrame> framesBeforeClick,
        IReadOnlyDictionary<IFrame, IReadOnlySet<string>> controlsBeforeClick,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var frame in page.Frames.ToArray())
            {
                if (!await PlaywrightSemanticLocator.IsAdmittedAsync(
                        frame, allowedHosts, cancellationToken)) continue;

                if (!framesBeforeClick.Contains(frame) &&
                    await HasVisiblePanelControlAsync(frame.Locator("body"), cancellationToken))
                    return;

                var visibleControls = await CaptureVisiblePanelControlSignaturesAsync(
                    frame.Locator("body"), cancellationToken);
                if (visibleControls.Count > 0 &&
                    (!controlsBeforeClick.TryGetValue(frame, out var previousControls) ||
                     visibleControls.Any(signature => !previousControls.Contains(signature))))
                    return;

                foreach (var role in new[]
                         {
                             AriaRole.Dialog, AriaRole.Region, AriaRole.Form, AriaRole.Group
                         })
                {
                    var candidates = frame.GetByRole(
                        role, new() { Name = panel, Exact = true });
                    var count = await candidates.CountAsync().WaitAsync(cancellationToken);
                    for (var index = 0; index < Math.Min(count, 20); index++)
                    {
                        var candidate = candidates.Nth(index);
                        if (await candidate.IsVisibleAsync().WaitAsync(cancellationToken) &&
                            await HasVisiblePanelControlAsync(candidate, cancellationToken))
                            return;
                    }
                }

                var headings = frame.GetByRole(
                    AriaRole.Heading, new() { Name = panel, Exact = true });
                var headingCount = await headings.CountAsync().WaitAsync(cancellationToken);
                for (var index = 0; index < Math.Min(headingCount, 20); index++)
                {
                    var heading = headings.Nth(index);
                    if (!await heading.IsVisibleAsync().WaitAsync(cancellationToken)) continue;
                    var surface = heading.Locator(
                        "xpath=ancestor-or-self::*[self::main or self::section or @role='dialog' or @role='region' or @role='form'][1]");
                    if (await surface.CountAsync().WaitAsync(cancellationToken) == 1 &&
                        await HasVisiblePanelControlAsync(surface, cancellationToken))
                        return;
                }
            }
            await Task.Delay(150, cancellationToken);
        }
    }

    private static async Task<bool> HasVisiblePanelControlAsync(
        ILocator surface,
        CancellationToken cancellationToken)
    {
        var controls = surface.Locator(
            "input,select,textarea,button,a,[role='button'],[role='link'],[role='checkbox'],[role='radio'],[role='switch'],[role='tab'],[role='option'],[role='combobox'],[role='listbox'],[role='menuitem'],[role='treeitem'],[contenteditable='true'],[tabindex]:not([tabindex='-1'])");
        var count = await controls.CountAsync().WaitAsync(cancellationToken);
        for (var index = 0; index < Math.Min(count, 100); index++)
        {
            var control = controls.Nth(index);
            if (!await control.IsVisibleAsync().WaitAsync(cancellationToken)) continue;
            if (string.Equals(
                    await control.GetAttributeAsync("aria-disabled").WaitAsync(cancellationToken),
                    "true",
                    StringComparison.OrdinalIgnoreCase)) continue;
            return true;
        }
        return false;
    }

    private static async Task<IReadOnlyDictionary<IFrame, IReadOnlySet<string>>>
        CaptureVisiblePanelControlSignaturesAsync(
            IPage page,
            IReadOnlySet<string> allowedHosts,
            CancellationToken cancellationToken)
    {
        var result = new Dictionary<IFrame, IReadOnlySet<string>>();
        foreach (var frame in page.Frames.ToArray())
        {
            if (!await PlaywrightSemanticLocator.IsAdmittedAsync(
                    frame, allowedHosts, cancellationToken)) continue;
            result[frame] = await CaptureVisiblePanelControlSignaturesAsync(
                frame.Locator("body"), cancellationToken);
        }
        return result;
    }

    private static async Task<IReadOnlySet<string>> CaptureVisiblePanelControlSignaturesAsync(
        ILocator surface,
        CancellationToken cancellationToken)
    {
        var controls = surface.Locator(
            "input,select,textarea,button,a,[role='button'],[role='link'],[role='checkbox'],[role='radio'],[role='switch'],[role='tab'],[role='option'],[role='combobox'],[role='listbox'],[role='menuitem'],[role='treeitem'],[contenteditable='true'],[tabindex]:not([tabindex='-1'])");
        var count = await controls.CountAsync().WaitAsync(cancellationToken);
        var result = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < Math.Min(count, 250); index++)
        {
            var control = controls.Nth(index);
            if (!await control.IsVisibleAsync().WaitAsync(cancellationToken)) continue;
            if (string.Equals(
                    await control.GetAttributeAsync("aria-disabled").WaitAsync(cancellationToken),
                    "true",
                    StringComparison.OrdinalIgnoreCase)) continue;
            var signature = await control.EvaluateAsync<string>(
                "element => { const path=[]; let current=element; for(let depth=0; current && depth<16; depth++, current=current.parentElement){ let position=1; for(let sibling=current.previousElementSibling; sibling; sibling=sibling.previousElementSibling) position++; path.push(current.tagName.toLowerCase()+':' + position); } return path.reverse().join('/')+'|'+element.tagName.toLowerCase()+'|'+(element.getAttribute('role')||''); }")
                .WaitAsync(cancellationToken);
            result.Add(signature);
        }
        return result;
    }

    private static async Task<bool> TryOpenSettingAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string setting,
        IReadOnlySet<string> allowed,
        CancellationToken cancellationToken,
        bool waitForPanelReady,
        int seconds = 2)
    {
        using var probe = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        probe.CancelAfter(TimeSpan.FromSeconds(seconds));
        try
        {
            await OpenSettingAsync(page, allowedHosts, setting, allowed, probe.Token, waitForPanelReady);
            return true;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { return false; }
    }

    private static async Task<ILocator> WaitForVisibleAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string name,
        CancellationToken cancellationToken,
        IReadOnlyList<AriaRole> roles,
        TimeSpan timeout,
        string failureMessage)
    {
        using var probe = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        probe.CancelAfter(timeout);
        try
        {
            while (true)
            {
                probe.Token.ThrowIfCancellationRequested();
                var resolved = await TryResolveVisibleAsync(page, allowedHosts, name, probe.Token, roles);
                if (resolved is not null) return resolved;
                await Task.Delay(150, probe.Token);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new PlaywrightSemanticTargetException(failureMessage);
        }
    }

    private static async Task<ILocator?> TryResolveExactVisibleTextAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string text,
        CancellationToken cancellationToken)
    {
        ILocator? match = null;
        foreach (var frame in page.Frames.ToArray())
        {
            if (!await PlaywrightSemanticLocator.IsAdmittedAsync(frame, allowedHosts, cancellationToken)) continue;
            var candidates = frame.GetByText(text, new() { Exact = true });
            var count = await candidates.CountAsync().WaitAsync(cancellationToken);
            for (var index = 0; index < Math.Min(count, 50); index++)
            {
                var candidate = candidates.Nth(index);
                if (!await candidate.IsVisibleAsync().WaitAsync(cancellationToken)) continue;
                if (match is not null)
                    throw new PlaywrightSemanticTargetException(
                        $"ARTY found more than one visible Microsoft action named '{Safe(text)}'.");
                match = candidate;
            }
        }
        return match;
    }

    private static async Task<ILocator?> TryResolveVisibleAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string name,
        CancellationToken cancellationToken,
        IReadOnlyList<AriaRole> roles)
    {
        ILocator? match = null;
        foreach (var frame in page.Frames.ToArray())
        {
            if (!await PlaywrightSemanticLocator.IsAdmittedAsync(frame, allowedHosts, cancellationToken)) continue;
            foreach (var role in roles)
            {
                var candidates = frame.GetByRole(role, new() { Name = name, Exact = true });
                var count = await candidates.CountAsync().WaitAsync(cancellationToken);
                for (var index = 0; index < Math.Min(count, 50); index++)
                {
                    var candidate = candidates.Nth(index);
                    if (!await candidate.IsVisibleAsync().WaitAsync(cancellationToken)) continue;
                    if (match is not null)
                        throw new PlaywrightSemanticTargetException(
                            $"ARTY found more than one visible Conditional Access item named '{Safe(name)}'.");
                    match = candidate;
                }
                if (match is not null) break;
            }
            if (match is null)
            {
                var literal = XPathLiteral(name);
                var stable = frame.Locator(
                    $"xpath=//*[@data-telemetryname={literal} or @data-automation-name={literal} or @data-automationname={literal} or @data-arty-name={literal}]");
                var count = await stable.CountAsync().WaitAsync(cancellationToken);
                for (var index = 0; index < Math.Min(count, 20); index++)
                {
                    var candidate = stable.Nth(index);
                    if (!await candidate.IsVisibleAsync().WaitAsync(cancellationToken)) continue;
                    if (match is not null)
                        throw new PlaywrightSemanticTargetException(
                            $"ARTY found more than one visible Conditional Access item named '{Safe(name)}'.");
                    match = candidate;
                }
            }
        }
        return match;
    }

    private static async Task<bool> HasExactVisibleTextAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string text,
        CancellationToken cancellationToken)
    {
        foreach (var frame in page.Frames.ToArray())
        {
            if (!await PlaywrightSemanticLocator.IsAdmittedAsync(frame, allowedHosts, cancellationToken)) continue;
            var matches = frame.GetByText(text, new() { Exact = true });
            var count = await matches.CountAsync().WaitAsync(cancellationToken);
            for (var index = 0; index < Math.Min(count, 20); index++)
                if (await matches.Nth(index).IsVisibleAsync().WaitAsync(cancellationToken)) return true;
        }
        return false;
    }

    private static string XPathLiteral(string value)
    {
        if (!value.Contains('\'')) return $"'{value}'";
        if (!value.Contains('"')) return $"\"{value}\"";
        return "concat(" + string.Join(", \"'\", ", value.Split('\'').Select(segment => $"'{segment}'")) + ")";
    }

    private static string Safe(string value) =>
        new(value.Trim().Where(character => !char.IsControl(character)).Take(120).ToArray());
}
