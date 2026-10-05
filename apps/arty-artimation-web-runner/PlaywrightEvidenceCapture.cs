using System.Text.Json;
using Arty.Application.Artimation.Web;
using Microsoft.Playwright;
namespace Arty.Artimation.WebRunner;

// No author JavaScript, credentials, page text, URL or authentication bytes enter output metadata.
internal static class PlaywrightEvidenceCapture
{
    internal static async Task<byte[]> ScreenshotAsync(IPage page, JsonElement inputs, CancellationToken ct, IFrame? frame = null)
    {
        try { return await ScreenshotCoreAsync(page, inputs, ct, frame); }
        catch (PlaywrightException) { throw new WebRunnerOutputValidationException(); }
    }
    private static async Task<byte[]> ScreenshotCoreAsync(IPage page, JsonElement inputs, CancellationToken ct, IFrame? frame)
    {
        await RequireEvidencePageAsync(page, ct);
        var fullPage = Flag(inputs, "fullPage", false);
        var selector = inputs.TryGetProperty("selector", out var value) ? Text(value, 2000) : null;
        if (frame is not null && frame != page.MainFrame && selector is null || selector is not null && fullPage) throw new WebRunnerOutputValidationException();
        if (selector is null) return await page.ScreenshotAsync(new() { Type = ScreenshotType.Png, FullPage = fullPage }).WaitAsync(ct);
        var region = await UniqueVisibleAsync(frame ?? page.MainFrame, selector, ct);
        return await region.ScreenshotAsync(new() { Type = ScreenshotType.Png }).WaitAsync(ct);
    }
    internal static async Task AssertAsync(IPage page, string action, JsonElement inputs, CancellationToken ct, IFrame? frame = null)
    {
        try { await AssertCoreAsync(page, action, inputs, ct, frame); }
        catch (PlaywrightException) { throw new WebRunnerOutputValidationException(); }
    }
    private static async Task AssertCoreAsync(IPage page, string action, JsonElement inputs, CancellationToken ct, IFrame? frame)
    {
        await RequireEvidencePageAsync(page, ct);
        if (!inputs.TryGetProperty("selector", out var source)) throw new WebRunnerOutputValidationException();
        var locator = await UniqueVisibleAsync(frame ?? page.MainFrame, Text(source, 2000), ct);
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
    private static async Task<ILocator> UniqueVisibleAsync(IFrame frame, string selector, CancellationToken ct)
    {
        var locator = frame.Locator(selector);
        if (await locator.CountAsync().WaitAsync(ct) != 1 || !await locator.IsVisibleAsync().WaitAsync(ct)) throw new WebRunnerOutputValidationException();
        return locator;
    }
    private static async Task RequireEvidencePageAsync(IPage page, CancellationToken ct)
    {
        await PlaywrightMicrosoftAuthentication.RequireNotAuthenticationScreenAsync(page, ct);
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