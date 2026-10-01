using Xunit;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsGroupsInteractiveMetricFilterContractTests
{
    [Fact]
    public void
        Groups_metric_cards_use_existing_server_backed_filters()
    {
        var service =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsGroupsReadService.cs");

        foreach (
            var marker in
            new[]
            {
                "string? MembershipTypes = null",
                "bool RoleAssignableOnly = false",
                "bool SecurityEnabledOnly = false",
                "bool PrivilegedOnly = false",
                "bool PendingReviewOnly = false",
                "normalized.RoleAssignableOnly",
                "normalized.SecurityEnabledOnly",
                "normalized.PrivilegedOnly",
                "MembershipType.ToLower()"
            })
        {
            Assert.Contains(
                marker,
                service,
                StringComparison.Ordinal);
        }

        var endpoint =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Endpoints",
                "ComplianceOperationsInventoryReadEndpoints.cs");

        foreach (
            var marker in
            new[]
            {
                "string? membershipTypes",
                "bool? roleAssignableOnly",
                "bool? securityEnabledOnly",
                "bool? privilegedOnly",
                "bool? pendingReviewOnly"
            })
        {
            Assert.Contains(
                marker,
                endpoint,
                StringComparison.Ordinal);
        }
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