using Arty.Application.Artimation.Web;
using Microsoft.Playwright;
namespace Arty.Artimation.WebRunner;

/// <summary>Human enters credentials in the browser. No tokens, cookies, form values,
/// storage state, screenshots or DOM text enter the checkpoint receipt.</summary>
internal static class PlaywrightMicrosoftAuthentication
{
    internal static async Task WaitAsync(IPage page, WebMicrosoftAuthenticationBinding authority, CancellationToken ct)
    {
        try
        {
            await page.GotoAsync(WebMicrosoftAuthenticationRules.Overview(authority).AbsoluteUri,
                new() { WaitUntil = WaitUntilState.DOMContentLoaded }).WaitAsync(ct);
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                if (await IsReadyAsync(page, authority, ct)) return;
                await Task.Delay(TimeSpan.FromMilliseconds(250), ct);
            }
        }
        catch (PlaywrightException) { throw new WebRunnerOutputValidationException(); }
    }
    internal static async Task<bool> IsReadyAsync(IPage page, WebMicrosoftAuthenticationBinding authority, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (!Uri.TryCreate(page.Url, UriKind.Absolute, out var location) || location.Scheme != "https" ||
            !string.Equals(location.Host, WebMicrosoftAuthenticationRules.PortalHost, StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrEmpty(location.UserInfo)) return false;
        if (await HasAuthenticationScreenAsync(page, ct)) return false;
        // Verify a unique visible directory identity in its Tenant ID field, not a page-wide UUID or a URL claim.
        var field=page.GetByText("Tenant ID",new(){Exact=true});
        if(await field.CountAsync().WaitAsync(ct)!=1 || !await field.IsVisibleAsync().WaitAsync(ct))return false;
        var container=field.Locator("..");
        if(await container.EvaluateAsync<string>("element=>element.tagName").WaitAsync(ct) is "BODY" or "HTML")return false;
        var identity=container.GetByText(authority.DirectoryTenantId.ToString("D"),new(){Exact=true});
        return await identity.CountAsync().WaitAsync(ct)==1 && await identity.IsVisibleAsync().WaitAsync(ct);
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
            if (Uri.TryCreate(frame.Url, UriKind.Absolute, out var location) &&
                location.Host.ToLowerInvariant() is "login.microsoftonline.com" or "login.microsoftonline.us" or "login.chinacloudapi.cn" or "login.live.com")
                return true;
            var passwords = frame.Locator("input[type='password']");
            for (var index = 0; index < await passwords.CountAsync().WaitAsync(ct); index++)
                if (await passwords.Nth(index).IsVisibleAsync().WaitAsync(ct)) return true;
        }
        return false;
    }
}