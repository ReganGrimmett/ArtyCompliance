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

        await EnsurePolicySettingsAsync(page, allowedHosts, intent.Section, cancellationToken);
        await WaitForPolicyIdentityAsync(page, allowedHosts, intent.PolicyName, cancellationToken);

        var resolvedPath = new List<string> { intent.Section };
        var panel = intent.Section;
        await OpenSettingAsync(page, allowedHosts, intent.Section, Sections, cancellationToken);
        if (intent.Condition is not null)
        {
            panel = intent.Condition;
            if (intent.Condition == "Locations")
            {
                // Locations moved to Network in newer portal versions. Determine compatibility
                // from a rendered Conditions menu, never from an arbitrary short timeout.
                panel = await ResolveLocationsSettingAsync(page, allowedHosts, cancellationToken);
            }
            await OpenSettingAsync(page, allowedHosts, panel,
                panel == "Network" ? Sections : Conditions, cancellationToken);
            resolvedPath.Add(panel == "Network" ? "Network (Locations compatibility)" : panel);
        }

        if (intent.View is not null)
        {
            var tab = await PlaywrightSemanticLocator.ResolveConditionalAccessViewAsync(
                page, allowedHosts, panel, intent.View, cancellationToken);
            await ClickAndYieldAsync(page, tab, cancellationToken);
            resolvedPath.Add(intent.View);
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
            page, allowedHosts, "Policies",
            [AriaRole.Link, AriaRole.Button, AriaRole.Tab, AriaRole.Treeitem],
            cancellationToken);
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
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await HasExactVisibleTextAsync(page, allowedHosts, "Access denied", cancellationToken))
                throw new PlaywrightSemanticTargetException(
                    "Microsoft Entra denied access to Conditional Access policies for the current user and tenant.");
            if (await HasExactVisibleTextAsync(page, allowedHosts, "No policies found", cancellationToken))
                throw new PlaywrightSemanticTargetException(
                    $"ARTY could not find the exact Conditional Access policy '{Safe(policyName)}' in the current tenant.");
            var policy = await TryResolvePolicyAsync(page, allowedHosts, policyName, cancellationToken);
            if (policy is not null) return policy;
            await Task.Delay(150, cancellationToken);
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
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await IsPolicyIdentityVisibleAsync(page, allowedHosts, policyName, cancellationToken)) return;
            await Task.Delay(150, cancellationToken);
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

    private static async Task EnsurePolicySettingsAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string section,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await PlaywrightSemanticLocator.TryResolveConditionalAccessSettingAsync(
                    page, allowedHosts, section, cancellationToken, Sections) is not null) return;
            foreach (var name in new[] { "View or Edit", "View or edit", "Edit Microsoft-managed policy", "Edit" })
            {
                var action = await TryResolveVisibleAsync(page, allowedHosts, name, cancellationToken,
                    [AriaRole.Menuitem, AriaRole.Button, AriaRole.Link]);
                if (action is null && name.StartsWith("View or ", StringComparison.Ordinal))
                    action = await TryResolveExactVisibleTextAsync(page, allowedHosts, name, cancellationToken);
                if (action is null) continue;
                // Editor entry must wait for Microsoft's animated overlay to settle and receive input.
                // Keep the proven actionability-aware click here; final setting clicks still yield.
                await action.ClickAsync().WaitAsync(cancellationToken);
                // Resolve the requested setting using the authored step deadline while the editor loads.
                _ = await PlaywrightSemanticLocator.ResolveConditionalAccessSettingAsync(
                    page, allowedHosts, section, cancellationToken, Sections);
                return;
            }
            await Task.Delay(150, cancellationToken);
        }
    }

    private static async Task<string> ResolveLocationsSettingAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await PlaywrightSemanticLocator.TryResolveConditionalAccessSettingAsync(
                    page, allowedHosts, "Locations", cancellationToken, Conditions) is not null)
                return "Locations";
            foreach (var condition in Conditions.Where(value => value != "Locations"))
            {
                if (await PlaywrightSemanticLocator.TryResolveConditionalAccessSettingAsync(
                        page, allowedHosts, condition, cancellationToken, Conditions) is null) continue;
                // The menu may have appeared during the previous lookup. Recheck Locations
                // after observing a rendered condition before choosing its newer alias.
                if (await PlaywrightSemanticLocator.TryResolveConditionalAccessSettingAsync(
                        page, allowedHosts, "Locations", cancellationToken, Conditions) is not null)
                    return "Locations";
                if (await PlaywrightSemanticLocator.TryResolveConditionalAccessSettingAsync(
                        page, allowedHosts, "Network", cancellationToken, Sections) is not null)
                    return "Network";
            }
            await Task.Delay(150, cancellationToken);
        }
    }

    private static async Task OpenSettingAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string setting,
        IReadOnlySet<string> allowed,
        CancellationToken cancellationToken)
    {
        var control = await PlaywrightSemanticLocator.ResolveConditionalAccessSettingAsync(
            page, allowedHosts, setting, cancellationToken, allowed);
        // Microsoft toggles an already selected Conditions card closed. Reusing this action
        // within one workflow must keep that panel open for the next requested destination.
        if (await control.EvaluateAsync<bool>(
                "element => element.closest('.fxc-pricing-control')?.classList.contains('ext-alternate-selector-active') === true")
                .WaitAsync(cancellationToken)) return;
        // Each subsequent navigation resolves its own requested control as the panel loads.
        // After the final click, the reusable Builder Wait For step owns capture readiness.
        // Pointer dispatch avoids the portal's unrelated pending navigation signal.
        await ClickAndYieldAsync(page, control, cancellationToken);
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



    private static async Task<ILocator> WaitForVisibleAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string name,
        IReadOnlyList<AriaRole> roles,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var resolved = await TryResolveVisibleAsync(page, allowedHosts, name, cancellationToken, roles);
            if (resolved is not null) return resolved;
            await Task.Delay(150, cancellationToken);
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
