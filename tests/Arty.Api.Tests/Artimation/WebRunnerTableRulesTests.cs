using Arty.Application.Artimation.Web;

namespace Arty.Api.Tests.Artimation;

public sealed class WebRunnerTableRulesTests
{
    [Theory]
    [InlineData(0, 2, 60000)]
    [InlineData(1001, 2, 60000)]
    [InlineData(2, 0, 60000)]
    [InlineData(2, 51, 60000)]
    [InlineData(2, 2, 255)]
    [InlineData(2, 2, 60001)]
    public void Invalid_limits_reject_before_browser_start(int rows, int columns, int bytes)
    {
        var step = new WebRunnerStep("table", WebRunnerStepKind.ExtractTable, Selector: "table", OutputKey: "result",
            MaximumRows: rows, MaximumColumns: columns, MaximumOutputBytes: bytes);
        var request = new WebRunnerExecutionRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null,
            Guid.NewGuid(), Guid.NewGuid(), "https://portal.example.com", ["portal.example.com"], [step]);
        Assert.Throws<WebRunnerValidationException>(() => WebRunnerRules.Validate(request));
    }

    [Theory]
    [InlineData("""{"columns":[],"rows":[]}""")]
    [InlineData("""{"columns":[1],"rows":[]}""")]
    [InlineData("""{"columns":["A"],"rows":[[1]]}""")]
    [InlineData("""{"columns":["A"],"rows":[["one","two"]]}""")]
    [InlineData("""{"columns":["A"],"rows":{}}""")]
    [InlineData("""{"rows":[]}""")]
    [InlineData("""{"columns":["A"],"rows":[],"extra":"untrusted"}""")]
    [InlineData("""{"columns":["A"],"columns":["B"]}""")]
    public void Captured_shape_is_independently_revalidated(string json)
    {
        var step = new WebRunnerStep("table", WebRunnerStepKind.ExtractTable, Selector: "table");
        Assert.Throws<WebRunnerOutputValidationException>(() => WebRunnerTableRules.ValidateCapturedJson(json, step));
    }
}
