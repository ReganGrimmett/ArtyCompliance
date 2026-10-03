using System.Security.Cryptography;
using Arty.Application.Artimation.Web;
using Microsoft.Playwright;

namespace Arty.Artimation.WebRunner;

public sealed class PlaywrightWebRunner
    : IWebRunner
{
    private readonly WebRunnerNetworkPolicy
        _networkPolicy;

    public PlaywrightWebRunner(
        WebRunnerNetworkPolicy? networkPolicy = null)
    {
        _networkPolicy =
            networkPolicy ??
            new WebRunnerNetworkPolicy();
    }

    public async Task<WebRunnerExecutionResult>
        ExecuteAsync(
            WebRunnerExecutionRequest request,
            CancellationToken cancellationToken = default)
    {
        WebRunnerRules.Validate(request);

        var allowedHosts =
            WebRunnerRules.NormalizeAllowedHosts(
                request.AllowedHosts);

        await _networkPolicy
            .ValidateAllowedHostsAsync(
                allowedHosts,
                cancellationToken);

        var startedAtUtc =
            DateTime.UtcNow;

        var outputs =
            new Dictionary<string, string>(
                StringComparer.Ordinal);

        var capturedFiles =
            new List<WebRunnerCapturedFile>();

        using var timeoutSource =
            CancellationTokenSource
                .CreateLinkedTokenSource(
                    cancellationToken);

        timeoutSource.CancelAfter(
            TimeSpan.FromSeconds(
                request.TimeoutSeconds));

        var executionToken =
            timeoutSource.Token;

        IPlaywright? playwright = null;
        IBrowser? browser = null;
        IBrowserContext? context = null;

        try
        {
            playwright =
                await Playwright
                    .CreateAsync()
                    .WaitAsync(
                        executionToken);

            browser =
                await playwright
                    .Chromium
                    .LaunchAsync(
                        new BrowserTypeLaunchOptions
                        {
                            Headless = true
                        })
                    .WaitAsync(
                        executionToken);

            context =
                await browser
                    .NewContextAsync(
                        new BrowserNewContextOptions
                        {
                            AcceptDownloads = false,
                            IgnoreHTTPSErrors = false,
                            JavaScriptEnabled = true,
                            Locale = "en-US",
                            TimezoneId = "UTC",
                            ServiceWorkers =
                                ServiceWorkerPolicy.Block,
                            ViewportSize =
                                new ViewportSize
                                {
                                    Width =
                                        request.ViewportWidth,
                                    Height =
                                        request.ViewportHeight
                                }
                        })
                    .WaitAsync(
                        executionToken);

            context.SetDefaultTimeout(
                Math.Min(
                    request.TimeoutSeconds * 1000,
                    30000));

            context.SetDefaultNavigationTimeout(
                Math.Min(
                    request.TimeoutSeconds * 1000,
                    30000));

            await context
                .RouteAsync(
                    "**/*",
                    async route =>
                    {
                        if (
                            await _networkPolicy
                                .IsHttpRequestAllowedAsync(
                                    route.Request.Url,
                                    allowedHosts,
                                    executionToken))
                        {
                            await route
                                .ContinueAsync();
                        }
                        else
                        {
                            await route
                                .AbortAsync(
                                    "blockedbyclient");
                        }
                    });

            await context
                .RouteWebSocketAsync(
                    "**/*",
                    webSocket =>
                    {
                        if (
                            _networkPolicy
                                .IsWebSocketAllowedWithResolution(
                                    webSocket.Url,
                                    allowedHosts,
                                    executionToken))
                        {
                            webSocket.ConnectToServer();
                            return;
                        }

                        _ =
                            webSocket.CloseAsync(
                                new WebSocketRouteCloseOptions
                                {
                                    Code = 1008,
                                    Reason =
                                        "Blocked by Artimation " +
                                        "network policy."
                                });
                    });

            var page =
                await context
                    .NewPageAsync()
                    .WaitAsync(
                        executionToken);

            await page
                .GotoAsync(
                    request.StartUrl,
                    new PageGotoOptions
                    {
                        WaitUntil =
                            WaitUntilState
                                .DOMContentLoaded,
                        Timeout =
                            Math.Min(
                                request.TimeoutSeconds *
                                    1000,
                                30000)
                    })
                .WaitAsync(
                    executionToken);

            foreach (var step in request.Steps)
            {
                await ExecuteStepAsync(
                    page,
                    step,
                    outputs,
                    capturedFiles,
                    executionToken);
            }

            var pageTitle =
                await page
                    .TitleAsync()
                    .WaitAsync(
                        executionToken);

            return Success(
                request,
                startedAtUtc,
                DateTime.UtcNow,
                page.Url,
                pageTitle,
                outputs,
                capturedFiles);
        }
        catch (OperationCanceledException)
            when (
                !cancellationToken
                    .IsCancellationRequested)
        {
            return Failure(
                request,
                startedAtUtc,
                DateTime.UtcNow,
                WebRunnerFailureCodes.Timeout,
                "The Web Runner execution exceeded " +
                "its configured timeout.",
                outputs,
                capturedFiles);
        }
        catch (WebRunnerNetworkPolicyException exception)
        {
            return Failure(
                request,
                startedAtUtc,
                DateTime.UtcNow,
                WebRunnerFailureCodes
                    .NetworkPolicyDenied,
                LimitErrorMessage(
                    exception.Message),
                outputs,
                capturedFiles);
        }
        catch (WebRunnerOutputValidationException)
        {
            return Failure(request, startedAtUtc, DateTime.UtcNow, WebRunnerFailureCodes.OutputValidationFailed,
                "Captured browser output violates its governed shape or size contract.", outputs, capturedFiles);
        }
        catch (PlaywrightException exception)
        {
            return Failure(
                request,
                startedAtUtc,
                DateTime.UtcNow,
                WebRunnerFailureCodes
                    .BrowserExecutionFailed,
                LimitErrorMessage(
                    exception.Message),
                outputs,
                capturedFiles);
        }
        finally
        {
            if (context is not null)
            {
                try
                {
                    await context.CloseAsync();
                }
                catch
                {
                }
            }

            if (browser is not null)
            {
                try
                {
                    await browser.CloseAsync();
                }
                catch
                {
                }
            }

            playwright?.Dispose();
        }
    }

    internal static async Task ExecuteStepAsync(
        IPage page,
        WebRunnerStep step,
        IDictionary<string, string> outputs,
        ICollection<WebRunnerCapturedFile>
            capturedFiles,
        CancellationToken cancellationToken)
    {
        if (await PlaywrightWebInteractions.TryExecuteAsync(page, step, cancellationToken)) return;

        var timeout =
            step.TimeoutMilliseconds ??
            30000;

        switch (step.Kind)
        {
            case WebRunnerStepKind.Navigate:
                await page
                    .GotoAsync(
                        step.Url!,
                        new PageGotoOptions
                        {
                            WaitUntil =
                                WaitUntilState
                                    .DOMContentLoaded,
                            Timeout = timeout
                        })
                    .WaitAsync(
                        cancellationToken);

                break;

            case WebRunnerStepKind.Click:
                await page
                    .Locator(step.Selector!)
                    .ClickAsync(
                        new LocatorClickOptions
                        {
                            Timeout = timeout
                        })
                    .WaitAsync(
                        cancellationToken);

                break;

            case WebRunnerStepKind.Fill:
                await page
                    .Locator(step.Selector!)
                    .FillAsync(
                        step.Value!,
                        new LocatorFillOptions
                        {
                            Timeout = timeout
                        })
                    .WaitAsync(
                        cancellationToken);

                break;

            case WebRunnerStepKind.Screenshot:
            {
                var fileName =
                    step.FileName ??
                    $"{step.Key}.png";

                var content =
                    await page
                        .ScreenshotAsync(
                            new PageScreenshotOptions
                            {
                                FullPage =
                                    step.FullPage,
                                Type =
                                    ScreenshotType.Png
                            })
                        .WaitAsync(
                            cancellationToken);

                capturedFiles.Add(
                    new WebRunnerCapturedFile(
                        fileName,
                        "image/png",
                        content,
                        Convert.ToHexString(
                                SHA256.HashData(content))
                            .ToLowerInvariant()));

                break;
            }

            case WebRunnerStepKind.ExtractTable:
                outputs.Add(step.OutputKey!, await PlaywrightTableCapture.CaptureAsync(page, step, cancellationToken));
                break;

            case WebRunnerStepKind.ExtractText:
            {
                var value =
                    await page
                        .Locator(step.Selector!)
                        .InnerTextAsync(
                            new LocatorInnerTextOptions
                            {
                                Timeout = timeout
                            })
                        .WaitAsync(
                            cancellationToken);

                outputs.Add(
                    step.OutputKey!,
                    value);

                break;
            }

            case WebRunnerStepKind.ExtractAttribute:
            {
                var value =
                    await page
                        .Locator(step.Selector!)
                        .GetAttributeAsync(
                            step.AttributeName!,
                            new LocatorGetAttributeOptions
                            {
                                Timeout = timeout
                            })
                        .WaitAsync(
                            cancellationToken);

                if (value is null)
                {
                    throw new PlaywrightException(
                        $"Attribute " +
                        $"'{step.AttributeName}' was not " +
                        $"present for step '{step.Key}'.");
                }

                outputs.Add(
                    step.OutputKey!,
                    value);

                break;
            }

            case WebRunnerStepKind.SelectOption:
                await page
                    .Locator(step.Selector!)
                    .SelectOptionAsync(
                        step.Value!,
                        new LocatorSelectOptionOptions
                        {
                            Timeout = timeout
                        })
                    .WaitAsync(
                        cancellationToken);

                break;

            default:
                throw new InvalidOperationException(
                    $"Web Runner step kind " +
                    $"'{step.Kind}' is not supported.");
        }
    }

    private static WebRunnerExecutionResult Success(
        WebRunnerExecutionRequest request,
        DateTime startedAtUtc,
        DateTime completedAtUtc,
        string? finalUrl,
        string? pageTitle,
        IReadOnlyDictionary<string, string> outputs,
        IReadOnlyList<WebRunnerCapturedFile>
            capturedFiles)
    {
        return new WebRunnerExecutionResult(
            request.ExecutionId,
            request.ActorOrganizationId,
            request.TargetOrganizationId,
            request.AssessmentId,
            request.ArtimationDefinitionId,
            request.ArtimationVersionId,
            true,
            startedAtUtc,
            completedAtUtc,
            finalUrl,
            pageTitle,
            outputs,
            capturedFiles,
            null,
            null);
    }

    private static WebRunnerExecutionResult Failure(
        WebRunnerExecutionRequest request,
        DateTime startedAtUtc,
        DateTime completedAtUtc,
        string errorCode,
        string errorMessage,
        IReadOnlyDictionary<string, string> outputs,
        IReadOnlyList<WebRunnerCapturedFile>
            capturedFiles)
    {
        return new WebRunnerExecutionResult(
            request.ExecutionId,
            request.ActorOrganizationId,
            request.TargetOrganizationId,
            request.AssessmentId,
            request.ArtimationDefinitionId,
            request.ArtimationVersionId,
            false,
            startedAtUtc,
            completedAtUtc,
            null,
            null,
            outputs,
            capturedFiles,
            errorCode,
            errorMessage);
    }

    private static string LimitErrorMessage(
        string value)
    {
        const int maximumLength = 2000;

        if (value.Length <= maximumLength)
        {
            return value;
        }

        return value[..maximumLength];
    }
}