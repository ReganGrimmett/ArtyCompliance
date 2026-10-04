using System.Text.Json;
using Arty.Application.Artimation.Web;
using Arty.Application.Artimation.Workflow;
using Arty.Artimation.WebRunner;
using Microsoft.Playwright;

namespace Arty.Api.Tests.Artimation;

public sealed class WebRunnerTableRuntimeTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Both_runner_paths_capture_unicode_rows_without_losing_data(bool legacy, bool headers)
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
        await using var context = await browser.NewContextAsync(new() { AcceptDownloads = false,
            ServiceWorkers = ServiceWorkerPolicy.Block });
        var page = await context.NewPageAsync();
        var head = headers ? "<thead><tr><th>Name</th><th>Value</th></tr></thead>" : "<thead></thead>";
        await page.SetContentAsync("<table id='table'>" + head +
            "<tbody><tr><td>Zoë — 東京 😀</td><td>quoted &quot;value&quot;</td></tr>" +
            "<tr><td>Second</td><td>Line<br>Two</td></tr></tbody></table>");
        var json = await Capture(page, legacy, new("table", WebRunnerStepKind.ExtractTable,
            Selector: "#table", OutputKey: "result", MaximumRows: 2, MaximumColumns: 2));
        using var table = JsonDocument.Parse(json);
        Assert.Equal(headers ? new[] { "Name", "Value" } : new[] { "Column1", "Column2" },
            table.RootElement.GetProperty("columns").EnumerateArray().Select(x => x.GetString()));
        var rows = table.RootElement.GetProperty("rows");
        Assert.Equal(2, rows.GetArrayLength());
        Assert.Equal("Zoë — 東京 😀", rows[0][0].GetString());
        Assert.Equal("quoted \"value\"", rows[0][1].GetString());
        Assert.Equal("Line\nTwo", rows[1][1].GetString());
    }

    [Theory]
    [InlineData(false, "rows")]
    [InlineData(false, "columns")]
    [InlineData(false, "bytes")]
    [InlineData(false, "cell")]
    [InlineData(false, "ragged")]
    [InlineData(false, "span")]
    [InlineData(false, "not-table")]
    [InlineData(true, "rows")]
    [InlineData(true, "columns")]
    [InlineData(true, "bytes")]
    [InlineData(true, "cell")]
    [InlineData(true, "ragged")]
    [InlineData(true, "span")]
    [InlineData(true, "not-table")]
    public async Task Invalid_or_oversized_table_rejects_entire_capture(bool legacy, string invalid)
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
        await using var context = await browser.NewContextAsync(new() { AcceptDownloads = false });
        var page = await context.NewPageAsync();
        var longValue = new string('Z', invalid == "cell" ? 8193 : 400);
        var html = invalid switch
        {
            "not-table" => "<div id='table'>Not a table</div>",
            "ragged" => "<table id='table'><tr><td>A</td><td>B</td></tr><tr><td>C</td></tr></table>",
            "span" => "<table id='table'><tr><td colspan='2'>Merged</td></tr></table>",
            "cell" or "bytes" => "<table id='table'><tr><td>" + longValue + "</td></tr></table>",
            _ => "<table id='table'><tr><td>A</td><td>B</td></tr><tr><td>C</td><td>D</td></tr></table>"
        };
        await page.SetContentAsync(html);
        var step = new WebRunnerStep("table", WebRunnerStepKind.ExtractTable, Selector: "#table", OutputKey: "result",
            MaximumRows: invalid == "rows" ? 1 : 1000, MaximumColumns: invalid == "columns" ? 1 : 50,
            MaximumOutputBytes: invalid == "bytes" ? 256 : 60000);
        if (legacy)
        {
            var outputs = new Dictionary<string, string>();
            var error = await Assert.ThrowsAsync<WebRunnerOutputValidationException>(() =>
                PlaywrightWebRunner.ExecuteStepAsync(page, step, outputs, new List<WebRunnerCapturedFile>(), CancellationToken.None));
            Assert.Empty(outputs);
            Assert.DoesNotContain(longValue, error.Message);
        }
        else
        {
            await using var session = new PlaywrightWorkflowSession(page);
            var result = await session.ExecuteAsync(Request(step));
            Assert.False(result.Succeeded);
            Assert.Equal(WebRunnerFailureCodes.OutputValidationFailed, result.FailureCode);
            Assert.Equal("{}", result.OutputsJson);
            Assert.DoesNotContain(longValue, result.FailureMessage);
        }
    }

    private static async Task<string> Capture(IPage page, bool legacy, WebRunnerStep step)
    {
        if (legacy)
        {
            var outputs = new Dictionary<string, string>();
            await PlaywrightWebRunner.ExecuteStepAsync(page, step, outputs,
                new List<WebRunnerCapturedFile>(), CancellationToken.None);
            return Assert.Single(outputs).Value;
        }
        await using var session = new PlaywrightWorkflowSession(page);
        var result = await session.ExecuteAsync(Request(step));
        Assert.True(result.Succeeded, result.FailureMessage);
        using var output = JsonDocument.Parse(result.OutputsJson);
        var json = output.RootElement.GetProperty("table").GetRawText();
        var capture = Assert.Single(result.CapturedOutputs!);
        Assert.Equal("table", capture.OutputKey);
        Assert.Equal(System.Text.Encoding.UTF8.GetBytes(json), capture.Content);
        Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(capture.Content)).ToLowerInvariant(), capture.Sha256Hex);
        return json;
    }
    private static ArtimationNativeActionRequest Request(WebRunnerStep step) => new(
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        Guid.NewGuid(), Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(),
        "browser.extract-table", 1, JsonSerializer.Serialize(new
        {
            selector = step.Selector, outputKey = step.OutputKey,
            maxRows = step.MaximumRows, maxColumns = step.MaximumColumns,
            maxBytes = step.MaximumOutputBytes ?? WebRunnerTableRules.MaximumOutputBytes
        }), 10, DateTime.UtcNow.AddSeconds(15), ["portal.example.com"], [], []);
}
