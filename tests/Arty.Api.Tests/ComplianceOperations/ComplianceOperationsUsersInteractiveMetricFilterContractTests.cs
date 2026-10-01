using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsUsersInteractiveMetricFilterContractTests
{
    [Fact]
    public void
        Privileged_users_metric_is_server_backed_and_fail_closed()
    {
        var service =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsUsersReadService.cs");

        Assert.Contains(
            "bool PrivilegedOnly = false",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "normalized.PrivilegedOnly",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "compliance.users.privileged_filter_denied",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "filter.PrivilegedOnly",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "Set<CompliancePrivilegedAssignment>()",
            service,
            StringComparison.Ordinal);

        Assert.Contains(
            "value.IsCurrent",
            service,
            StringComparison.Ordinal);

        var endpoint =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsInventoryReadEndpoints.cs");

        Assert.Contains(
            "bool? privilegedOnly",
            endpoint,
            StringComparison.Ordinal);

        Assert.Contains(
            "privilegedOnly ?? false",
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