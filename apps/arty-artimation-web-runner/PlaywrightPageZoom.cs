using Microsoft.Playwright;

namespace Arty.Artimation.WebRunner;

internal static class PlaywrightPageZoom
{
    internal const int MinimumPercent = 25;
    internal const int MaximumPercent = 200;

    internal static async Task<(ICDPSession Session, int AppliedPercent)> ApplyAsync(
        IPage page,
        ICDPSession? retainedSession,
        int requestedPercent,
        CancellationToken cancellationToken)
    {
        if (requestedPercent is < MinimumPercent or > MaximumPercent)
            throw new PlaywrightSemanticTargetException(
                $"Page Zoom must be between {MinimumPercent}% and {MaximumPercent}%.");

        var session = retainedSession ?? await page.Context.NewCDPSessionAsync(page).WaitAsync(cancellationToken);

        // Reference-image capture can temporarily replace Chromium's device metrics. Always
        // establish the real browser viewport before applying the requested page zoom so a
        // repeated action cannot compound the prior emulation dimensions.
        await session.SendAsync("Emulation.clearDeviceMetricsOverride").WaitAsync(cancellationToken);
        await WaitForLayoutAsync(page, cancellationToken);

        if (requestedPercent != 100)
        {
            var window = await page.EvaluateAsync<int[]>(
                    "() => [Math.round(window.outerWidth), Math.round(window.outerHeight)]")
                .WaitAsync(cancellationToken);
            var scale = requestedPercent / 100d;
            await session.SendAsync("Emulation.setDeviceMetricsOverride", new Dictionary<string, object>
            {
                ["width"] = Math.Max(1, (int)Math.Round(window[0] / scale)),
                ["height"] = Math.Max(1, (int)Math.Round(window[1] / scale)),
                ["deviceScaleFactor"] = 1,
                ["mobile"] = false,
                ["scale"] = scale
            }).WaitAsync(cancellationToken);
            await WaitForLayoutAsync(page, cancellationToken);
        }

        var measured = await page.EvaluateAsync<double[]>(
                "() => [window.outerWidth, window.innerWidth, window.outerHeight, window.innerHeight]")
            .WaitAsync(cancellationToken);
        var widthPercent = measured[1] <= 0 ? 0 : measured[0] / measured[1] * 100;
        var heightPercent = measured[3] <= 0 ? 0 : measured[2] / measured[3] * 100;
        var appliedPercent = (int)Math.Round((widthPercent + heightPercent) / 2, MidpointRounding.AwayFromZero);
        if (Math.Abs(appliedPercent - requestedPercent) > 1)
            throw new PlaywrightSemanticTargetException(
                $"The browser could not apply the requested {requestedPercent}% page zoom.");
        return (session, requestedPercent);
    }

    private static Task WaitForLayoutAsync(IPage page, CancellationToken cancellationToken) =>
        page.EvaluateAsync("() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))")
            .WaitAsync(cancellationToken);
}
