namespace Arty.Api.Tests.Tenants;

public sealed class
    CanonicalOrganizationDataMigrationContractTests
{
    [Fact]
    public void
        Migration_service_uses_canonical_organization_authority()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "CanonicalOrganizationDataMigrationService.cs");

        Assert.Contains(
            "OrganizationAuthorityStates",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CreateForTrustedMaintenanceAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "tenantDb.Database",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            ".MigrateAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "OrganizationAuthorityStatuses.Stable",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            ".TenantDatabases",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Migration_service_preserves_post_schema_synchronization()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "CanonicalOrganizationDataMigrationService.cs");

        Assert.Contains(
            "BuiltInCmmcFrameworkSynchronizer",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "BuiltInCmmcFrameworkSynchronizationVerifier",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "BuiltInInScopeTechnologySynchronizer",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CanonicalArtifactMigrationSynchronizer",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void
        Migrate_tenants_startup_command_uses_canonical_service()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Program.cs");

        var commandStart =
            source.IndexOf(
                "\"--migrate-tenants\"",
                StringComparison.Ordinal);

        Assert.True(
            commandStart >= 0);

        var commandEnd =
            source.IndexOf(
                "return;",
                commandStart,
                StringComparison.Ordinal);

        Assert.True(
            commandEnd > commandStart);

        var command =
            source.Substring(
                commandStart,
                commandEnd -
                    commandStart);

        Assert.Contains(
            "CanonicalOrganizationDataMigrationService",
            command,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "TenantMigrationService",
            command,
            StringComparison.Ordinal);
    }

    private static string
        ReadRepoFile(
            params string[] segments)
    {
        var root =
            FindRepositoryRoot();

        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    root
                }
                .Concat(
                    segments)
                .ToArray()));
    }

    private static string
        FindRepositoryRoot()
    {
        var current =
            new DirectoryInfo(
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
                return current.FullName;
            }

            current =
                current.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}