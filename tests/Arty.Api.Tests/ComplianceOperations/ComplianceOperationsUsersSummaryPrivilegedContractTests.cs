using Arty.Api.Data.Tenant.ComplianceOperations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsUsersSummaryPrivilegedContractTests
{
    [Fact]
    public void
        Users_summary_exposes_nullable_permission_bounded_privileged_user_total()
    {
        var property =
            typeof(ComplianceOperationsUsersSummary)
                .GetProperty(
                    nameof(
                        ComplianceOperationsUsersSummary
                            .PrivilegedUsers));

        Assert.NotNull(
            property);

        Assert.Equal(
            typeof(int?),
            property.PropertyType);
    }

    [Fact]
    public void
        Users_summary_projection_uses_distinct_current_privileged_assignments()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsUsersReadService.cs");

        Assert.Contains(
            "bool canViewPrivilegedAccess",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "value.IsCurrent",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Distinct()",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "visibleUserIds.Contains(",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Users_summary_preserves_privileged_access_permission_redaction()
    {
        var source =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsUsersReadService.cs");

        var permissionIndex =
            source.IndexOf(
                "if (canViewPrivilegedAccess)",
                StringComparison.Ordinal);

        var projectionIndex =
            source.IndexOf(
                "privilegedUsers =",
                permissionIndex,
                StringComparison.Ordinal);

        Assert.True(
            permissionIndex >=
                0);

        Assert.True(
            projectionIndex >
                permissionIndex);

        Assert.Contains(
            "int? privilegedUsers =",
            source,
            StringComparison.Ordinal);
    }

    private static string
        ReadRepositoryFile(
            params string[] path)
    {
        var current =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (
            current is not
                null)
        {
            var solution =
                Path.Combine(
                    current.FullName,
                    "ArtyCompliance.sln");

            if (
                File.Exists(
                    solution))
            {
                return File.ReadAllText(
                    Path.Combine(
                        new[]
                        {
                            current.FullName
                        }
                        .Concat(
                            path)
                        .ToArray()));
            }

            current =
                current.Parent;
        }

        throw new InvalidOperationException(
            "ArtyCompliance repository root could not be located.");
    }
}