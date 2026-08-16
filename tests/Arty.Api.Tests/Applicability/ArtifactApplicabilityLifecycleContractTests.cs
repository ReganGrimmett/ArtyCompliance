using System.Text.RegularExpressions;
using Xunit;

namespace Arty.Api.Tests.Applicability;

public sealed class ArtifactApplicabilityLifecycleContractTests
{
    [Fact]
    public void TenantProvisioningAndMigration_SynchronizeBuiltInInScopeTechnologies()
    {
        var repositoryRoot =
            FindRepositoryRoot();

        var provisioningSource =
            File.ReadAllText(
                Path.Combine(
                    repositoryRoot,
                    "apps",
                    "arty-api",
                    "Services",
                    "PostgresTenantDatabaseProvisioningOperations.cs"));

        var migrationSource =
            File.ReadAllText(
                Path.Combine(
                    repositoryRoot,
                    "apps",
                    "arty-api",
                    "Services",
                    "PostgresTenantDatabaseMigrationOperations.cs"));

        Assert.Contains(
            "BuiltInInScopeTechnologySynchronizer",
            provisioningSource);

        Assert.Contains(
            "BuiltInInScopeTechnologySynchronizer",
            migrationSource);

        Assert.Single(
            Regex.Matches(
                provisioningSource,
                @"BuiltInInScopeTechnologySynchronizer"));

        Assert.Single(
            Regex.Matches(
                migrationSource,
                @"BuiltInInScopeTechnologySynchronizer"));
    }

    [Fact]
    public void TechnologyCatalogRead_DoesNotSynchronizeBuiltInTechnologies()
    {
        var repositoryRoot =
            FindRepositoryRoot();

        var querySource =
            File.ReadAllText(
                Path.Combine(
                    repositoryRoot,
                    "apps",
                    "arty-api",
                    "Data",
                    "Tenant",
                    "Artifacts",
                    "ArtifactApplicabilityTenantService.Queries.cs"));

        var listStart =
            querySource.IndexOf(
                "ListTechnologiesAsync(",
                StringComparison.Ordinal);

        Assert.True(
            listStart >= 0,
            "ListTechnologiesAsync was not found.");

        var listEnd =
            querySource.IndexOf(
                "ListServiceAgreementsAsync(",
                listStart,
                StringComparison.Ordinal);

        Assert.True(
            listEnd > listStart,
            "ListServiceAgreementsAsync was not found after ListTechnologiesAsync.");

        var listMethod =
            querySource.Substring(
                listStart,
                listEnd - listStart);

        Assert.DoesNotContain(
            "EnsureBuiltInTechnologiesAsync(",
            listMethod);
    }

    [Fact]
    public void ApplicabilityMutations_RetainBuiltInTechnologySynchronizationSafeguard()
    {
        var repositoryRoot =
            FindRepositoryRoot();

        var serviceSource =
            File.ReadAllText(
                Path.Combine(
                    repositoryRoot,
                    "apps",
                    "arty-api",
                    "Data",
                    "Tenant",
                    "Artifacts",
                    "ArtifactApplicabilityTenantService.cs"));

        var calls =
            Regex.Matches(
                serviceSource,
                @"await\s+EnsureBuiltInTechnologiesAsync\s*\(");

        Assert.True(
            calls.Count >= 2,
            $"Expected at least two write-side built-in technology synchronization safeguards; found {calls.Count}.");
    }

    private static string FindRepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var apiDirectory =
                Path.Combine(
                    directory.FullName,
                    "apps",
                    "arty-api");

            var testsDirectory =
                Path.Combine(
                    directory.FullName,
                    "tests",
                    "Arty.Api.Tests");

            if (
                Directory.Exists(apiDirectory) &&
                Directory.Exists(testsDirectory))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "ArtyCompliance repository root could not be located.");
    }
}