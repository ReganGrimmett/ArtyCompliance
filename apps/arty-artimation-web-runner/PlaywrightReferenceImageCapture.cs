using Arty.Application.Artimation;
using Arty.Application.Artimation.Recording;
using Arty.Application.Artimation.Web;
using Microsoft.Playwright;

namespace Arty.Artimation.WebRunner;

/// <summary>
/// Manual authoring frame capture on a server-admitted recorder page. This produces
/// reference-image assets, never execution evidence or upload/storage authority.
/// The controller must own the isolated page/session and authenticated context.
/// </summary>
public sealed class PlaywrightReferenceImageCapture
{
    private readonly WebRunnerNetworkPolicy _policy;
    public PlaywrightReferenceImageCapture(WebRunnerNetworkPolicy? policy = null) =>
        _policy = policy ?? new();

    public async Task<ArtimationReferenceImagePayload> CaptureAsync(IPage page,
        ArtimationRecordingContext context, string nodeId, CancellationToken cancellationToken = default)
    {
        ArtimationRecordingRules.ValidateContext(context, DateTime.UtcNow);
        var hosts = WebRunnerRules.NormalizeAllowedHosts(context.AllowedHosts);
        if (!await _policy.IsHttpRequestAllowedAsync(page.Url, hosts, cancellationToken) ||
            !Uri.TryCreate(page.Url, UriKind.Absolute, out var uri) ||
            !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
            page.ViewportSize is not { Width: >= 1 and <= ArtimationReferenceImageRules.MaximumWidth,
                Height: >= 1 and <= ArtimationReferenceImageRules.MaximumHeight })
            throw new ArtimationValidationException("artimation.reference_image.context_invalid", "Reference image context is invalid or unavailable.");
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var remaining = context.ExpiresAtUtc - DateTime.UtcNow;
        if (remaining <= TimeSpan.Zero) throw new ArtimationValidationException("artimation.reference_image.expired", "Reference capture deadline elapsed.");
        deadline.CancelAfter(remaining);
        try
        {
            var png = await page.ScreenshotAsync(new()
            {
                Type = ScreenshotType.Png, FullPage = false, Scale = ScreenshotScale.Css,
                Animations = ScreenshotAnimations.Disabled, Caret = ScreenshotCaret.Hide,
                Style = "input,textarea,select,[data-arty-sensitive],[data-arty-sensitive] *{visibility:hidden!important;outline:none!important;box-shadow:none!important;}",
                Mask = [page.Locator("input, textarea, select, [data-arty-sensitive]")]
            }).WaitAsync(deadline.Token);
            deadline.Token.ThrowIfCancellationRequested();
            return ArtimationReferenceImageRules.Create(context, nodeId, png, DateTime.UtcNow);
        }
        catch (OperationCanceledException)
        {
            await page.CloseAsync();
            throw;
        }
    }
}
