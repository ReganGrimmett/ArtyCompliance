using Microsoft.Playwright;

namespace Arty.Artimation.WebRunner;

internal sealed class PlaywrightSemanticTargetException(string message) : Exception(message);

/// <summary>
/// Resolves human-readable intent at runtime. Recipes retain the visible name;
/// transient Playwright locators never become authored tenant configuration.
/// </summary>
internal static class PlaywrightSemanticLocator
{
    internal static Task<ILocator> ResolveAsync(
        IFrame frame,
        string target,
        string? area,
        CancellationToken cancellationToken,
        bool exactOnly = false) =>
        ResolveCoreAsync(frame, target, area, field: false, exactOnly, cancellationToken);

    internal static Task<ILocator> ResolveFieldAsync(
        IFrame frame,
        string field,
        string? area,
        CancellationToken cancellationToken) =>
        ResolveCoreAsync(frame, field, area, field: true, exactOnly: false, cancellationToken);

    internal static Task<ILocator> ResolveAreaAsync(
        IFrame frame,
        string area,
        CancellationToken cancellationToken) =>
        ResolveAreaAsync(frame.Locator("body"), RequireText(area, "visible area"), cancellationToken);

    private static async Task<ILocator> ResolveCoreAsync(
        IFrame frame,
        string target,
        string? area,
        bool field,
        bool exactOnly,
        CancellationToken cancellationToken)
    {
        target = RequireText(target, "browser target");
        var scope = frame.Locator("body");
        if (!string.IsNullOrWhiteSpace(area))
            scope = await ResolveAreaAsync(scope, RequireText(area, "visible area"), cancellationToken);

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var candidates = field
                ? FieldCandidates(scope, target)
                : TargetCandidates(scope, target, exactOnly);
            foreach (var candidate in candidates)
            {
                var visible = await UniqueVisibleAsync(candidate, cancellationToken);
                if (visible.Locator is not null) return visible.Locator;
                if (visible.Ambiguous) throw Ambiguous(target, area);
            }
            await Task.Delay(150, cancellationToken);
        }
    }

    private static async Task<ILocator> ResolveAreaAsync(ILocator page, string area, CancellationToken cancellationToken)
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
            if (visible.Locator is not null) return visible.Locator;
            if (visible.Ambiguous) throw Ambiguous(area, null);
        }

        var heading = await UniqueVisibleAsync(page.GetByText(area, new() { Exact = true }), cancellationToken);
        if (heading.Ambiguous) throw Ambiguous(area, null);
        if (heading.Locator is null)
            throw new PlaywrightSemanticTargetException($"ARTY could not find a visible area named '{Safe(area)}'. Make sure that area is open before this step runs.");
        return heading.Locator.Locator("xpath=ancestor-or-self::*[self::nav or self::section or self::main or @role='region' or @role='dialog' or @role='form'][1]");
    }

    private static IEnumerable<ILocator> FieldCandidates(ILocator scope, string name)
    {
        yield return scope.GetByLabel(name, new() { Exact = true });
        yield return scope.GetByRole(AriaRole.Textbox, new() { Name = name, Exact = true });
        yield return scope.GetByRole(AriaRole.Combobox, new() { Name = name, Exact = true });
        yield return scope.GetByRole(AriaRole.Searchbox, new() { Name = name, Exact = true });
        yield return scope.GetByRole(AriaRole.Spinbutton, new() { Name = name, Exact = true });
        yield return scope.GetByLabel(name, new() { Exact = false });
    }

    private static IEnumerable<ILocator> TargetCandidates(ILocator scope, string name, bool exactOnly)
    {
        foreach (var role in new[]
        {
            AriaRole.Button, AriaRole.Link, AriaRole.Menuitem, AriaRole.Tab,
            AriaRole.Option, AriaRole.Checkbox, AriaRole.Radio, AriaRole.Heading,
            AriaRole.Row, AriaRole.Treeitem
        })
            yield return scope.GetByRole(role, new() { Name = name, Exact = true });
        yield return scope.GetByLabel(name, new() { Exact = true });
        yield return scope.GetByText(name, new() { Exact = true });
        yield return scope.GetByText(name, new() { Exact = false });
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
        new($"ARTY found more than one visible item named '{Safe(target)}'{(string.IsNullOrWhiteSpace(area) ? string.Empty : $" in '{Safe(area)}'")}. Name the visible area that contains the intended item.");

    private static string RequireText(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 512)
            throw new PlaywrightSemanticTargetException($"The {name} is missing or too long.");
        return value.Trim();
    }

    private static string Safe(string value) =>
        new(value.Trim().Where(character => !char.IsControl(character)).Take(120).ToArray());
}
