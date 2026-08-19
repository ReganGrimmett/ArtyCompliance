using Microsoft.Playwright;

namespace Arty.Api.Tests.Artimation;

public sealed class WebRunnerChromiumRuntimeTests
{
    [Fact]
    public async Task Chromium_runtime_launches_and_captures_real_png()
    {
        using var playwright =
            await Playwright.CreateAsync();

        await using var browser =
            await playwright.Chromium.LaunchAsync(
                new BrowserTypeLaunchOptions
                {
                    Headless = true
                });

        await using var context =
            await browser.NewContextAsync(
                new BrowserNewContextOptions
                {
                    ServiceWorkers =
                        ServiceWorkerPolicy.Block,
                    ViewportSize =
                        new ViewportSize
                        {
                            Width = 1280,
                            Height = 720
                        }
                });

        var page =
            await context.NewPageAsync();

        await page.SetContentAsync(
            """
            <!doctype html>
            <html>
              <head>
                <title>Artimation Runtime Test</title>
              </head>
              <body>
                <main>
                  <h1 id="artimation-status">
                    Artimation Web Runner
                  </h1>
                  <p>
                    Chromium runtime validation.
                  </p>
                </main>
              </body>
            </html>
            """);

        var title =
            await page.TitleAsync();

        var heading =
            await page
                .Locator("#artimation-status")
                .InnerTextAsync();

        var screenshot =
            await page.ScreenshotAsync(
                new PageScreenshotOptions
                {
                    Type =
                        ScreenshotType.Png,
                    FullPage = true
                });

        Assert.Equal(
            "Artimation Runtime Test",
            title);

        Assert.Equal(
            "Artimation Web Runner",
            heading.Trim());

        Assert.True(
            screenshot.Length > 8);

        Assert.Equal(
            0x89,
            screenshot[0]);

        Assert.Equal(
            (byte)'P',
            screenshot[1]);

        Assert.Equal(
            (byte)'N',
            screenshot[2]);

        Assert.Equal(
            (byte)'G',
            screenshot[3]);
    }
}