using Arty.Api.Data.Tenant.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsRemainingInventorySummaryProjectionTests
{
    [Fact]
    public void
        Devices_summary_exposes_managed_devices_as_first_class_projection()
    {
        var summary =
            new ComplianceOperationsDevicesSummary(
                TotalDevices: 20,
                ManagedDevices: 14,
                CuiDevices: 7,
                MissingDefenderDevices: 3,
                MissingIntuneDevices: 2,
                InactiveDevices: 4,
                PendingReviewDevices: 5);

        Assert.Equal(
            14,
            summary.ManagedDevices);

        Assert.Equal(
            20,
            summary.TotalDevices);
    }

    [Fact]
    public void
        Software_summary_exposes_distinct_publisher_count_as_first_class_projection()
    {
        var summary =
            new ComplianceOperationsSoftwareSummary(
                TotalProducts: 30,
                ReviewRequiredProducts: 4,
                AuthorizedProducts: 20,
                UnauthorizedProducts: 3,
                ExceptionProducts: 3,
                TotalVersions: 51,
                TotalInstallations: 120,
                PublisherCount: 12,
                PendingReviewProducts: 5);

        Assert.Equal(
            12,
            summary.PublisherCount);

        Assert.Equal(
            120,
            summary.TotalInstallations);
    }
}