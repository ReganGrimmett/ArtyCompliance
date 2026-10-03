using Arty.Application.Artimation.Web;

namespace Arty.Api.Tests.Artimation;

public sealed class WebRunnerInteractionRulesTests
{
    [Theory]
    [InlineData(WebRunnerStepKind.ScrollIntoView, null, null)]
    [InlineData(WebRunnerStepKind.Clear, null, null)]
    [InlineData(WebRunnerStepKind.Keyboard, "Enter", null)]
    [InlineData(WebRunnerStepKind.Hover, null, null)]
    [InlineData(WebRunnerStepKind.DoubleClick, null, null)]
    [InlineData(WebRunnerStepKind.WaitForSelector, null, "hidden")]
    [InlineData(WebRunnerStepKind.WaitForLoadState, null, "load")]
    public void Governed_step_validates_with_existing_request_authority(WebRunnerStepKind kind, string? value, string? state)
    {
        WebRunnerRules.Validate(Request(new("step", kind, Selector: "#field", Value: value, WaitState: state)));
    }

    [Theory]
    [InlineData("missing-selector")]
    [InlineData("oversized-selector")]
    [InlineData("unknown-key")]
    [InlineData("selector-state")]
    [InlineData("load-state")]
    [InlineData("unexpected-state")]
    [InlineData("zero-timeout")]
    [InlineData("unbounded-timeout")]
    public void Invalid_interaction_rejects_before_browser_start(string invalid)
    {
        var step = new WebRunnerStep("step", WebRunnerStepKind.Clear, Selector: "#field");
        step = invalid switch
        {
            "missing-selector" => step with { Selector = null },
            "oversized-selector" => step with { Selector = new string('x', 2001) },
            "unknown-key" => step with { Kind = WebRunnerStepKind.Keyboard, Value = "F12" },
            "selector-state" => step with { Kind = WebRunnerStepKind.WaitForSelector, WaitState = "load" },
            "load-state" => step with { Kind = WebRunnerStepKind.WaitForLoadState, WaitState = "visible" },
            "unexpected-state" => step with { WaitState = "hidden" },
            "zero-timeout" => step with { TimeoutMilliseconds = 0 },
            _ => step with { TimeoutMilliseconds = 120001 }
        };
        Assert.Throws<WebRunnerValidationException>(() => WebRunnerRules.Validate(Request(step)));
    }
    private static WebRunnerExecutionRequest Request(WebRunnerStep step) => new(
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(),
        "https://portal.example.com", ["portal.example.com"], [step]);
}
