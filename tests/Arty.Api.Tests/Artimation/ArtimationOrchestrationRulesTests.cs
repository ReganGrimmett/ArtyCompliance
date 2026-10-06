using Arty.Application.Artimation;
using Arty.Application.Artimation.Orchestration;
using Arty.Application.Security;
using Arty.Application.Technologies;
using Arty.Domain.Security;

namespace Arty.Api.Tests.Artimation;

public sealed class ArtimationOrchestrationRulesTests
{
    [Fact]
    public void Valid_job_policy_normalizes()
    {
        var policy =
            ArtimationOrchestrationRules
                .NormalizePolicy(
                    ArtimationRunnerTypes.Web,
                    3,
                    30,
                    120);

        Assert.Equal(3, policy.MaxAttempts);
        Assert.Equal(
            30,
            policy.RetryBaseDelaySeconds);
        Assert.Equal(
            120,
            policy.TimeoutSeconds);
    }

    [Fact]
    public void Default_timeout_allows_interactive_Web_collection_but_keeps_Windows_work_bounded()
    {
        Assert.Equal(600, ArtimationOrchestrationRules.NormalizePolicy(
            ArtimationRunnerTypes.Web, null, null, null).TimeoutSeconds);
        Assert.Equal(120, ArtimationOrchestrationRules.NormalizePolicy(
            ArtimationRunnerTypes.Windows, null, null, null).TimeoutSeconds);
    }

    [Fact]
    public void Invalid_idempotency_key_is_denied()
    {
        Assert.Throws<ArgumentException>(
            () =>
                ArtimationOrchestrationRules
                    .NormalizeIdempotencyKey(
                        "bad key"));
    }

    [Fact]
    public void Excessive_timeout_is_denied()
    {
        Assert.Throws<
            ArgumentOutOfRangeException>(
                () =>
                    ArtimationOrchestrationRules
                        .NormalizePolicy(
                            ArtimationRunnerTypes.Web,
                            3,
                            30,
                            601));
    }

    [Fact]
    public void Retry_delay_uses_bounded_exponential_backoff()
    {
        Assert.Equal(
            TimeSpan.FromSeconds(30),
            ArtimationOrchestrationRules
                .CalculateRetryDelay(
                    30,
                    1));

        Assert.Equal(
            TimeSpan.FromSeconds(60),
            ArtimationOrchestrationRules
                .CalculateRetryDelay(
                    30,
                    2));

        Assert.True(
            ArtimationOrchestrationRules
                .CalculateRetryDelay(
                    300,
                    10) <=
            TimeSpan.FromHours(1));
    }

    [Fact]
    public void Failure_message_redacts_common_secret_shapes()
    {
        var result =
            ArtimationOrchestrationRules
                .SanitizeFailureMessage(
                    "Bearer abc.def password=secret client_secret=abc");

        Assert.DoesNotContain(
            "abc.def",
            result);

        Assert.DoesNotContain(
            "password=secret",
            result);

        Assert.DoesNotContain(
            "client_secret=abc",
            result);
    }

    [Fact]
    public void External_grant_ceiling_excludes_all_artimation_permissions()
    {
        var effective =
            AccessPermissionPolicy.Apply(
                AccessPath.ExternalGrant,
                AccessDesignation.Consultant,
                new[]
                {
                    ArtyPermissions.Artimation.View,
                    ArtyPermissions.Artimation.Execute,
                    ArtyPermissions.Artimation.Manage,
                    ArtyPermissions.Artimation.Cancel
                });

        Assert.Empty(effective);
    }
}
