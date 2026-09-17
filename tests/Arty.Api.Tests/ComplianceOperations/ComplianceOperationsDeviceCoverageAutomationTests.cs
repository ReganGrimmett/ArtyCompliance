using System.Text.Json;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Application.ComplianceOperations;
using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsDeviceCoverageAutomationTests
{
    [Fact]
    public void Default_coverage_requires_intune_and_defender()
    {
        var element =
            ComplianceOperationsSettingsDefaults
                .GetConfiguration(
                    ComplianceOperationsSettingsSectionKeys
                        .DeviceCoverageRules);

        var configuration =
            element.Deserialize<
                ComplianceDeviceCoverageRulesConfiguration>(
                    ComplianceOperationsSettingsDefaults
                        .JsonOptions);

        Assert.NotNull(
            configuration);

        Assert.Equal(
            new[]
            {
                ComplianceOperationsSourceKeys.Intune,
                ComplianceOperationsSourceKeys.Defender
            },
            configuration!.RequiredSourceKeys);
    }

    [Fact]
    public void Missing_required_source_is_reported()
    {
        var evaluation =
            ComplianceOperationsDeviceCoverageRules
                .Evaluate(
                    [
                        ComplianceOperationsSourceKeys.Intune,
                        ComplianceOperationsSourceKeys.Defender
                    ],
                    [
                        ComplianceOperationsSourceKeys.Intune
                    ]);

        Assert.True(
            evaluation.HasMissingRequiredCoverage);

        Assert.Equal(
            new[]
            {
                ComplianceOperationsSourceKeys.Defender
            },
            evaluation.MissingRequiredSourceKeys);

        var defender =
            Assert.Single(
                evaluation.SourceStates,
                value =>
                    value.SourceKey ==
                    ComplianceOperationsSourceKeys.Defender);

        Assert.True(
            defender.Expected);

        Assert.False(
            defender.Observed);

        Assert.Equal(
            ComplianceOperationsDeviceCoverageStatuses.Missing,
            defender.Status);
    }

    [Fact]
    public void Observed_nonrequired_source_is_not_expected_not_missing()
    {
        var evaluation =
            ComplianceOperationsDeviceCoverageRules
                .Evaluate(
                    [
                        ComplianceOperationsSourceKeys.Intune
                    ],
                    [
                        ComplianceOperationsSourceKeys.Intune,
                        ComplianceOperationsSourceKeys.SharePoint
                    ]);

        Assert.False(
            evaluation.HasMissingRequiredCoverage);

        Assert.Equal(
            new[]
            {
                ComplianceOperationsSourceKeys.SharePoint
            },
            evaluation.NotExpectedObservedSourceKeys);

        var sharePoint =
            Assert.Single(
                evaluation.SourceStates,
                value =>
                    value.SourceKey ==
                    ComplianceOperationsSourceKeys.SharePoint);

        Assert.False(
            sharePoint.Expected);

        Assert.True(
            sharePoint.Observed);

        Assert.Equal(
            ComplianceOperationsDeviceCoverageStatuses.NotExpected,
            sharePoint.Status);
    }

    [Fact]
    public void Device_not_expected_for_coverage_never_reports_missing()
    {
        var evaluation =
            ComplianceOperationsDeviceCoverageRules
                .Evaluate(
                    [
                        ComplianceOperationsSourceKeys.Intune,
                        ComplianceOperationsSourceKeys.Defender
                    ],
                    [],
                    isExpected: false);

        Assert.False(
            evaluation.HasMissingRequiredCoverage);

        Assert.Empty(
            evaluation.MissingRequiredSourceKeys);

        Assert.All(
            evaluation.SourceStates,
            value =>
            {
                Assert.False(
                    value.Expected);

                Assert.Equal(
                    ComplianceOperationsDeviceCoverageStatuses
                        .NotExpected,
                    value.Status);
            });
    }

    [Fact]
    public void Coverage_evidence_fingerprint_is_order_independent()
    {
        var first =
            ComplianceOperationsDeviceCoverageRules
                .Evaluate(
                    [
                        ComplianceOperationsSourceKeys.Intune,
                        ComplianceOperationsSourceKeys.Defender
                    ],
                    [
                        ComplianceOperationsSourceKeys.Intune,
                        ComplianceOperationsSourceKeys.SharePoint
                    ]);

        var second =
            ComplianceOperationsDeviceCoverageRules
                .Evaluate(
                    [
                        ComplianceOperationsSourceKeys.Defender,
                        ComplianceOperationsSourceKeys.Intune,
                        ComplianceOperationsSourceKeys.Intune
                    ],
                    [
                        ComplianceOperationsSourceKeys.SharePoint,
                        ComplianceOperationsSourceKeys.Intune
                    ]);

        Assert.Equal(
            first.EvidenceFingerprint,
            second.EvidenceFingerprint);
    }

    [Fact]
    public void Coverage_condition_key_is_stable_per_device()
    {
        var deviceId =
            Guid.Parse(
                "5e2c9cde-d0e8-4bc3-bb09-61d5c3558506");

        var first =
            ComplianceOperationsDeviceCoverageRules
                .BuildConditionKey(
                    deviceId);

        var second =
            ComplianceOperationsDeviceCoverageRules
                .BuildConditionKey(
                    deviceId);

        Assert.Equal(
            first,
            second);

        Assert.Equal(
            "device.missing-required-coverage:" +
            deviceId.ToString("N"),
            first);
    }
}