using System.Text.Json;
using Arty.Application.Artimation.Web;
using Microsoft.Playwright;
namespace Arty.Artimation.WebRunner;

/// <summary>Explicit per-action frame scope. No automatic search, author JavaScript or
/// frame URL grants authority. Every visible ancestor remains on admitted HTTPS hosts.</summary>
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
            // Chromium may leave IFrame.Url empty for a portal floated frame. Its actual
            // document origin is authoritative; an iframe src attribute is never sufficient.
            var origin = await candidate.EvaluateAsync<string>("()=>location.origin").WaitAsync(ct);
            if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri) || uri.Scheme != "https" ||
                uri.Port != 443 || !string.IsNullOrEmpty(uri.UserInfo) || !hosts.Contains(uri.Host)) return false;
            if (candidate.ParentFrame is not null && !await (await candidate.FrameElementAsync().WaitAsync(ct)).IsVisibleAsync().WaitAsync(ct)) return false;
        }
        return true;
    }
}