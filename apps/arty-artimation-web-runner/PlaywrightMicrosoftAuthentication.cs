using Arty.Application.Artimation.Web;
using Microsoft.Playwright;
namespace Arty.Artimation.WebRunner;

/// <summary>Human enters credentials in the browser. No tokens, cookies, form values,
/// storage state, screenshots or DOM text enter the checkpoint receipt.</summary>
internal static class PlaywrightMicrosoftAuthentication
{
    internal static async Task WaitAsync(IPage page, WebMicrosoftAuthenticationBinding authority, CancellationToken ct, IReadOnlySet<string>? admittedHosts = null, Uri? destination = null)
    {
        try
        {
            await page.GotoAsync(WebMicrosoftAuthenticationRules.Overview(authority).AbsoluteUri,
                // Human MFA can legitimately outlast Playwright's page navigation default.
                // The admitted action deadline remains the sole bounded timeout.
                new() { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 0 }).WaitAsync(ct);
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                if (await IsReadyAsync(page, authority, ct, admittedHosts)) break;
                await Task.Delay(TimeSpan.FromMilliseconds(250), ct);
            }
            if (destination is not null)
            {
                if (destination.Scheme != Uri.UriSchemeHttps || destination.Port != 443 ||
                    !string.IsNullOrEmpty(destination.UserInfo) ||
                    admittedHosts is null || !admittedHosts.Contains(destination.Host))
                    throw new WebRunnerOutputValidationException();
                await page.GotoAsync(destination.AbsoluteUri,
                    new() { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 0 }).WaitAsync(ct);
                await RequireNotAuthenticationScreenAsync(page, ct);
            }
        }
        catch (PlaywrightException) { throw new WebRunnerOutputValidationException(); }
    }
    internal static async Task<bool> IsReadyAsync(IPage page, WebMicrosoftAuthenticationBinding authority, CancellationToken ct, IReadOnlySet<string>? admittedHosts = null)
    {
        ct.ThrowIfCancellationRequested();
        if (!Uri.TryCreate(page.Url, UriKind.Absolute, out var location) || location.Scheme != "https" ||
            !string.Equals(location.Host, WebMicrosoftAuthenticationRules.PortalHost, StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrEmpty(location.UserInfo)) return false;
        if (await HasAuthenticationScreenAsync(page, ct)) return false;
        var proofHosts = new HashSet<string>(WebMicrosoftAuthenticationRules.PortalFrameHosts, StringComparer.OrdinalIgnoreCase)
        { WebMicrosoftAuthenticationRules.PortalHost };
        if (admittedHosts is not null) proofHosts.IntersectWith(admittedHosts);
        try
        {
            ILocator? proof = null;
            foreach (var frame in page.Frames)
            {
                if (frame.IsDetached) continue;
                if (frame.ParentFrame is not null && !await (await frame.FrameElementAsync().WaitAsync(ct)).IsVisibleAsync().WaitAsync(ct)) continue;
                var field = frame.GetByText("Tenant ID", new() { Exact = true });
                var count = await field.CountAsync().WaitAsync(ct);
                if (count == 0) continue;
                // A foreign, duplicate or unadmitted framed proof cannot authenticate the Target.
                if (count != 1 || proof is not null || !await HasTrustedProofOriginAsync(frame, proofHosts, ct) ||
                    !await field.IsVisibleAsync().WaitAsync(ct)) return false;
                proof = field;
            }
            if (proof is null) return false;
            var container = proof.Locator("..");
            if (await container.EvaluateAsync<string>("element=>element.tagName").WaitAsync(ct) is "BODY" or "HTML") return false;
            var identity = container.GetByText(authority.DirectoryTenantId.ToString("D"), new() { Exact = true });
            return await identity.CountAsync().WaitAsync(ct) == 1 && await identity.IsVisibleAsync().WaitAsync(ct);
        }
        catch (PlaywrightException) { return false; } // A loading/detached portal frame earns no readiness.
    }
    private static async Task<bool> HasTrustedProofOriginAsync(IFrame frame, IReadOnlySet<string> proofHosts, CancellationToken ct)
    {
        for (var candidate = frame; candidate is not null; candidate = candidate.ParentFrame)
        {
            if (candidate.IsDetached) return false;
            var origin = await candidate.EvaluateAsync<string>("()=>location.origin").WaitAsync(ct);
            if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
                uri.Port != 443 || !string.IsNullOrEmpty(uri.UserInfo) || !proofHosts.Contains(uri.Host)) return false;
            if (candidate.ParentFrame is not null &&
                !await (await candidate.FrameElementAsync().WaitAsync(ct)).IsVisibleAsync().WaitAsync(ct)) return false;
        }
        return true;
    }
    internal static async Task RequireNotAuthenticationScreenAsync(IPage page, CancellationToken ct)
    {
        if (await HasAuthenticationScreenAsync(page, ct)) throw new WebRunnerOutputValidationException();
    }
    private static async Task<bool> HasAuthenticationScreenAsync(IPage page, CancellationToken ct)
    {
        foreach (var candidate in page.Context.Pages.Where(value => !value.IsClosed))
        foreach (var frame in candidate.Frames)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                if (IsAuthenticationHost(frame.Url)) return true;
                var actualOrigin = await frame.EvaluateAsync<string>("()=>location.origin").WaitAsync(ct);
                if (IsAuthenticationHost(actualOrigin)) return true;
                var passwords = frame.Locator("input[type='password']");
                for (var index = 0; index < await passwords.CountAsync().WaitAsync(ct); index++)
                    if (await passwords.Nth(index).IsVisibleAsync().WaitAsync(ct)) return true;
            }
            catch (PlaywrightException)
            {
                // Microsoft frequently replaces sign-in popups and frames while redirecting.
                // A transient frame is still authentication activity and cannot establish readiness.
                return true;
            }
        }
        return false;
    }
    private static bool IsAuthenticationHost(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var location) &&
        location.Host.ToLowerInvariant() is "login.microsoftonline.com" or "login.microsoftonline.us" or
            "login.chinacloudapi.cn" or "login.live.com" or "account.live.com" or
            "login.partner.microsoftonline.cn";
}
