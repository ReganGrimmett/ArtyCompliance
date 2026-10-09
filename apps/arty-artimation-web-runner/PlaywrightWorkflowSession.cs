using System.Text.Json;
using Arty.Application.Artimation;
using Arty.Application.Artimation.Evidence;
using Arty.Application.Artimation.Workflow;
using Arty.Application.Artimation.Web;
using Arty.Infrastructure.Artimation.Runner;
using Microsoft.Playwright;

namespace Arty.Artimation.WebRunner;

/// <summary>
/// Attempt-scoped Playwright session for compiled browser actions. The same page
/// is retained across durable scheduler invocations. A session is permanently
/// bound to one execution/attempt/runner/target and one immutable Connection host-metadata set.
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
    private string? _authoringTestFingerprint;

    private IReadOnlySet<string>? _allowedHosts;

    private bool _disposed;
    private readonly bool _allowInteractiveAuthentication;
    private string? _authenticationFingerprint;
    private bool _authenticated;
    private Guid? _collectionSessionId;
    private string? _collectionSessionAuthorityFingerprint;
    private int? _collectionSessionOrdinal;
    private PlaywrightDownloadCapture? _downloadCapture;
    private readonly HashSet<Guid> _downloadInvocations = new();
    private readonly SemaphoreSlim _actionGate = new(1, 1);
    private ICDPSession? _zoomSession;
    private int _pageZoomPercent = 100;
    private bool _beginCollectionArtifact;
    private readonly CancellationTokenSource _sessionLifetime = new();

    public PlaywrightWorkflowSession(
        WebRunnerNetworkPolicy? networkPolicy = null, bool allowInteractiveAuthentication = false)
    {
        _allowInteractiveAuthentication = allowInteractiveAuthentication;
        _networkPolicy =
            networkPolicy ??
            new WebRunnerNetworkPolicy();
    }

    // Test fixtures supply an actual isolated Chromium page without external navigation.
    internal PlaywrightWorkflowSession(IPage page, WebRunnerNetworkPolicy? policy = null,
        Func<HttpMessageHandler>? downloadTransport = null, bool allowInteractiveAuthentication = false)
    {
        _allowInteractiveAuthentication = allowInteractiveAuthentication;
        _page = page ?? throw new ArgumentNullException(nameof(page));
        _context = page.Context;
        _networkPolicy = policy ?? new WebRunnerNetworkPolicy();
        _downloadCapture = new PlaywrightDownloadCapture(_networkPolicy, downloadTransport);
    }

    public async Task<ArtimationNativeActionResult> ExecuteAsync(
        ArtimationNativeActionRequest request, CancellationToken cancellationToken = default)
    {
        await _actionGate.WaitAsync(cancellationToken);
        try { return await ExecuteCoreAsync(request, cancellationToken); }
        finally { _actionGate.Release(); }
    }
    private async Task<ArtimationNativeActionResult>
        ExecuteCoreAsync(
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
            !ArtimationNativePurposeRules.IsValid(request) ||
            !ArtimationWorkflowActionCatalog.TryGet(request.ActionType, request.ActionVersion, out var requestedAction) ||
            requestedAction is null ||
            !requestedAction.SupportedRunnerTypes.Contains(ArtimationRunnerTypes.Web, StringComparer.Ordinal) ||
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

        if (request.CollectionSession is { } collectionSession)
        {
            try { WebBrowserCollectionSessionRules.Require(collectionSession, request); }
            catch (WebRunnerValidationException)
            {
                return Failure(request, ArtimationNativeActionFailureCodes.SessionMismatch,
                    "The Assessment collection browser session is no longer authorized.");
            }
        }
        else if (_collectionSessionId.HasValue)
            return Failure(request, ArtimationNativeActionFailureCodes.SessionMismatch,
                "The Assessment collection browser session requires its original server admission.");
        if (request.MicrosoftAuthentication is { } authentication)
        {
            try
            {
                if (!_allowInteractiveAuthentication) throw new WebRunnerValidationException("Interactive browser execution is not enabled on this runner.");
                WebMicrosoftAuthenticationRules.Require(authentication, request);
                if (request.ActionType == WebMicrosoftAuthenticationRules.ActionType)
                {
                    using var declared = JsonDocument.Parse(request.InputsJson);
                    ValidateAuthenticationInputs(request.ActionVersion, declared.RootElement);
                }
                if(_executionId.HasValue && _authenticationFingerprint is null)throw new WebRunnerValidationException("An existing noninteractive session cannot gain Microsoft authentication authority.");
                if (_authenticationFingerprint is not null && _authenticationFingerprint != authentication.BindingFingerprint && !CanAdvanceCollectionSession(request, allowedHosts) ||
                    !_authenticated && request.ActionType != WebMicrosoftAuthenticationRules.ActionType && request.AuthoringTest is null)
                    throw new WebRunnerValidationException("Microsoft authentication must establish this exact session first.");
            }
            catch (Exception exception) when (exception is WebRunnerValidationException or JsonException)
            {
                return Failure(request, ArtimationNativeActionFailureCodes.SessionMismatch, "Interactive Microsoft authentication authority is unavailable or does not match the session.");
            }
        }
        else if (request.ActionType == WebMicrosoftAuthenticationRules.ActionType || _authenticationFingerprint is not null)
            return Failure(request, ArtimationNativeActionFailureCodes.SessionMismatch, "Interactive Microsoft authentication requires its original server admission.");
        if (request.ActionType == "browser.download")
        {
            try
            {
                if (request.WebDownload is null) throw new ArtimationValidationException("binding", "Missing binding.");
                WebRunnerDownloadRules.ValidateBinding(request.WebDownload, request);
                if (!_downloadInvocations.Add(request.InvocationId))
                    throw new ArtimationValidationException("replay", "Already consumed invocation.");
            }
            catch (ArtimationValidationException)
            {
                return Failure(request, ArtimationNativeActionFailureCodes.SessionMismatch,
                    "Governed download admission is invalid or has already been consumed.");
            }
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
                cancellationToken, request.MicrosoftAuthentication is not null);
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
            if (_beginCollectionArtifact)
            {
                // Retain only the authenticated context. A new Artifact must not inherit
                // the previous page's panels, zoom, popups or pending navigation commands.
                var previousPages = _context!.Pages.ToArray();
                _page = await _context.NewPageAsync().WaitAsync(timeout.Token);
                foreach (var previous in previousPages)
                    if (!previous.IsClosed) await previous.CloseAsync().WaitAsync(timeout.Token);
                _zoomSession = null;
                _pageZoomPercent = 100;
                _beginCollectionArtifact = false;
            }
            // The authored action deadline governs waits, including Playwright actionability.
            _page!.SetDefaultTimeout((float)Math.Max(1, Math.Min(remaining.TotalMilliseconds, actionTimeout.TotalMilliseconds)));
            _page.SetDefaultNavigationTimeout((float)Math.Max(1, Math.Min(remaining.TotalMilliseconds, actionTimeout.TotalMilliseconds)));
            using var scopedInputs = JsonDocument.Parse(request.InputsJson);
            if (scopedInputs.RootElement.ValueKind != JsonValueKind.Object) throw new WebRunnerValidationException("Browser inputs must be an object.");
            if (scopedInputs.RootElement.EnumerateObject().Count(value => value.Name == "frameSelector") > 1) throw new WebRunnerValidationException("Frame scope must be unique.");
            if (scopedInputs.RootElement.TryGetProperty("frameSelector", out _) &&
                (!ArtimationWorkflowActionCatalog.TryGet(request.ActionType, request.ActionVersion, out var frameContract) ||
                 !frameContract!.Inputs.Any(input => input.Name == "frameSelector")))
                throw new WebRunnerValidationException("Frame targeting requires the governed version-two selector contract.");
            if (ArtimationWorkflowActionCatalog.TryGet(request.ActionType, request.ActionVersion, out var captureContract))
            {
                WebRunnerBoundedCaptureRules.ValidatePublication(captureContract!, scopedInputs.RootElement);
                ArtimationSemanticBrowserRules.ValidateBoundInputs(captureContract!, scopedInputs.RootElement);
            }
            if (request.ActionType == WebMicrosoftAuthenticationRules.ActionType)
            {
                using var authInputs = JsonDocument.Parse(request.InputsJson);
                ValidateAuthenticationInputs(request.ActionVersion, authInputs.RootElement);
                var authenticationDestination = AuthenticationDestination(request.ActionVersion, authInputs.RootElement);
                _authenticationFingerprint = request.MicrosoftAuthentication!.BindingFingerprint;
                await PlaywrightMicrosoftAuthentication.WaitAsync(_page!, request.MicrosoftAuthentication, timeout.Token, _allowedHosts!, authenticationDestination);
                _authenticated=true;
                return Success(request,"{}");
            }
            if (request.MicrosoftAuthentication is { } testAuth && !_authenticated && request.AuthoringTest is not null)
            {
                _authenticationFingerprint = testAuth.BindingFingerprint;
                await PlaywrightMicrosoftAuthentication.WaitAsync(_page!, testAuth, timeout.Token,_allowedHosts!);
                _authenticated = true;
            }
            if(request.MicrosoftAuthentication is not null)
                await PlaywrightMicrosoftAuthentication.RequireNotAuthenticationScreenAsync(_page!,timeout.Token);
            if (request.ActionType == "browser.download")
            {
                _downloadCapture ??= new PlaywrightDownloadCapture(_networkPolicy);
                var capture = await _downloadCapture.CaptureAsync(_page!, request, timeout.Token);
                timeout.Token.ThrowIfCancellationRequested();
                var payload = request.AuthoringTest is null ? ArtimationEvidenceRules.FromWebRunnerDownload(capture, request) :
                    ArtimationEvidenceRules.FromAuthoringTestWebRunnerDownload(capture,request);
                // Metadata may enter the durable invocation; verified bytes remain separate
                // until the authenticated worker/evidence pipeline materializes quarantine.
                var descriptor = payload.Descriptor;
                var downloadOutputs = Canonical(new
                {
                    file = new
                    {
                        bindingFingerprint = capture.Binding.BindingFingerprint,
                        invocationId = request.InvocationId,
                        key = descriptor.OutputKey, kind = descriptor.Kind,
                        fileName = descriptor.FileName, contentType = descriptor.ContentType,
                        bytes = descriptor.FileSizeBytes, sha256 = descriptor.Sha256Hex
                    }
                });
                return Success(request, downloadOutputs) with
                {
                    DownloadCapture = capture with { File = capture.File with { Content = payload.Content } },
                    CapturedOutputs = [new("file", payload.Content, payload.Descriptor.Sha256Hex, payload.Descriptor.ObservedAtUtc)]
                };
            }
            if (request.ActionType == "browser.screenshot")
            {
                using var screenshotInputs = JsonDocument.Parse(request.InputsJson);
                var bytes = await PlaywrightEvidenceCapture.ScreenshotAsync(_page!, screenshotInputs.RootElement, timeout.Token, await PlaywrightFrameScope.ResolveAsync(_page!, screenshotInputs.RootElement, _allowedHosts!, timeout.Token));
                if (_pageZoomPercent != 100)
                {
                    var restored = await PlaywrightPageZoom.ApplyAsync(_page!, _zoomSession, _pageZoomPercent, timeout.Token);
                    _zoomSession = restored.Session;
                }
                if (bytes.Length == 0 || bytes.LongLength > WebRunnerDownloadRules.MaximumFileBytes)
                    return Failure(request, ArtimationNativeActionFailureCodes.ExecutionFailed, "Governed screenshot exceeded the capture limit.");
                var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant();
                return Success(request, Canonical(new { file = new { bytes = bytes.LongLength, sha256 = hash } })) with
                { CapturedOutputs = [new("file", bytes, hash, DateTime.UtcNow)] };
            }
            using var document =
                JsonDocument.Parse(
                    request.InputsJson);

            var inputs =
                document.RootElement;

            var outputs =
                await ExecuteActionAsync(
                    request.ActionType,
                    request.ActionVersion,
                    inputs,
                    timeout.Token);

            if (request.MicrosoftAuthentication is not null)
                await PlaywrightMicrosoftAuthentication.RequireNotAuthenticationScreenAsync(_page!, timeout.Token);
            if (request.ActionType == "browser.extract-table")
            {
                using var tableOutputs = JsonDocument.Parse(outputs);
                var table = ArtimationInvocationRules.CanonicalObject(tableOutputs.RootElement.GetProperty("table").GetRawText(), 60000);
                var bytes = System.Text.Encoding.UTF8.GetBytes(table);
                var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant();
                return Success(request, outputs) with { CapturedOutputs = [new("table", bytes, hash, DateTime.UtcNow)] };
            }
            return Success(request, outputs);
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
        catch (Exception exception) when (exception is ArtimationValidationException or
            ArtimationEvidenceValidationException or HttpRequestException or IOException or
            WebRunnerNetworkPolicyException)
        {
            return Failure(request, WebRunnerFailureCodes.OutputValidationFailed,
                "Governed download capture failed its admitted file, network or evidence contract.");
        }
        catch (ArtimationValidationException)
        {
            return Failure(request, WebRunnerFailureCodes.OutputValidationFailed,
                "Browser capture inputs are outside the governed bounded-region contract.");
        }
        catch (WebRunnerOutputValidationException)
        {
            return Failure(request, WebRunnerFailureCodes.OutputValidationFailed,
                "Browser evidence or assertion failed its governed visible-state, unique-selector or capture contract.");
        }
        catch (PlaywrightSemanticTargetException exception)
        {
            return Failure(request, ArtimationNativeActionFailureCodes.ExecutionFailed,
                LimitErrorMessage(exception.Message));
        }
        catch (WebRunnerValidationException)
        {
            return Failure(request, ArtimationNativeActionFailureCodes.ExecutionFailed,
                "Browser interaction inputs are outside the governed action contract.");
        }
        catch (TimeoutException)
        {
            await DisposeAsync();
            return Failure(request, ArtimationNativeActionFailureCodes.DeadlineExceeded,
                "The requested page or control did not become ready within this step's wait time.");
        }
        catch (PlaywrightException exception)
        {
            return Failure(request, WebRunnerFailureCodes.BrowserExecutionFailed,
                request.ActionType == "browser.download" || request.MicrosoftAuthentication is not null ? "Governed browser operation failed."
                    : LimitErrorMessage(exception.Message));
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

    internal bool CanRetainCollectionSession(WebBrowserCollectionSessionBinding binding) =>
        !_disposed && _authenticated && _collectionSessionId == binding.SessionId &&
        _collectionSessionAuthorityFingerprint == binding.AuthorityFingerprint &&
        _collectionSessionOrdinal == binding.Ordinal && binding.ExpiresAtUtc > DateTime.UtcNow;

    internal bool CanResumeCollectionSession(WebBrowserCollectionSessionBinding binding) =>
        !_disposed && _authenticated && _collectionSessionId == binding.SessionId &&
        _collectionSessionAuthorityFingerprint == binding.AuthorityFingerprint &&
        _collectionSessionOrdinal.HasValue && binding.Ordinal > _collectionSessionOrdinal.Value &&
        _runnerInstanceId == binding.RunnerInstanceId && _targetOrganizationId == binding.TargetOrganizationId &&
        _actorOrganizationId == binding.ActorOrganizationId && _assessmentId == binding.AssessmentId &&
        binding.ExpiresAtUtc > DateTime.UtcNow;
    private bool CanAdvanceCollectionSession(ArtimationNativeActionRequest request, IReadOnlySet<string> allowedHosts) =>
        request.CollectionSession is { } binding && _authenticated &&
        request.ActionType == WebMicrosoftAuthenticationRules.ActionType &&
        _collectionSessionId == binding.SessionId &&
        _collectionSessionAuthorityFingerprint == binding.AuthorityFingerprint &&
        _collectionSessionOrdinal.HasValue && binding.Ordinal > _collectionSessionOrdinal.Value &&
        _runnerInstanceId == request.RunnerInstanceId && _targetOrganizationId == request.TargetOrganizationId &&
        _actorOrganizationId == request.ActorOrganizationId && _assessmentId == request.AssessmentId &&
        _allowedHosts is not null && _allowedHosts.SetEquals(allowedHosts);

    private bool BindSession(
        ArtimationNativeActionRequest request,
        IReadOnlySet<string> allowedHosts)
    {
        if (!_executionId.HasValue)
        {
            BindIdentity(request, allowedHosts);
            return true;
        }

        if (_executionId == request.ExecutionId && _attemptId == request.AttemptId &&
            _runnerInstanceId == request.RunnerInstanceId && _targetOrganizationId == request.TargetOrganizationId &&
            _actorOrganizationId == request.ActorOrganizationId && _assessmentId == request.AssessmentId &&
            _recipeDefinitionId == request.ArtimationDefinitionId && _recipeVersionId == request.ArtimationVersionId &&
            _authoringTestFingerprint == ArtimationNativePurposeRules.Fingerprint(request.AuthoringTest) &&
            _allowedHosts is not null && _allowedHosts.SetEquals(allowedHosts)) return true;

        if (!CanAdvanceCollectionSession(request, allowedHosts)) return false;
        BindIdentity(request, allowedHosts);
        _authenticationFingerprint = null;
        _beginCollectionArtifact = true;
        return true;
    }

    private void BindIdentity(ArtimationNativeActionRequest request, IReadOnlySet<string> allowedHosts)
    {
        _executionId = request.ExecutionId;
        _attemptId = request.AttemptId;
        _runnerInstanceId = request.RunnerInstanceId;
        _targetOrganizationId = request.TargetOrganizationId;
        _actorOrganizationId = request.ActorOrganizationId;
        _assessmentId = request.AssessmentId;
        _recipeDefinitionId = request.ArtimationDefinitionId;
        _recipeVersionId = request.ArtimationVersionId;
        _authoringTestFingerprint = ArtimationNativePurposeRules.Fingerprint(request.AuthoringTest);
        _allowedHosts = new HashSet<string>(allowedHosts, StringComparer.OrdinalIgnoreCase);
        if (request.CollectionSession is { } binding)
        {
            _collectionSessionId = binding.SessionId;
            _collectionSessionAuthorityFingerprint = binding.AuthorityFingerprint;
            _collectionSessionOrdinal = binding.Ordinal;
        }
    }
    private async Task EnsureStartedAsync(
        IReadOnlySet<string> allowedHosts,
        CancellationToken cancellationToken, bool interactive = false)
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
                        Headless = !interactive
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
                            _sessionLifetime.Token))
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
                            _sessionLifetime.Token))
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

        if (interactive)
        {
            await InteractiveBrowserWindowPresenter.PresentAsync(cancellationToken);
        }
    }

    private async Task<string> ExecuteActionAsync(
        string actionType,
        int actionVersion,
        JsonElement inputs,
        CancellationToken cancellationToken)
    {
        var page =
            _page ??
            throw new InvalidOperationException(
                "Browser workflow session is not initialized.");

        var frame = await PlaywrightFrameScope.ResolveAsync(page, inputs, _allowedHosts!, cancellationToken);
        var semantic = ArtimationWorkflowActionCatalog.IsSemanticBrowserAction(actionType, actionVersion);
        var interaction = semantic ? null : WebRunnerInteractionRules.FromWorkflowInputs(actionType, inputs);
        if (interaction is not null)
        {
            await PlaywrightWebInteractions.TryExecuteAsync(page, interaction, cancellationToken, frame);
            return "{}";
        }

        switch (actionType)
        {
            case "browser.navigate":
                var destination = actionVersion == 2 ? SemanticDestination(inputs) : Text(inputs, "url");
                await page.GotoAsync(
                        destination,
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
                if (semantic)
                {
                    await (await PlaywrightSemanticLocator.ResolveAsync(page, _allowedHosts!, Text(inputs, "target"), OptionalText(inputs, "area"), cancellationToken, selection: OptionalText(inputs, "selection")))
                        .ClickAsync().WaitAsync(cancellationToken);
                    return "{}";
                }
                await frame.Locator(
                        Text(
                            inputs,
                            "selector"))
                    .ClickAsync()
                    .WaitAsync(
                    cancellationToken);
                return "{}";

            case "browser.conditional-access.open-setting":
                if (actionVersion == ArtimationConditionalAccessNavigationRules.GuidedVersion)
                {
                    var intent = ArtimationConditionalAccessNavigationRules.Parse(inputs);
                    await PlaywrightConditionalAccessNavigator.NavigateAsync(
                        page, _allowedHosts!, intent, cancellationToken);
                    // Navigation has no declared outputs in its immutable action contract.
                    // Extra diagnostic fields would reject the outcome before the next Wait For/Screenshot.
                    return "{}";
                }
                await (await PlaywrightSemanticLocator.ResolveConditionalAccessSettingAsync(
                        page, _allowedHosts!, Text(inputs, "setting"), cancellationToken))
                    .ClickAsync().WaitAsync(cancellationToken);
                return "{}";

            case "browser.page-zoom":
            {
                var requested = Integer(inputs, "zoomLevel");
                var zoom = await PlaywrightPageZoom.ApplyAsync(page, _zoomSession, requested, cancellationToken);
                _zoomSession = zoom.Session;
                _pageZoomPercent = zoom.AppliedPercent;
                return "{}"; // Page Zoom also has no declared workflow outputs.
            }

            case "browser.fill":
                if (semantic)
                {
                    var field = await PlaywrightSemanticLocator.ResolveFieldAsync(
                        page, _allowedHosts!, Text(inputs, "field"), OptionalText(inputs, "area"), cancellationToken);
                    if (OptionalFlag(inputs, "replaceExisting", true))
                        await field.FillAsync(Text(inputs, "value")).WaitAsync(cancellationToken);
                    else
                    {
                        await field.FocusAsync().WaitAsync(cancellationToken);
                        await field.PressSequentiallyAsync(Text(inputs, "value")).WaitAsync(cancellationToken);
                    }
                    return "{}";
                }
                await frame.Locator(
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

            case "browser.assert-text" when semantic:
                _ = await PlaywrightSemanticLocator.ResolveAsync(page, _allowedHosts!, Text(inputs, "text"), OptionalText(inputs, "area"), cancellationToken, OptionalFlag(inputs, "exact", false));
                return "{}";
            case "browser.assert-checked" when semantic:
            {
                var control = await PlaywrightSemanticLocator.ResolveFieldAsync(
                    page, _allowedHosts!, Text(inputs, "control"), OptionalText(inputs, "area"), cancellationToken);
                var expected = !string.Equals(OptionalText(inputs, "state"), "Not selected", StringComparison.Ordinal);
                await WaitForCheckedStateAsync(
                    control, expected, cancellationToken);
                return "{}";
            }
            case "browser.assert-text":
            case "browser.assert-checked":
                await PlaywrightEvidenceCapture.AssertAsync(page, actionType, inputs, cancellationToken, frame);
                return "{}";

            case "browser.extract-table":
            {
                var json = await PlaywrightTableCapture.CaptureAsync(page,
                    WebRunnerTableRules.FromWorkflowInputs(inputs), cancellationToken, frame);
                using var table = JsonDocument.Parse(json);
                return Canonical(new { table = table.RootElement.Clone() });
            }

            case "browser.extract-text":
            {
                var value =
                    await frame.Locator(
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
                    await frame.Locator(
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
                if (semantic)
                {
                    await (await PlaywrightSemanticLocator.ResolveFieldAsync(page, _allowedHosts!, Text(inputs, "field"), OptionalText(inputs, "area"), cancellationToken))
                        .SelectOptionAsync(new SelectOptionValue { Label = Text(inputs, "option") }).WaitAsync(cancellationToken);
                    return "{}";
                }
                await frame.Locator(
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

            case "browser.wait" when semantic:
            {
                var target = await PlaywrightSemanticLocator.ResolveAsync(
                    page, _allowedHosts!, Text(inputs, "target"), OptionalText(inputs, "area"), cancellationToken);
                if (string.Equals(OptionalText(inputs, "condition"), "Control becomes available", StringComparison.Ordinal))
                    while (!await target.IsEnabledAsync().WaitAsync(cancellationToken))
                        await Task.Delay(150, cancellationToken);
                return "{}";
            }

            case "browser.find":
                _ = await PlaywrightSemanticLocator.ResolveAsync(
                    page, _allowedHosts!, Text(inputs, "target"), OptionalText(inputs, "area"), cancellationToken, IsExactMatch(inputs));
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

    private static async Task WaitForCheckedStateAsync(
        ILocator control,
        bool expected,
        CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await control.IsCheckedAsync().WaitAsync(cancellationToken) == expected) return;
            await Task.Delay(150, cancellationToken);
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

    private static string? OptionalText(JsonElement inputs, string name) =>
        inputs.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String &&
        !string.IsNullOrWhiteSpace(value.GetString()) ? value.GetString()!.Trim() : null;

    private static int Integer(JsonElement inputs, string name)
    {
        if (!inputs.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Number ||
            !value.TryGetInt32(out var number))
            throw new WebRunnerValidationException($"Browser action input '{name}' must be a whole number.");
        return number;
    }

    private static void ValidateAuthenticationInputs(int version, JsonElement inputs)
    {
        if (inputs.ValueKind != JsonValueKind.Object)
            throw new WebRunnerValidationException("Human authentication inputs must be an object.");

        if (version == 1)
        {
            if (inputs.EnumerateObject().Any())
                throw new WebRunnerValidationException("The historical sign-in action does not accept workflow inputs.");
            return;
        }

        if (version != 2 || inputs.EnumerateObject().Any(property =>
                property.Name is not ("destination" or "continueWhen")))
            throw new WebRunnerValidationException("Human authentication accepts only the approved Microsoft destination and completion condition.");

        _ = AuthenticationDestination(version, inputs);
        var continueWhen = OptionalText(inputs, "continueWhen");
        if (continueWhen is not null && !string.Equals(
                continueWhen,
                "Microsoft sign-in completes and the destination opens",
                StringComparison.Ordinal))
            throw new WebRunnerValidationException("The Microsoft sign-in completion condition is invalid.");
    }

    private static Uri? AuthenticationDestination(int version, JsonElement inputs)
    {
        if (version == 1) return null;
        var destination = new Uri(SemanticDestination(inputs), UriKind.Absolute);
        if (!string.Equals(destination.Host, WebMicrosoftAuthenticationRules.PortalHost, StringComparison.OrdinalIgnoreCase))
            throw new WebRunnerValidationException("Microsoft sign-in must open an approved Microsoft Entra destination.");
        return destination;
    }

    private static bool IsExactMatch(JsonElement inputs) =>
        OptionalText(inputs, "match") is "Exact visible wording" or "Exact name";

    private static bool OptionalFlag(JsonElement inputs, string name, bool fallback) =>
        !inputs.TryGetProperty(name, out var value)
            ? fallback
            : value.ValueKind is JsonValueKind.True or JsonValueKind.False
                ? value.GetBoolean()
                : throw new WebRunnerValidationException($"Browser action input '{name}' must be Yes or No.");
    private static string SemanticDestination(JsonElement inputs)
    {
        var value = Text(inputs, "destination").Trim();
        if (string.Equals(value, "Microsoft Entra", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "Microsoft Entra admin center", StringComparison.OrdinalIgnoreCase))
            return "https://entra.microsoft.com/";
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(uri.UserInfo))
            throw new PlaywrightSemanticTargetException("Enter an approved HTTPS address or choose Microsoft Entra.");
        return uri.AbsoluteUri;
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

        _sessionLifetime.Cancel();
        Exception? cleanupFailure = null;

        if (_context is not null)
        {
            try
            {
                await _context.CloseAsync();
            }
            catch (Exception exception)
            {
                cleanupFailure = exception;
            }
        }

        if (_browser is not null)
        {
            try
            {
                await _browser.CloseAsync();
            }
            catch (Exception exception)
            {
                cleanupFailure ??= exception;
            }
        }

        try
        {
            _playwright?.Dispose();
        }
        catch (Exception exception)
        {
            cleanupFailure ??= exception;
        }
        finally
        {
            _page = null;
            _context = null;
            _browser = null;
            _playwright = null;
            _executionId = null;
            _attemptId = null;
            _runnerInstanceId = null;
            _targetOrganizationId = null;
            _actorOrganizationId = null;
            _assessmentId = null;
            _recipeDefinitionId = null;
            _recipeVersionId = null;
            _authoringTestFingerprint = null;
            _allowedHosts = null;
            _authenticationFingerprint = null;
            _authenticated = false;
            _collectionSessionId = null;
            _collectionSessionAuthorityFingerprint = null;
            _collectionSessionOrdinal = null;
            _downloadCapture = null;
            _downloadInvocations.Clear();
        }

        if (cleanupFailure is not null)
        {
            throw new ArtimationRunnerHostException(
                "artimation.runner.host.browser_session_cleanup_failed");
        }
    }
}
