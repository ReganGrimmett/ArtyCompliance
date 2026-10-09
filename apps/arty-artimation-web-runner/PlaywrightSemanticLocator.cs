using Microsoft.Playwright;

namespace Arty.Artimation.WebRunner;

internal sealed class PlaywrightSemanticTargetException(string message) : Exception(message);

/// <summary>
/// Resolves human-readable intent at runtime. Recipes retain the visible name;
/// transient Playwright locators never become authored tenant configuration.
/// </summary>
internal static class PlaywrightSemanticLocator
{
    private const string RequireUnique = "Require one visible match";
    private const string Topmost = "Topmost visible";
    private const string Bottommost = "Bottommost visible";
    private const string Leftmost = "Leftmost visible";
    private const string Rightmost = "Rightmost visible";
    private static readonly IReadOnlySet<string> ConditionalAccessSettings = new HashSet<string>(
        ["Users", "Target resources", "Network", "Conditions", "Grant", "Session"],
        StringComparer.OrdinalIgnoreCase);

    internal static Task<ILocator> ResolveAsync(
        IFrame frame,
        string target,
        string? area,
        CancellationToken cancellationToken,
        bool exactOnly = false) =>
        ResolveCoreAsync(frame, target, area, field: false, exactOnly, cancellationToken);

    internal static Task<ILocator> ResolveAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string target,
        string? area,
        CancellationToken cancellationToken,
        bool exactOnly = false,
        string? selection = null) =>
        ResolvePageCoreAsync(page, allowedHosts, target, area, field: false, exactOnly, selection, cancellationToken);

    internal static Task<ILocator> ResolveFieldAsync(
        IFrame frame,
        string field,
        string? area,
        CancellationToken cancellationToken) =>
        ResolveCoreAsync(frame, field, area, field: true, exactOnly: false, cancellationToken);

    internal static Task<ILocator> ResolveFieldAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string field,
        string? area,
        CancellationToken cancellationToken) =>
        ResolvePageCoreAsync(page, allowedHosts, field, area, field: true, exactOnly: false, selection: null, cancellationToken);

    internal static async Task<ILocator> ResolveConditionalAccessSettingAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string setting,
        CancellationToken cancellationToken,
        IReadOnlySet<string>? allowedSettings = null)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var match = await TryResolveConditionalAccessSettingAsync(
                page, allowedHosts, setting, cancellationToken, allowedSettings);
            if (match is not null) return match;
            await Task.Delay(150, cancellationToken);
        }
    }

    internal static async Task<ILocator?> TryResolveConditionalAccessSettingAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string setting,
        CancellationToken cancellationToken,
        IReadOnlySet<string>? allowedSettings = null)
    {
        setting = NormalizeConditionalAccessSetting(setting, allowedSettings ?? ConditionalAccessSettings);
        ILocator? match = null;
        foreach (var frame in page.Frames.ToArray())
        {
            if (!await IsSearchableAsync(frame, allowedHosts, cancellationToken)) continue;
            var resolved = await TryResolveConditionalAccessSettingAsync(frame, setting, cancellationToken);
            if (resolved.Ambiguous || resolved.Locator is not null && match is not null)
                throw new PlaywrightSemanticTargetException(
                    $"ARTY found more than one visible '{Safe(setting)}' Conditional Access setting. Close duplicate policy panels and retry.");
            match ??= resolved.Locator;
        }
        return match;
    }

    internal static Task<ILocator> ResolveAreaAsync(
        IFrame frame,
        string area,
        CancellationToken cancellationToken) =>
        ResolveAreaInFrameAsync(frame, RequireText(area, "visible area"), cancellationToken);

    private static async Task<ILocator> ResolveCoreAsync(
        IFrame frame,
        string target,
        string? area,
        bool field,
        bool exactOnly,
        CancellationToken cancellationToken)
    {
        target = RequireText(target, "browser target");
        var normalizedArea = string.IsNullOrWhiteSpace(area) ? null : RequireText(area, "visible area");
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var resolved = await TryResolveCoreAsync(frame, target, normalizedArea, field, exactOnly, cancellationToken);
            if (resolved.Ambiguous) throw Ambiguous(target, normalizedArea);
            if (resolved.Locator is not null) return resolved.Locator;
            await Task.Delay(150, cancellationToken);
        }
    }

    private static async Task<ILocator> ResolvePageCoreAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string target,
        string? area,
        bool field,
        bool exactOnly,
        string? selection,
        CancellationToken cancellationToken)
    {
        target = RequireText(target, "browser target");
        var normalizedArea = string.IsNullOrWhiteSpace(area) ? null : RequireText(area, "visible area");
        var normalizedSelection = NormalizeSelection(selection);
        if (normalizedSelection is not null && field)
            throw new PlaywrightSemanticTargetException("Position choices apply only to visible controls.");

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (normalizedSelection is not null)
            {
                var positioned = await TryResolvePositionedAsync(
                    page, allowedHosts, target, normalizedArea, exactOnly, normalizedSelection, cancellationToken);
                if (positioned is not null) return positioned;
            }
            else
            {
                ILocator? match = null;
                foreach (var frame in page.Frames.ToArray())
                {
                    if (!await IsSearchableAsync(frame, allowedHosts, cancellationToken)) continue;
                    var resolved = await TryResolveCoreAsync(frame, target, normalizedArea, field, exactOnly, cancellationToken);
                    if (resolved.Ambiguous || resolved.Locator is not null && match is not null)
                        throw Ambiguous(target, normalizedArea);
                    match ??= resolved.Locator;
                }
                if (match is not null) return match;
            }
            await Task.Delay(150, cancellationToken);
        }
    }

    private static async Task<ILocator?> TryResolvePositionedAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string target,
        string? area,
        bool exactOnly,
        string selection,
        CancellationToken cancellationToken)
    {
        var frames = page.Frames.ToArray();
        var groupCount = exactOnly ? 4 : 5;
        for (var groupIndex = 0; groupIndex < groupCount; groupIndex++)
        {
            var matches = new Dictionary<string, PositionedMatch>(StringComparer.Ordinal);
            for (var frameIndex = 0; frameIndex < frames.Length; frameIndex++)
            {
                var frame = frames[frameIndex];
                if (!await IsSearchableAsync(frame, allowedHosts, cancellationToken)) continue;
                var scope = frame.Locator("body");
                if (area is not null)
                {
                    var resolvedArea = await TryResolveAreaAsync(scope, area, cancellationToken);
                    if (resolvedArea.Ambiguous) throw Ambiguous(area, null);
                    if (resolvedArea.Locator is null) continue;
                    scope = resolvedArea.Locator;
                }

                foreach (var candidate in TargetCandidateGroup(scope, target, exactOnly, groupIndex))
                {
                    var count = await candidate.CountAsync().WaitAsync(cancellationToken);
                    for (var index = 0; index < Math.Min(count, 50); index++)
                    {
                        var current = candidate.Nth(index);
                        if (!await current.IsVisibleAsync().WaitAsync(cancellationToken)) continue;
                        var box = await current.BoundingBoxAsync().WaitAsync(cancellationToken);
                        if (box is null) continue;
                        var elementPath = await current.EvaluateAsync<string>(
                            "element => { const parts=[]; for(let node=element; node && node.nodeType===1; node=node.parentElement){ let position=1; for(let sibling=node.previousElementSibling; sibling; sibling=sibling.previousElementSibling) position++; parts.push(node.tagName+':'+position); } return parts.reverse().join('/'); }")
                            .WaitAsync(cancellationToken);
                        var key = $"{frameIndex}:{elementPath}";
                        matches.TryAdd(key, new(current, box.X, box.Y, box.Width, box.Height));
                    }
                }
            }

            if (matches.Count == 0) continue;
            return SelectPosition(matches.Values, selection).Locator;
        }
        return null;
    }

    private static PositionedMatch SelectPosition(IEnumerable<PositionedMatch> matches, string selection) =>
        selection switch
        {
            Topmost => matches.OrderBy(value => value.Y).ThenBy(value => value.X).First(),
            Bottommost => matches.OrderByDescending(value => value.Y + value.Height).ThenBy(value => value.X).First(),
            Leftmost => matches.OrderBy(value => value.X).ThenBy(value => value.Y).First(),
            Rightmost => matches.OrderByDescending(value => value.X + value.Width).ThenBy(value => value.Y).First(),
            _ => throw new PlaywrightSemanticTargetException("The visible-control position choice is invalid.")
        };

    private static string? NormalizeSelection(string? selection)
    {
        if (string.IsNullOrWhiteSpace(selection) || string.Equals(selection.Trim(), RequireUnique, StringComparison.Ordinal))
            return null;
        var normalized = selection.Trim();
        if (normalized is Topmost or Bottommost or Leftmost or Rightmost) return normalized;
        throw new PlaywrightSemanticTargetException("Choose a supported visible-control position.");
    }

    private static string NormalizeConditionalAccessSetting(string value, IReadOnlySet<string> allowedSettings)
    {
        var normalized = NormalizeDisplayedConditionalAccessSetting(RequireText(value, "Conditional Access setting"));
        if (!allowedSettings.Contains(normalized))
            throw new PlaywrightSemanticTargetException("Choose a supported Conditional Access setting.");
        return allowedSettings.Single(candidate =>
            string.Equals(candidate, normalized, StringComparison.OrdinalIgnoreCase));
    }

    internal static Task<bool> IsAdmittedAsync(
        IFrame frame,
        IReadOnlySet<string> allowedHosts,
        CancellationToken cancellationToken) => IsSearchableAsync(frame, allowedHosts, cancellationToken);

    internal static async Task<ILocator> ResolveConditionalAccessViewAsync(
        IPage page,
        IReadOnlySet<string> allowedHosts,
        string panel,
        string view,
        CancellationToken cancellationToken)
    {
        if (view is not ("Include" or "Exclude"))
            throw new PlaywrightSemanticTargetException("Choose Include or Exclude.");
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ILocator? match = null;
            foreach (var frame in page.Frames.ToArray())
            {
                if (!await IsSearchableAsync(frame, allowedHosts, cancellationToken)) continue;
                var scopes = new List<ILocator>
                {
                    frame.GetByRole(AriaRole.Region, new() { Name = panel, Exact = true }),
                    frame.GetByRole(AriaRole.Dialog, new() { Name = panel, Exact = true }),
                    frame.GetByRole(AriaRole.Form, new() { Name = panel, Exact = true }),
                    frame.GetByRole(AriaRole.Group, new() { Name = panel, Exact = true })
                };
                // Entra's inline policy editor has unnamed sibling panes. Its selected setting
                // card identifies the immediately following pane, including nested Conditions.
                // Do not select a page-wide Include/Exclude tab from another open assignment.
                var setting = await TryResolveConditionalAccessSettingAsync(frame, panel, cancellationToken);
                if (setting.Ambiguous)
                    throw new PlaywrightSemanticTargetException(
                        $"ARTY found more than one visible '{Safe(panel)}' Conditional Access setting. Close duplicate policy panels and retry.");
                if (setting.Locator is not null)
                {
                    scopes.Add(setting.Locator.Locator(
                        "xpath=ancestor::*[contains(concat(' ', normalize-space(@class), ' '), ' fxc-pricing-control ') and contains(concat(' ', normalize-space(@class), ' '), ' ext-alternate-selector-active ')][1]/ancestor::*[contains(concat(' ', normalize-space(@class), ' '), ' ext-policyblade-pane ')][1]/following-sibling::*[contains(concat(' ', normalize-space(@class), ' '), ' ext-policyblade-pane ')][1]"));
                }
                ILocator? targets = null;
                foreach (var scope in scopes)
                foreach (var role in new[] { AriaRole.Tab, AriaRole.Button, AriaRole.Link })
                {
                    var candidate = scope.GetByRole(role, new() { Name = view, Exact = true });
                    targets = targets is null ? candidate : targets.Or(candidate);
                }
                // A union deduplicates the same tab inside nested accessible scopes, while
                // genuinely separate visible matches (including other frames) remain ambiguous.
                var visible = await UniqueVisibleAsync(targets!, cancellationToken);
                if (visible.Ambiguous || visible.Locator is not null && match is not null)
                    throw new PlaywrightSemanticTargetException(
                        $"ARTY found more than one visible {Safe(view)} view inside {Safe(panel)}.");
                if (visible.Locator is not null && !await visible.Locator.IsEnabledAsync().WaitAsync(cancellationToken))
                    throw new PlaywrightSemanticTargetException(
                        $"Microsoft has disabled the {Safe(view)} view for {Safe(panel)} in this policy.");
                match ??= visible.Locator;
            }
            if (match is not null) return match;
            await Task.Delay(150, cancellationToken);
        }
    }

    private static string NormalizeDisplayedConditionalAccessSetting(string value)
    {
        var normalized = string.Join(" ", value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        normalized = normalized.Trim();
        if (normalized.EndsWith(" required", StringComparison.OrdinalIgnoreCase))
            normalized = normalized[..^" required".Length].TrimEnd();
        return normalized.TrimEnd('*').Trim();
    }

    private static async Task<bool> IsSearchableAsync(
        IFrame frame,
        IReadOnlySet<string> allowedHosts,
        CancellationToken cancellationToken)
    {
        try { return await PlaywrightFrameScope.IsAdmittedAsync(frame, allowedHosts, cancellationToken); }
        catch (PlaywrightException) { return false; }
    }

    private static async Task<(ILocator? Locator, bool Ambiguous)> TryResolveCoreAsync(
        IFrame frame,
        string target,
        string? area,
        bool field,
        bool exactOnly,
        CancellationToken cancellationToken)
    {
        var scope = frame.Locator("body");
        if (area is not null)
        {
            var resolvedArea = await TryResolveAreaAsync(scope, area, cancellationToken);
            if (resolvedArea.Ambiguous) return (null, true);
            if (resolvedArea.Locator is null) return (null, false);
            scope = resolvedArea.Locator;
        }

        var candidates = field ? FieldCandidates(scope, target) : TargetCandidates(scope, target, exactOnly);
        foreach (var candidate in candidates)
        {
            var visible = await UniqueVisibleAsync(candidate, cancellationToken);
            if (visible.Locator is not null) return visible;
            if (visible.Ambiguous) return (null, true);
        }
        return (null, false);
    }

    private static async Task<(ILocator? Locator, bool Ambiguous)> TryResolveConditionalAccessSettingAsync(
        IFrame frame,
        string setting,
        CancellationToken cancellationToken)
    {
        var labels = frame.Locator("label");
        var labelCount = await labels.CountAsync().WaitAsync(cancellationToken);
        ILocator? matchedControl = null;
        for (var labelIndex = 0; labelIndex < Math.Min(labelCount, 100); labelIndex++)
        {
            var label = labels.Nth(labelIndex);
            if (!await label.IsVisibleAsync().WaitAsync(cancellationToken)) continue;
            var displayed = NormalizeDisplayedConditionalAccessSetting(
                await label.InnerTextAsync().WaitAsync(cancellationToken));
            if (!string.Equals(displayed, setting, StringComparison.OrdinalIgnoreCase)) continue;
            ILocator? labelControl = null;
            var labelId = await label.GetAttributeAsync("id").WaitAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(labelId))
            {
                var labelledBy = XPathLiteral($" {labelId.Trim()} ");
                var candidates = frame.Locator(
                    $"xpath=//*[@aria-labelledby and contains(concat(' ', normalize-space(@aria-labelledby), ' '), {labelledBy})]");
                var resolved = await UniqueInteractiveAsync(candidates, requireVisibleText: false, cancellationToken);
                if (resolved.Ambiguous) return (null, true);
                labelControl = resolved.Locator;
            }

            // Current Entra policy blades render section labels and their value
            // actions inside one pricing-control card without aria-labelledby.
            // Resolve the nearest such card and accept its one visible text action.
            if (labelControl is null)
            {
                var nearby = await TryResolveConditionalAccessCardActionAsync(label, cancellationToken);
                if (nearby.Ambiguous) return (null, true);
                labelControl = nearby.Locator;
            }

            if (labelControl is null) continue;
            if (matchedControl is not null) return (null, true);
            matchedControl = labelControl;
        }
        return (matchedControl, false);
    }

    private static async Task<(ILocator? Locator, bool Ambiguous)> TryResolveConditionalAccessCardActionAsync(
        ILocator label,
        CancellationToken cancellationToken)
    {
        foreach (var className in new[] { "fxc-pricing-control", "msportalfx-form-formelement" })
        {
            var literal = XPathLiteral($" {className} ");
            var scope = label.Locator(
                $"xpath=ancestor::*[contains(concat(' ', normalize-space(@class), ' '), {literal})][1]");
            if (await scope.CountAsync().WaitAsync(cancellationToken) != 1) continue;
            var actions = scope.Locator("button,a,[role='button'],[role='link']");
            var resolved = await UniqueInteractiveAsync(actions, requireVisibleText: true, cancellationToken);
            if (resolved.Locator is not null || resolved.Ambiguous) return resolved;
        }
        return (null, false);
    }

    private static async Task<(ILocator? Locator, bool Ambiguous)> UniqueInteractiveAsync(
        ILocator candidates,
        bool requireVisibleText,
        CancellationToken cancellationToken)
    {
        ILocator? match = null;
        var count = await candidates.CountAsync().WaitAsync(cancellationToken);
        for (var index = 0; index < Math.Min(count, 50); index++)
        {
            var candidate = candidates.Nth(index);
            if (!await candidate.IsVisibleAsync().WaitAsync(cancellationToken)) continue;
            if (string.Equals(await candidate.GetAttributeAsync("aria-disabled").WaitAsync(cancellationToken),
                    "true", StringComparison.OrdinalIgnoreCase)) continue;
            var interactive = await candidate.EvaluateAsync<bool>(
                "element => { const role=(element.getAttribute('role')||'').toLowerCase(); const tag=element.tagName.toLowerCase(); const tab=element.getAttribute('tabindex'); return role==='button'||role==='link'||tag==='button'||tag==='a'||(tab!==null&&Number(tab)>=0); }")
                .WaitAsync(cancellationToken);
            if (!interactive) continue;
            if (requireVisibleText && string.IsNullOrWhiteSpace(
                    await candidate.InnerTextAsync().WaitAsync(cancellationToken))) continue;
            if (match is not null) return (null, true);
            match = candidate;
        }
        return (match, false);
    }

    private static async Task<ILocator> ResolveAreaInFrameAsync(IFrame frame, string area, CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var resolved = await TryResolveAreaAsync(frame.Locator("body"), area, cancellationToken);
            if (resolved.Ambiguous) throw Ambiguous(area, null);
            if (resolved.Locator is not null) return resolved.Locator;
            await Task.Delay(150, cancellationToken);
        }
    }

    private static async Task<(ILocator? Locator, bool Ambiguous)> TryResolveAreaAsync(
        ILocator page,
        string area,
        CancellationToken cancellationToken)
    {
        var candidates = new[]
        {
            page.GetByRole(AriaRole.Region, new() { Name = area, Exact = true }),
            page.GetByRole(AriaRole.Navigation, new() { Name = area, Exact = true }),
            page.GetByRole(AriaRole.Dialog, new() { Name = area, Exact = true }),
            page.GetByRole(AriaRole.Form, new() { Name = area, Exact = true }),
            page.GetByRole(AriaRole.Group, new() { Name = area, Exact = true })
        };
        foreach (var candidate in candidates)
        {
            var visible = await UniqueVisibleAsync(candidate, cancellationToken);
            if (visible.Locator is not null || visible.Ambiguous) return visible;
        }

        var heading = await UniqueVisibleAsync(page.GetByText(area, new() { Exact = true }), cancellationToken);
        if (heading.Ambiguous || heading.Locator is null) return heading;
        return (heading.Locator.Locator("xpath=ancestor-or-self::*[self::nav or self::section or self::main or @role='region' or @role='dialog' or @role='form'][1]"), false);
    }

    private static IEnumerable<ILocator> FieldCandidates(ILocator scope, string name)
    {
        yield return scope.GetByLabel(name, new() { Exact = true });
        yield return scope.GetByRole(AriaRole.Textbox, new() { Name = name, Exact = true });
        yield return scope.GetByRole(AriaRole.Combobox, new() { Name = name, Exact = true });
        yield return scope.GetByRole(AriaRole.Searchbox, new() { Name = name, Exact = true });
        yield return scope.GetByRole(AriaRole.Spinbutton, new() { Name = name, Exact = true });
        foreach (var candidate in StableApplicationNameCandidates(scope, name)) yield return candidate;
        yield return scope.GetByLabel(name, new() { Exact = false });
    }

    private static IEnumerable<ILocator> TargetCandidates(ILocator scope, string name, bool exactOnly)
    {
        foreach (var candidate in TargetCandidateGroup(scope, name, exactOnly, 0)) yield return candidate;
        foreach (var candidate in TargetCandidateGroup(scope, name, exactOnly, 1)) yield return candidate;
        foreach (var candidate in TargetCandidateGroup(scope, name, exactOnly, 2)) yield return candidate;
        foreach (var candidate in TargetCandidateGroup(scope, name, exactOnly, 3)) yield return candidate;
        if (!exactOnly)
            foreach (var candidate in TargetCandidateGroup(scope, name, exactOnly, 4)) yield return candidate;
    }

    private static IEnumerable<ILocator> TargetCandidateGroup(
        ILocator scope,
        string name,
        bool exactOnly,
        int groupIndex)
    {
        if (groupIndex == 0)
        {
            foreach (var role in new[]
            {
                AriaRole.Button, AriaRole.Link, AriaRole.Menuitem, AriaRole.Tab,
                AriaRole.Option, AriaRole.Checkbox, AriaRole.Radio, AriaRole.Heading,
                AriaRole.Row, AriaRole.Treeitem
            })
                yield return scope.GetByRole(role, new() { Name = name, Exact = true });
        }
        else if (groupIndex == 1)
            yield return scope.GetByLabel(name, new() { Exact = true });
        else if (groupIndex == 2)
            yield return scope.GetByText(name, new() { Exact = true });
        else if (groupIndex == 3)
            foreach (var candidate in StableApplicationNameCandidates(scope, name)) yield return candidate;
        else if (groupIndex == 4 && !exactOnly)
            yield return scope.GetByText(name, new() { Exact = false });
    }

    private static IEnumerable<ILocator> StableApplicationNameCandidates(ILocator scope, string name)
    {
        var literal = XPathLiteral(name);
        foreach (var attribute in new[]
        {
            "data-telemetryname", "data-automation-name", "data-automationname", "data-arty-name"
        })
            yield return scope.Locator($"xpath=.//*[@{attribute}={literal}]");
    }

    private static string XPathLiteral(string value)
    {
        if (!value.Contains('\'')) return $"'{value}'";
        if (!value.Contains('"')) return $"\"{value}\"";
        return "concat(" + string.Join(", \"'\", ", value.Split('\'').Select(segment => $"'{segment}'")) + ")";
    }

    private static async Task<(ILocator? Locator, bool Ambiguous)> UniqueVisibleAsync(
        ILocator candidate,
        CancellationToken cancellationToken)
    {
        var count = await candidate.CountAsync().WaitAsync(cancellationToken);
        ILocator? visible = null;
        for (var index = 0; index < Math.Min(count, 50); index++)
        {
            var current = candidate.Nth(index);
            if (!await current.IsVisibleAsync().WaitAsync(cancellationToken)) continue;
            if (visible is not null) return (null, true);
            visible = current;
        }
        return (visible, false);
    }

    private static PlaywrightSemanticTargetException Ambiguous(string target, string? area) =>
        new($"ARTY found more than one visible item named '{Safe(target)}'{(string.IsNullOrWhiteSpace(area) ? string.Empty : $" in '{Safe(area)}'")}. Name the visible area or choose how ARTY should select among repeated visible items.");

    private static string RequireText(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 512)
            throw new PlaywrightSemanticTargetException($"The {name} is missing or too long.");
        return value.Trim();
    }

    private static string Safe(string value) =>
        new(value.Trim().Where(character => !char.IsControl(character)).Take(120).ToArray());

    private sealed record PositionedMatch(ILocator Locator, double X, double Y, double Width, double Height);
}
