using System.Text.Json;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Workflow;
using Arty.Artimation.WebRunner;
using Microsoft.Playwright;

namespace Arty.Api.Tests.Artimation;

public sealed class WebRunnerCollectionSessionTests
{
    [Theory]
    [InlineData("actor")]
    [InlineData("target")]
    [InlineData("assessment")]
    [InlineData("runner")]
    [InlineData("connection")]
    [InlineData("directory")]
    [InlineData("policy")]
    [InlineData("binding")]
    public void Collection_session_binding_rejects_changed_authority(string cause)
    {
        var request = Request();
        var collection = Collection(request, Guid.NewGuid(), 0, false);
        collection = cause switch
        {
            "actor" => collection with { ActorOrganizationId = Guid.NewGuid() },
            "target" => collection with { TargetOrganizationId = Guid.NewGuid() },
            "assessment" => collection with { AssessmentId = Guid.NewGuid() },
            "runner" => collection with { RunnerInstanceId = Guid.NewGuid() },
            "connection" => collection with { ConnectionVersionId = Guid.NewGuid() },
            "directory" => collection with { DirectoryTenantId = Guid.NewGuid() },
            "policy" => collection with { PolicyFingerprint = new string('0', 64) },
            _ => collection with { BindingFingerprint = new string('0', 64) }
        };
        Assert.Throws<WebRunnerValidationException>(() =>
            WebBrowserCollectionSessionRules.Require(collection, request with { CollectionSession = collection }));
    }

    [Fact]
    public async Task Compatible_next_artifact_reuses_verified_Microsoft_session_without_another_human_checkpoint()
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        var first = Request();
        var sessionId = Guid.NewGuid();
        var firstCollection = Collection(first, sessionId, 0, false);
        first = first with { CollectionSession = firstCollection };
        var directory = first.MicrosoftAuthentication!.DirectoryTenantId;
        await context.RouteAsync("**/*", route => route.FulfillAsync(new()
        {
            ContentType = "text/html",
            Body = $"<section><span>Tenant ID</span><span>{directory:D}</span></section>"
        }));
        await using var session = new PlaywrightWorkflowSession(page, allowInteractiveAuthentication: true);
        var firstResult = await session.ExecuteAsync(first);
        Assert.True(firstResult.Succeeded, firstResult.FailureMessage);
        Assert.True(session.CanRetainCollectionSession(firstCollection));

        var second = Request(first) with
        {
            ExecutionId = Guid.NewGuid(), AttemptId = Guid.NewGuid(),
            ArtimationDefinitionId = Guid.NewGuid(), ArtimationVersionId = Guid.NewGuid()
        };
        second = second with { MicrosoftAuthentication = Authentication(second, first.MicrosoftAuthentication) };
        var secondCollection = Collection(second, sessionId, 1, false, firstCollection);
        second = second with { CollectionSession = secondCollection };

        await context.AddCookiesAsync([new() { Name = "accepted-test-session", Value = "yes", Url = "https://entra.microsoft.com/" }]);
        await page.EvaluateAsync("() => { document.body.innerHTML='<div style=\"position:fixed;inset:0;z-index:999999\">Previous Artifact panel</div>'; document.body.style.zoom='75%'; }");
        var secondResult = await session.ExecuteAsync(second).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(secondResult.Succeeded, secondResult.FailureMessage);
        Assert.True(session.CanRetainCollectionSession(secondCollection));
        Assert.True(page.IsClosed);
        var secondPage = Assert.Single(context.Pages);
        Assert.DoesNotContain("Previous Artifact panel", await secondPage.ContentAsync());
        Assert.Equal("", await secondPage.EvaluateAsync<string>("() => document.body.style.zoom"));
        Assert.Contains(await context.CookiesAsync(), cookie => cookie.Name == "accepted-test-session" && cookie.Value == "yes");

