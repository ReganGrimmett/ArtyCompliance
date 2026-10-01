using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsDevicesInteractiveMetricFilterContractTests
{
    [Fact]
    public void
        Managed_devices_metric_uses_canonical_Intune_observation()
    {
        var service =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsDevicesReadService.cs");

        Assert.Contains(
            "bool ManagedOnly = false",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "filter.ManagedOnly",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "ObservedByDevice",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsSourceKeys",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Intune",
            service,
            StringComparison.Ordinal);

        var endpoint =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsInventoryReadEndpoints.cs");

        Assert.Contains(
            "bool? managedOnly",
            endpoint,
            StringComparison.Ordinal);

        Assert.Contains(
            "managedOnly ?? false",
            endpoint,
            StringComparison.Ordinal);
    }

    private static string ReadRepoFile(
        params string[] parts)
    {
        DirectoryInfo? current =
            new(
                AppContext.BaseDirectory);

        while (current is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        current.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        current.FullName,
                        "tests")))
            {
                return File.ReadAllText(
                    Path.Combine(
                        new[]
                        {
                            current.FullName
                        }
                        .Concat(parts)
                        .ToArray()));
            }

            current =
                current.Parent;
        }

        throw new DirectoryNotFoundException(
            "Arty repository root could not be located.");
    }
}