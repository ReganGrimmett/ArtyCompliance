using System.Text.Json;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Artimation.Web;
using Microsoft.Playwright;

namespace Arty.Artimation.WebRunner;

/// <summary>
/// Attempt-scoped Playwright session for compiled browser actions. The same page
/// is retained across durable scheduler invocations. A session is permanently
/// bound to one execution/attempt/runner/target and one host allowlist.
/// </summary>
public sealed class PlaywrightWorkflowSession
    : IAsyncDisposable
{
    private readonly WebRunnerNetworkPolicy
        _networkPolicy;

    private IPlaywright? _playwright;

    private IBrowser? _browser;

    private IBrowserContext? _context;

    private IPage? _page;

    private Guid? _executionId;

    private Guid? _attemptId;

    private Guid? _runnerInstanceId;

    private Guid? _targetOrganizationId;

    private Guid? _actorOrganizationId;
    private Guid? _assessmentId;
    private Guid? _recipeDefinitionId;
    private Guid? _recipeVersionId;

    private IReadOnlySet<string>? _allowedHosts;

    private bool _disposed;

    public PlaywrightWorkflowSession(
        WebRunnerNetworkPolicy? networkPolicy = null)
    {
        _networkPolicy =
            networkPolicy ??
            new WebRunnerNetworkPolicy();
    }

    // Test fixtures supply an actual isolated Chromium page without external navigation.
    internal PlaywrightWorkflowSession(IPage page)
    {
        _page = page ?? throw new ArgumentNullException(nameof(page));
        _context = page.Context;
        _networkPolicy = new WebRunnerNetworkPolicy();
    }

    public async Task<ArtimationNativeActionResult>
        ExecuteAsync(
            ArtimationNativeActionRequest request,
            CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (_disposed)
        {
            throw new ObjectDisposedException(
                nameof(PlaywrightWorkflowSession));
        }

        if (
            request.InvocationId ==
                Guid.Empty ||
            request.InvocationConcurrencyToken ==
                Guid.Empty ||
            request.ExecutionId ==
                Guid.Empty ||
            request.AttemptId ==
                Guid.Empty ||
            request.RunnerInstanceId ==
                Guid.Empty ||
            request.TargetOrganizationId ==
                Guid.Empty ||
            request.ActorOrganizationId == Guid.Empty ||
            request.ArtimationDefinitionId == Guid.Empty ||
            request.ArtimationVersionId == Guid.Empty ||
            request.ActionVersion !=
                1 ||
            request.NotAfterUtc.Kind !=
                DateTimeKind.Utc)
        {
            return Failure(
                request,
                ArtimationNativeActionFailureCodes
                    .SessionMismatch,
                "Browser action identity is invalid.");
        }

        if (
            request.NotAfterUtc <=
                DateTime.UtcNow)
        {
            return Failure(
                request,
                ArtimationNativeActionFailureCodes
                    .DeadlineExceeded,
                "Browser action deadline has elapsed.");
        }

        IReadOnlySet<string> allowedHosts;

        try
        {
            allowedHosts =
                WebRunnerRules
                    .NormalizeAllowedHosts(
                        request.AllowedHosts);
        }
        catch (Exception exception)
            when (
                exception is WebRunnerValidationException ||
                exception is ArgumentException ||
                exception is InvalidOperationException)
        {
            return Failure(
                request,
                WebRunnerFailureCodes
                    .NetworkPolicyDenied,
                LimitErrorMessage(
                    exception.Message));
        }

        if (!BindSession(request, allowedHosts))
        {
            return Failure(
                request,
                ArtimationNativeActionFailureCodes
                    .SessionMismatch,
                "Browser session cannot be reused across execution, attempt, runner, actor/target, recipe, Assessment, or host-policy boundaries.");
        }

        try
        {
            await EnsureStartedAsync(
                allowedHosts,
                cancellationToken);
        }
        catch (Exception exception)
            when (
                exception is
                    PlaywrightException or
                    WebRunnerNetworkPolicyException)
        {
            return Failure(
                request,
                WebRunnerFailureCodes
                    .BrowserExecutionFailed,
                LimitErrorMessage(
                    exception.Message));
        }

        using var timeout =
            CancellationTokenSource
                .CreateLinkedTokenSource(
                    cancellationToken);

        var remaining =
            request.NotAfterUtc -
            DateTime.UtcNow;

        if (remaining <= TimeSpan.Zero)
        {
            return Failure(
                request,
                ArtimationNativeActionFailureCodes
                    .DeadlineExceeded,
                "Browser action deadline elapsed while initializing the session.");
        }

        var actionTimeout =
            TimeSpan.FromSeconds(
                Math.Max(
                    1,
                    request.TimeoutSeconds));

        timeout.CancelAfter(
            remaining < actionTimeout
                ? remaining
                : actionTimeout);

        try
        {
            using var document =
                JsonDocument.Parse(
                    request.InputsJson);

            var inputs =
                document.RootElement;

            var outputs =
                await ExecuteActionAsync(
                    request.ActionType,
                    inputs,
                    timeout.Token);

            return Success(
                request,
                outputs);
        }
        catch (OperationCanceledException)
        {
            // Waiting cancellation does not cancel Playwright's underlying command.
            // Closing the context prevents that command from changing a later invocation.
            await DisposeAsync();
            if (cancellationToken.IsCancellationRequested) throw;
            return Failure(
                request,
                ArtimationNativeActionFailureCodes
                    .DeadlineExceeded,
                "Browser action exceeded its bounded execution deadline.");
        }
        catch (WebRunnerOutputValidationException)
        {
            return Failure(request, WebRunnerFailureCodes.OutputValidationFailed,
                "Captured browser output violates its governed shape or size contract.");
        }
        catch (WebRunnerValidationException)
        {
            return Failure(request, ArtimationNativeActionFailureCodes.ExecutionFailed,
                "Browser interaction inputs are outside the governed action contract.");
        }
        catch (PlaywrightException exception)
        {
            return Failure(
                request,
                WebRunnerFailureCodes
                    .BrowserExecutionFailed,
                LimitErrorMessage(
                    exception.Message));
        }
        catch (InvalidOperationException exception)
            when (
                string.Equals(
                    exception.Message,
                    ArtimationNativeActionFailureCodes.ManifestRequired,
                    StringComparison.Ordinal))
        {
            return Failure(
                request,
                ArtimationNativeActionFailureCodes.ManifestRequired,
                "Browser screenshot output requires the governed evidence manifest pipeline.");
        }
        catch (InvalidOperationException exception)
            when (
                string.Equals(
                    exception.Message,
                    ArtimationNativeActionFailureCodes.UnsupportedAction,
                    StringComparison.Ordinal))
        {
            return Failure(
                request,
                ArtimationNativeActionFailureCodes.UnsupportedAction,
                "Browser action is not supported by the current native workflow adapter.");
        }
        catch (
            Exception exception)
            when (
                exception is JsonException ||
                exception is InvalidOperationException ||
                exception is KeyNotFoundException)
        {
            return Failure(
                request,
                ArtimationNativeActionFailureCodes
                    .ExecutionFailed,
                LimitErrorMessage(
                    exception.Message));
        }
    }

    private bool BindSession(
        ArtimationNativeActionRequest request,
        IReadOnlySet<string> allowedHosts)
    {
        if (!_executionId.HasValue)
        {
            _executionId =
                request.ExecutionId;

            _attemptId =
                request.AttemptId;

            _runnerInstanceId =
                request.RunnerInstanceId;

            _targetOrganizationId =
                request.TargetOrganizationId;

            _actorOrganizationId = request.ActorOrganizationId;
            _assessmentId = request.AssessmentId;
            _recipeDefinitionId = request.ArtimationDefinitionId;
            _recipeVersionId = request.ArtimationVersionId;

            _allowedHosts =
                new HashSet<string>(
                    allowedHosts,
                    StringComparer.OrdinalIgnoreCase);

            return true;
        }

        return
            _executionId ==
                request.ExecutionId &&
            _attemptId ==
                request.AttemptId &&
            _runnerInstanceId ==
                request.RunnerInstanceId &&
            _targetOrganizationId ==
                request.TargetOrganizationId &&
            _actorOrganizationId == request.ActorOrganizationId &&
            _assessmentId == request.AssessmentId &&
            _recipeDefinitionId == request.ArtimationDefinitionId &&
            _recipeVersionId == request.ArtimationVersionId &&
            _allowedHosts is not null &&
            _allowedHosts.SetEquals(
                allowedHosts);
    }

    private async Task EnsureStartedAsync(
        IReadOnlySet<string> allowedHosts,
        CancellationToken cancellationToken)
    {
        if (_page is not null)
        {
            return;
        }

        await _networkPolicy
            .ValidateAllowedHostsAsync(
                allowedHosts,
                cancellationToken);

        _playwright =
            await Playwright
                .CreateAsync()
                .WaitAsync(
                    cancellationToken);

        _browser =
            await _playwright.Chromium
                .LaunchAsync(
                    new BrowserTypeLaunchOptions
                    {
                        Headless =
                            true
                    })
                .WaitAsync(
                    cancellationToken);

        _context =
            await _browser
                .NewContextAsync(
                    new BrowserNewContextOptions
                    {
                        AcceptDownloads =
                            false,
                        IgnoreHTTPSErrors =
                            false,
                        JavaScriptEnabled =
                            true,
                        Locale =
                            "en-US",
                        TimezoneId =
                            "UTC",
                        ServiceWorkers =
                            ServiceWorkerPolicy.Block,
                        ViewportSize =
                            new ViewportSize
                            {
                                Width =
                                    1440,
                                Height =
                                    900
                            }
                    })
                .WaitAsync(
                    cancellationToken);

        _context.SetDefaultTimeout(
            30000);

        _context.SetDefaultNavigationTimeout(
            30000);

        await _context.RouteAsync(
            "**/*",
            async route =>
            {
                if (
                    await _networkPolicy
                        .IsHttpRequestAllowedAsync(
                            route.Request.Url,
                            allowedHosts,
                            cancellationToken))
                {
                    await route.ContinueAsync();
                }
                else
                {
                    await route.AbortAsync(
                        "blockedbyclient");
                }
            });

        await _context.RouteWebSocketAsync(
            "**/*",
            webSocket =>
            {
                if (
                    _networkPolicy
                        .IsWebSocketAllowedWithResolution(
                            webSocket.Url,
                            allowedHosts,
                            cancellationToken))
                {
                    webSocket.ConnectToServer();
                    return;
                }

                _ =
                    webSocket.CloseAsync(
                        new WebSocketRouteCloseOptions
                        {
                            Code =
                                1008,
                            Reason =
                                "Blocked by Artimation network policy."
                        });
            });

        _page =
            await _context.NewPageAsync()
                .WaitAsync(
                    cancellationToken);
    }

    private async Task<string> ExecuteActionAsync(
        string actionType,
        JsonElement inputs,
        CancellationToken cancellationToken)
    {
        var page =
            _page ??
            throw new InvalidOperationException(
                "Browser workflow session is not initialized.");

        var interaction = WebRunnerInteractionRules.FromWorkflowInputs(actionType, inputs);
        if (interaction is not null)
        {
            await PlaywrightWebInteractions.TryExecuteAsync(page, interaction, cancellationToken);
            return "{}";
        }

        switch (actionType)
        {
            case "browser.navigate":
                await page.GotoAsync(
                        Text(inputs, "url"),
                        new PageGotoOptions
                        {
                            WaitUntil =
                                WaitUntilState
                                    .DOMContentLoaded
                        })
                    .WaitAsync(
                        cancellationToken);
                return "{}";

            case "browser.click":
                await page.Locator(
                        Text(
                            inputs,
                            "selector"))
                    .ClickAsync()
                    .WaitAsync(
                        cancellationToken);
                return "{}";

            case "browser.fill":
                await page.Locator(
                        Text(
                            inputs,
                            "selector"))
                    .FillAsync(
                        Text(
                            inputs,
                            "value"))
                    .WaitAsync(
                        cancellationToken);
                return "{}";

            case "browser.extract-table":
            {
                var json = await PlaywrightTableCapture.CaptureAsync(page,
                    WebRunnerTableRules.FromWorkflowInputs(inputs), cancellationToken);
                using var table = JsonDocument.Parse(json);
                return Canonical(new { table = table.RootElement.Clone() });
            }

            case "browser.extract-text":
            {
                var value =
                    await page.Locator(
                            Text(
                                inputs,
                                "selector"))
                        .InnerTextAsync()
                        .WaitAsync(
                            cancellationToken);

                return Canonical(
                    new
                    {
                        value
                    });
            }

            case "browser.extract-attribute":
            {
                var value =
                    await page.Locator(
                            Text(
                                inputs,
                                "selector"))
                        .GetAttributeAsync(
                            Text(
                                inputs,
                                "attributeName"))
                        .WaitAsync(
                            cancellationToken);

                if (value is null)
                {
                    throw new PlaywrightException(
                        "The requested browser attribute was not present.");
                }

                return Canonical(
                    new
                    {
                        value
                    });
            }

            case "browser.select-option":
                await page.Locator(
                        Text(
                            inputs,
                            "selector"))
                    .SelectOptionAsync(
                        Text(
                            inputs,
                            "value"))
                    .WaitAsync(
                        cancellationToken);
                return "{}";

            case "browser.screenshot":
                throw new InvalidOperationException(
                    ArtimationNativeActionFailureCodes
                        .ManifestRequired);

            default:
                throw new InvalidOperationException(
                    ArtimationNativeActionFailureCodes
                        .UnsupportedAction);
        }
    }

    private static string Text(
        JsonElement inputs,
        string name)
    {
        if (
            !inputs.TryGetProperty(
                name,
                out var value) ||
            value.ValueKind !=
                JsonValueKind.String ||
            string.IsNullOrWhiteSpace(
                value.GetString()))
        {
            throw new InvalidOperationException(
                $"Browser action input '{name}' is required.");
        }

        return value.GetString()!;
    }

    private static string Canonical(
        object value) =>
        ArtimationInvocationRules
            .CanonicalObject(
                JsonSerializer.Serialize(
                    value),
                65536);

    private static ArtimationNativeActionResult
        Success(
            ArtimationNativeActionRequest request,
            string outputsJson) =>
        new(
            request.InvocationId,
            request.InvocationConcurrencyToken,
            true,
            outputsJson,
            null,
            null);

    private static ArtimationNativeActionResult
        Failure(
            ArtimationNativeActionRequest request,
            string code,
            string message) =>
        new(
            request.InvocationId,
            request.InvocationConcurrencyToken,
            false,
            "{}",
            code,
            LimitErrorMessage(
                message));

    private static string LimitErrorMessage(
        string value)
    {
        const int maximumLength =
            2000;

        return value.Length <=
            maximumLength
            ? value
            : value[..maximumLength];
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed =
            true;

        if (_context is not null)
        {
            try
            {
                await _context.CloseAsync();
            }
            catch
            {
            }
        }

        if (_browser is not null)
        {
            try
            {
                await _browser.CloseAsync();
            }
            catch
            {
            }
        }

        _playwright?.Dispose();

        _page =
            null;

        _context =
            null;

        _browser =
            null;

        _playwright =
            null;
    }
}
