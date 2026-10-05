using System.Text.Json;
using Arty.Application.Artimation.Web;
using Microsoft.Playwright;
namespace Arty.Artimation.WebRunner;

// No author JavaScript, credentials, page text, URL or authentication bytes enter output metadata.
internal static class PlaywrightEvidenceCapture
{
    private static readonly HashSet<string> AuthenticationHosts = new(StringComparer.OrdinalIgnoreCase)
    { "login.microsoftonline.com", "login.microsoftonline.us", "login.partner.microsoftonline.cn", "login.live.com", "account.live.com" };
    internal static async Task<byte[]> ScreenshotAsync(IPage page, JsonElement inputs, CancellationToken ct)
    {
        try { return await ScreenshotCoreAsync(page, inputs, ct); }
        catch (PlaywrightException) { throw new WebRunnerOutputValidationException(); }
    }
    private static async Task<byte[]> ScreenshotCoreAsync(IPage page, JsonElement inputs, CancellationToken ct)
    {
        await RequireEvidencePageAsync(page, ct);
        var fullPage = Flag(inputs, "fullPage", false);
        var selector = inputs.TryGetProperty("selector", out var value) ? Text(value, 2000) : null;
        if (selector is not null && fullPage) throw new WebRunnerOutputValidationException();
        if (selector is null) return await page.ScreenshotAsync(new() { Type = ScreenshotType.Png, FullPage = fullPage }).WaitAsync(ct);
        var region = await UniqueVisibleAsync(page, selector, ct);
        return await region.ScreenshotAsync(new() { Type = ScreenshotType.Png }).WaitAsync(ct);
    }
    internal static async Task AssertAsync(IPage page, string action, JsonElement inputs, CancellationToken ct)
    {
        try { await AssertCoreAsync(page, action, inputs, ct); }
        catch (PlaywrightException) { throw new WebRunnerOutputValidationException(); }
    }
    private static async Task AssertCoreAsync(IPage page, string action, JsonElement inputs, CancellationToken ct)
    {
        await RequireEvidencePageAsync(page, ct);
        if (!inputs.TryGetProperty("selector", out var source)) throw new WebRunnerOutputValidationException();
        var locator = await UniqueVisibleAsync(page, Text(source, 2000), ct);
        if (action == "browser.assert-text")
        {
            if (!inputs.TryGetProperty("text", out var expectedValue)) throw new WebRunnerOutputValidationException();
            var expected = Text(expectedValue, 1024);
            var actual = await locator.InnerTextAsync().WaitAsync(ct);
            var matches = Flag(inputs, "exact", true) ? string.Equals(actual.Trim(), expected.Trim(), StringComparison.Ordinal) : actual.Contains(expected, StringComparison.Ordinal);
            if (!matches) throw new WebRunnerOutputValidationException();
        }
        else if (action == "browser.assert-checked")
        {
            var expected = Flag(inputs, "checked", null);
            if (await locator.IsCheckedAsync().WaitAsync(ct) != expected) throw new WebRunnerOutputValidationException();
        }
        else throw new WebRunnerOutputValidationException();
    }
    private static async Task<ILocator> UniqueVisibleAsync(IPage page, string selector, CancellationToken ct)
    {
        var locator = page.Locator(selector);
        if (await locator.CountAsync().WaitAsync(ct) != 1 || !await locator.IsVisibleAsync().WaitAsync(ct)) throw new WebRunnerOutputValidationException();
        return locator;
    }
    private static async Task RequireEvidencePageAsync(IPage page, CancellationToken ct)
    {
        if (Uri.TryCreate(page.Url, UriKind.Absolute, out var url) && AuthenticationHosts.Contains(url.Host)) throw new WebRunnerOutputValidationException();
        // Inspect only whether a password field is visible; never read its value.
        var passwords = page.Locator("input[type='password']");
        for (var i = 0; i < await passwords.CountAsync().WaitAsync(ct); i++)
            if (await passwords.Nth(i).IsVisibleAsync().WaitAsync(ct)) throw new WebRunnerOutputValidationException();
    }
    private static bool Flag(JsonElement inputs, string name, bool? fallback)
    {
        if (!inputs.TryGetProperty(name, out var value)) return fallback ?? throw new WebRunnerOutputValidationException();
        return value.ValueKind is JsonValueKind.True or JsonValueKind.False ? value.GetBoolean() : throw new WebRunnerOutputValidationException();
    }
    private static string Text(JsonElement value, int limit)
    {
        if (value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()) || value.GetString()!.Length > limit) throw new WebRunnerOutputValidationException();
        return value.GetString()!;
    }
}