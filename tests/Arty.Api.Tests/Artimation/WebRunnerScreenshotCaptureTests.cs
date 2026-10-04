using System.Security.Cryptography;
using System.Text.Json;
using Arty.Application.Artimation.Workflow;
using Arty.Artimation.WebRunner;
using Microsoft.Playwright;

namespace Arty.Api.Tests.Artimation;

public sealed class WebRunnerScreenshotCaptureTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Native_screenshot_returns_actual_private_png_bytes_and_integrity_metadata(bool fullPage)
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
        await using var context = await browser.NewContextAsync(new() { ViewportSize = new() { Width = 640, Height = 480 } });
        var page = await context.NewPageAsync();
        await page.SetContentAsync("<html><body style='height:1200px;background:#eef'><h1>Evidence capture</h1></body></html>");
        await using var session = new PlaywrightWorkflowSession(page);
        var request = new ArtimationNativeActionRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(), "browser.screenshot", 1,
            JsonSerializer.Serialize(new { fullPage, fileName = "caller-name.exe" }), 10, DateTime.UtcNow.AddSeconds(15), ["portal.example.test"], [], []);
        var result = await session.ExecuteAsync(request);
        Assert.True(result.Succeeded, result.FailureMessage);
        var capture = Assert.Single(result.CapturedOutputs!);
        Assert.Equal("file", capture.OutputKey); Assert.Null(result.DownloadCapture);
        Assert.Equal(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, capture.Content.Take(8));
        Assert.Equal(Convert.ToHexString(SHA256.HashData(capture.Content)).ToLowerInvariant(), capture.Sha256Hex);
        var height = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(capture.Content.AsSpan(20, 4));
        Assert.True(fullPage ? height >= 1200 : height == 480);
        using var output = JsonDocument.Parse(result.OutputsJson);
        var file = output.RootElement.GetProperty("file");
        Assert.Equal(capture.Content.Length, file.GetProperty("bytes").GetInt32());
        Assert.Equal(capture.Sha256Hex, file.GetProperty("sha256").GetString());
        Assert.DoesNotContain("caller-name", result.OutputsJson);
        Assert.DoesNotContain(Convert.ToBase64String(capture.Content), JsonSerializer.Serialize(result));
    }
}