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
        if (inputs.TryGetProperty("captureMode", out var semanticMode))
        {
            if (semanticMode.ValueKind != JsonValueKind.String) throw new WebRunnerOutputValidationException();
            return semanticMode.GetString() switch
            {
                "Visible page" => await page.ScreenshotAsync(new() { Type = ScreenshotType.Png, FullPage = false }).WaitAsync(ct),
                // Virtualized applications can continuously measure their document surface.
                // Capture the already rendered viewport for a predictable application-window
                // image. The older Microsoft-specific value remains executable for immutable
                // published Recipes.
                "Visible application window" or "Full Microsoft window" => await CaptureVisibleViewportAsync(page, ct),
                "Full page" => await page.ScreenshotAsync(new() { Type = ScreenshotType.Png, FullPage = true }).WaitAsync(ct),
                "Named area" => await (await PlaywrightSemanticLocator.ResolveAreaAsync(
                        frame ?? page.MainFrame, RequiredText(inputs, "area", 512), ct))
                    .ScreenshotAsync(new() { Type = ScreenshotType.Png }).WaitAsync(ct),
                _ => throw new WebRunnerOutputValidationException()
            };
        }
        var fullPage = Flag(inputs, "fullPage", false);
        var selector = inputs.TryGetProperty("selector", out var value) ? Text(value, 2000) : null;
        if (frame is not null && frame != page.MainFrame && selector is null || selector is not null && fullPage) throw new WebRunnerOutputValidationException();
        if (inputs.TryGetProperty("contextSelectors", out var contexts))
        {
            if (selector is null || fullPage || contexts.ValueKind != JsonValueKind.String) throw new WebRunnerOutputValidationException();
            var selectors = WebRunnerBoundedCaptureRules.Parse(contexts.GetString()!, selector).Prepend(selector);
            var boxes = new List<(float X, float Y, float Width, float Height)>();
            foreach (var anchor in selectors)
            {
                var locator = await UniqueVisibleAsync(frame ?? page.MainFrame, anchor, ct);
                var box = await locator.BoundingBoxAsync().WaitAsync(ct) ?? throw new WebRunnerOutputValidationException();
                boxes.Add((box.X, box.Y, box.Width, box.Height));
            }
            var viewport = await page.EvaluateAsync<int[]>("()=>[innerWidth,innerHeight]").WaitAsync(ct);
            if (boxes.Any(box => box.Width <= 0 || box.Height <= 0 || box.X < 0 || box.Y < 0 ||
                box.X + box.Width > viewport[0] || box.Y + box.Height > viewport[1])) throw new WebRunnerOutputValidationException();
            var x = MathF.Floor(boxes.Min(box => box.X)); var y = MathF.Floor(boxes.Min(box => box.Y));
            var right = MathF.Ceiling(boxes.Max(box => box.X + box.Width)); var bottom = MathF.Ceiling(boxes.Max(box => box.Y + box.Height));
            await RequireEvidencePageAsync(page, ct);
            return await page.ScreenshotAsync(new() { Type = ScreenshotType.Png,
                Clip = new() { X = x, Y = y, Width = right - x, Height = bottom - y } }).WaitAsync(ct);
        }
        if (selector is null) return await page.ScreenshotAsync(new() { Type = ScreenshotType.Png, FullPage = fullPage }).WaitAsync(ct);
        var region = await UniqueVisibleAsync(frame ?? page.MainFrame, selector, ct);
        return await region.ScreenshotAsync(new() { Type = ScreenshotType.Png }).WaitAsync(ct);
    }
    private static async Task<byte[]> CaptureVisibleViewportAsync(IPage page, CancellationToken ct)
    {
        // Playwright waits for page-level readiness before taking a screenshot. Applications
        // with continuously updated fonts or virtualized layouts can keep that readiness wait
        // alive even when the visible UI is ready.
        // Chromium's screenshot command captures the already-rendered viewport immediately.
        var session = await page.Context.NewCDPSessionAsync(page).WaitAsync(ct);
        try
        {
            var response = await session.SendAsync("Page.captureScreenshot", new Dictionary<string, object>
            {
                ["format"] = "png",
                ["fromSurface"] = true,
                ["captureBeyondViewport"] = false
            }).WaitAsync(ct);
            var encoded = response?.GetProperty("data").GetString();
            if (string.IsNullOrWhiteSpace(encoded)) throw new WebRunnerOutputValidationException();
            return Convert.FromBase64String(encoded);
        }
        finally
        {
            try { await session.DetachAsync().WaitAsync(TimeSpan.FromSeconds(5)); }
            catch (Exception exception) when (exception is PlaywrightException or TimeoutException) { }
        }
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
    private static string RequiredText(JsonElement inputs, string name, int limit)
    {
        if (!inputs.TryGetProperty(name, out var value)) throw new WebRunnerOutputValidationException();
        return Text(value, limit);
    }
}
