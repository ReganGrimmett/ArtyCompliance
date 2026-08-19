using Arty.Application.Artimation.Web;

namespace Arty.Api.Tests.Artimation;

public sealed class WebRunnerRulesTests
{
    [Fact]
    public void Validate_accepts_bound_secure_execution()
    {
        var request =
            CreateRequest();

        WebRunnerRules.Validate(request);
    }

    [Fact]
    public void Validate_rejects_http_start_url()
    {
        var request =
            CreateRequest() with
            {
                StartUrl =
                    "http://portal.example.com"
            };

        Assert.Throws<
            WebRunnerValidationException>(
                () =>
                    WebRunnerRules.Validate(
                        request));
    }

    [Fact]
    public void Validate_rejects_start_host_outside_allowlist()
    {
        var request =
            CreateRequest() with
            {
                StartUrl =
                    "https://evil.example.net"
            };

        Assert.Throws<
            WebRunnerValidationException>(
                () =>
                    WebRunnerRules.Validate(
                        request));
    }

    [Fact]
    public void Allowed_hosts_reject_wildcards()
    {
        Assert.Throws<
            WebRunnerValidationException>(
                () =>
                    WebRunnerRules
                        .NormalizeAllowedHosts(
                            new[]
                            {
                                "*.example.com"
                            }));
    }

    [Fact]
    public void Validate_rejects_duplicate_output_keys()
    {
        var request =
            CreateRequest() with
            {
                Steps =
                    new[]
                    {
                        new WebRunnerStep(
                            "extract-1",
                            WebRunnerStepKind
                                .ExtractText,
                            Selector: "#one",
                            OutputKey: "result"),
                        new WebRunnerStep(
                            "extract-2",
                            WebRunnerStepKind
                                .ExtractText,
                            Selector: "#two",
                            OutputKey: "result")
                    }
            };

        Assert.Throws<
            WebRunnerValidationException>(
                () =>
                    WebRunnerRules.Validate(
                        request));
    }

    [Fact]
    public void Validate_rejects_screenshot_path_escape()
    {
        var request =
            CreateRequest() with
            {
                Steps =
                    new[]
                    {
                        new WebRunnerStep(
                            "screenshot",
                            WebRunnerStepKind
                                .Screenshot,
                            FileName:
                                "..\\secret.png")
                    }
            };

        Assert.Throws<
            WebRunnerValidationException>(
                () =>
                    WebRunnerRules.Validate(
                        request));
    }

    private static WebRunnerExecutionRequest
        CreateRequest()
    {
        return new WebRunnerExecutionRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "https://portal.example.com",
            new[]
            {
                "portal.example.com"
            },
            new[]
            {
                new WebRunnerStep(
                    "capture",
                    WebRunnerStepKind.Screenshot,
                    FileName:
                        "capture.png")
            });
    }
}