        var third = Request(second) with { ExecutionId = Guid.NewGuid(), AttemptId = Guid.NewGuid(), ArtimationDefinitionId = Guid.NewGuid(), ArtimationVersionId = Guid.NewGuid() };
        third = third with { MicrosoftAuthentication = Authentication(third, second.MicrosoftAuthentication) };
        var thirdCollection = Collection(third, sessionId, 2, true, firstCollection);
        third = third with { CollectionSession = thirdCollection };
        var thirdResult = await session.ExecuteAsync(third).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(thirdResult.Succeeded, thirdResult.FailureMessage);
        Assert.True(secondPage.IsClosed);
        Assert.Single(context.Pages);
        Assert.Contains(await context.CookiesAsync(), cookie => cookie.Name == "accepted-test-session");
        await session.DisposeAsync();
        Assert.Empty(context.Pages);
    }

    private static ArtimationNativeActionRequest Request(ArtimationNativeActionRequest? basis = null)
    {
        var request = new ArtimationNativeActionRequest(Guid.NewGuid(), Guid.NewGuid(), basis?.ExecutionId ?? Guid.NewGuid(),
            basis?.AttemptId ?? Guid.NewGuid(), basis?.RunnerInstanceId ?? Guid.NewGuid(),
            basis?.ActorOrganizationId ?? Guid.NewGuid(), basis?.TargetOrganizationId ?? Guid.NewGuid(),
            basis?.AssessmentId ?? Guid.NewGuid(), basis?.ArtimationDefinitionId ?? Guid.NewGuid(),
            basis?.ArtimationVersionId ?? Guid.NewGuid(), WebMicrosoftAuthenticationRules.ActionType, 2,
            JsonSerializer.Serialize(new { destination = "https://entra.microsoft.com/", continueWhen = "Microsoft sign-in completes and the destination opens" }),
            10, DateTime.UtcNow.AddSeconds(20),
            [WebMicrosoftAuthenticationRules.PortalHost, WebMicrosoftAuthenticationRules.AuthorityHost], [], []);
        return request with { MicrosoftAuthentication = Authentication(request, basis?.MicrosoftAuthentication) };
    }

    private static WebMicrosoftAuthenticationBinding Authentication(ArtimationNativeActionRequest request,
        WebMicrosoftAuthenticationBinding? basis = null)
    {
        var value = new WebMicrosoftAuthenticationBinding(request.ExecutionId, request.AttemptId, request.RunnerInstanceId,
            request.ActorOrganizationId, request.TargetOrganizationId, request.AssessmentId,
            request.ArtimationDefinitionId, request.ArtimationVersionId, basis?.ConnectionId ?? Guid.NewGuid(),
            basis?.ConnectionVersionId ?? Guid.NewGuid(), basis?.ConnectionFingerprint ?? new string('a', 64),
            basis?.IdentityProviderId ?? Guid.NewGuid(), basis?.DirectoryTenantId ?? Guid.NewGuid(),
            basis?.CloudEnvironment ?? "Commercial", request.NotAfterUtc, string.Empty);
        return value with { BindingFingerprint = WebMicrosoftAuthenticationRules.Fingerprint(value) };
    }

    private static WebBrowserCollectionSessionBinding Collection(ArtimationNativeActionRequest request, Guid sessionId,
        int ordinal, bool final, WebBrowserCollectionSessionBinding? basis = null)
    {
        var authentication = request.MicrosoftAuthentication!;
        var value = new WebBrowserCollectionSessionBinding(sessionId, request.RunnerInstanceId,
            basis?.RequestedByUserId ?? Guid.NewGuid(), request.ActorOrganizationId, request.TargetOrganizationId,
            request.AssessmentId!.Value, authentication.ConnectionId, authentication.ConnectionVersionId,
            authentication.ConnectionFingerprint, authentication.IdentityProviderId, authentication.DirectoryTenantId,
            authentication.CloudEnvironment, ordinal, final, basis?.ExpiresAtUtc ?? DateTime.UtcNow.AddMinutes(10),
            basis?.PolicyFingerprint ?? string.Empty, string.Empty, string.Empty);
        value = value with
        {
            PolicyFingerprint = basis?.PolicyFingerprint ?? WebBrowserCollectionSessionRules.ComputePolicyFingerprint(value)
        };
        value = value with { AuthorityFingerprint = WebBrowserCollectionSessionRules.ComputeAuthorityFingerprint(value) };
        return value with { BindingFingerprint = WebBrowserCollectionSessionRules.ComputeBindingFingerprint(value) };
    }
}