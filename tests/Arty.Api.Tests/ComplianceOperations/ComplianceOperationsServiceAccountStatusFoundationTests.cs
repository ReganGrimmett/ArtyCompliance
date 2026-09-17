using Arty.Application.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsServiceAccountStatusFoundationTests
{
    [Theory]
    [InlineData(
        1,
        2,
        ComplianceOperationsServiceAccountDetectionStatuses.Possible)]
    [InlineData(
        2,
        2,
        ComplianceOperationsServiceAccountDetectionStatuses.Likely)]
    [InlineData(
        3,
        2,
        ComplianceOperationsServiceAccountDetectionStatuses.Likely)]
    public void Automatic_detection_resolves_possible_then_likely(
        int signalCount,
        int threshold,
        string expected)
    {
        Assert.Equal(
            expected,
            ComplianceOperationsServiceAccountDetectionRules
                .ResolveAutomaticStatus(
                    signalCount,
                    threshold));
    }

    [Fact]
    public void Canonical_status_catalog_matches_product_contract()
    {
        Assert.Equal(
            new[]
            {
                "Possible",
                "Likely",
                "Confirmed",
                "NotServiceAccount"
            },
            ComplianceOperationsServiceAccountDetectionStatuses
                .CanonicalValues);
    }

    [Fact]
    public void Possible_and_likely_are_the_only_automatic_states()
    {
        Assert.True(
            ComplianceOperationsServiceAccountDetectionStatuses
                .IsAutomatic("Possible"));

        Assert.True(
            ComplianceOperationsServiceAccountDetectionStatuses
                .IsAutomatic("Likely"));

        Assert.False(
            ComplianceOperationsServiceAccountDetectionStatuses
                .IsAutomatic("Confirmed"));

        Assert.False(
            ComplianceOperationsServiceAccountDetectionStatuses
                .IsAutomatic("NotServiceAccount"));
    }

    [Theory]
    [InlineData("Candidate", "Likely")]
    [InlineData("Excluded", "NotServiceAccount")]
    [InlineData("Possible", "Possible")]
    [InlineData("Likely", "Likely")]
    [InlineData("Confirmed", "Confirmed")]
    public void Legacy_statuses_normalize_to_canonical_values(
        string source,
        string expected)
    {
        Assert.Equal(
            expected,
            ComplianceOperationsServiceAccountDetectionStatuses
                .Normalize(
                    source));
    }

    [Fact]
    public void Confirmed_subtype_catalog_is_complete()
    {
        Assert.Equal(
            new[]
            {
                "BreakGlass",
                "Automation",
                "Application",
                "Integration",
                "SharedTechnical",
                "Other"
            },
            ComplianceOperationsServiceAccountSubtypes
                .Values);
    }

    [Theory]
    [InlineData("BreakGlass")]
    [InlineData("Automation")]
    [InlineData("Application")]
    [InlineData("Integration")]
    [InlineData("SharedTechnical")]
    [InlineData("Other")]
    public void Canonical_confirmed_subtypes_are_supported(
        string subtype)
    {
        Assert.True(
            ComplianceOperationsServiceAccountSubtypes
                .IsSupported(
                    subtype));
    }

    [Fact]
    public void Invalid_confirmed_subtype_is_rejected()
    {
        Assert.False(
            ComplianceOperationsServiceAccountSubtypes
                .IsSupported(
                    "Generic"));
    }

    [Fact]
    public void Automatic_detection_requires_at_least_one_signal()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () =>
                ComplianceOperationsServiceAccountDetectionRules
                    .ResolveAutomaticStatus(
                        0,
                        2));
    }

    [Fact]
    public void Automatic_detection_requires_positive_threshold()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () =>
                ComplianceOperationsServiceAccountDetectionRules
                    .ResolveAutomaticStatus(
                        1,
                        0));
    }
}