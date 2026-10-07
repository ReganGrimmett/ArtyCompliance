using System.Text.Json;
using Arty.Application.Artimation.Web;
using Microsoft.Playwright;
namespace Arty.Artimation.WebRunner;

/// <summary>Explicit per-action frame scope. No automatic search or author JavaScript.
/// Every ancestor must remain attached and visible; network destinations are unrestricted.</summary>
internal static class PlaywrightFrameScope
{
    internal static async Task<IFrame> ResolveAsync(IPage page, JsonElement inputs,
        IReadOnlySet<string> allowedHosts, CancellationToken ct)
    {
        if (!inputs.TryGetProperty("frameSelector", out var value)) return page.MainFrame;
        if (value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()) || value.GetString()!.Length > 2000)
            throw new WebRunnerOutputValidationException();
        var owner = page.Locator(value.GetString()!);
        if (await owner.CountAsync().WaitAsync(ct) != 1 || !await owner.IsVisibleAsync().WaitAsync(ct) ||
            await owner.EvaluateAsync<string>("element=>element.tagName").WaitAsync(ct) != "IFRAME")
            throw new WebRunnerOutputValidationException();
        var element = await owner.ElementHandleAsync().WaitAsync(ct) ?? throw new WebRunnerOutputValidationException();
        var frame = await element.ContentFrameAsync().WaitAsync(ct) ?? throw new WebRunnerOutputValidationException();
        if (!await IsAdmittedAsync(frame, allowedHosts, ct)) throw new WebRunnerOutputValidationException();
        return frame;
    }
    internal static async Task<bool> IsAdmittedAsync(IFrame frame, IReadOnlySet<string> hosts, CancellationToken ct)
    {
        for (var candidate = frame; candidate is not null; candidate = candidate.ParentFrame)
        {
            if (candidate.IsDetached) return false;
            _ = hosts;
            _ = await candidate.EvaluateAsync<string>("()=>location.origin").WaitAsync(ct);
            if (candidate.ParentFrame is not null && !await (await candidate.FrameElementAsync().WaitAsync(ct)).IsVisibleAsync().WaitAsync(ct)) return false;
        }
        return true;
    }
}
