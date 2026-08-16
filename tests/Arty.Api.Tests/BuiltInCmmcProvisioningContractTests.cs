namespace Arty.Api.Tests.Frameworks;

public sealed class BuiltInCmmcProvisioningContractTests
{
    [Fact]
    public void TenantProvisioningAndMigration_SynchronizeBuiltInBaselines()
    {
        var provisioningInterface =
            ReadRepositoryFile(
                "apps/arty-api/Services/ITenantDatabaseProvisioningOperations.cs");

        var migrationInterface =
            ReadRepositoryFile(
                "apps/arty-api/Services/ITenantDatabaseMigrationOperations.cs");

        var provisioningService =
            ReadRepositoryFile(
                "apps/arty-api/Services/TenantProvisioningService.cs");

        var migrationService =
            ReadRepositoryFile(
                "apps/arty-api/Services/TenantMigrationService.cs");

        var postgresProvisioning =
            ReadRepositoryFile(
                "apps/arty-api/Services/PostgresTenantDatabaseProvisioningOperations.cs");

        var postgresMigration =
            ReadRepositoryFile(
                "apps/arty-api/Services/PostgresTenantDatabaseMigrationOperations.cs");

        Assert.Matches(
            @"ProvisionAsync\(\s*Guid organizationId,\s*string serverHost",
            provisioningInterface);

        Assert.Matches(
            @"MigrateAsync\(\s*Guid organizationId,\s*string serverHost",
            migrationInterface);

        Assert.Matches(
            @"_operations\.ProvisionAsync\(\s*organization\.Id,\s*tenantDatabase\.ServerHost",
            provisioningService);

        Assert.Matches(
            @"_operations\.MigrateAsync\(\s*tenantDatabase\.OrganizationId,\s*tenantDatabase\.ServerHost",
            migrationService);

        Assert.Contains(
            "BuiltInCmmcFrameworkSynchronizer",
            postgresProvisioning,
            StringComparison.Ordinal);

        Assert.Contains(
            "BuiltInCmmcFrameworkSynchronizer",
            postgresMigration,
            StringComparison.Ordinal);

        Assert.Contains(
            "IsExpectedDatabaseName",
            postgresProvisioning,
            StringComparison.Ordinal);

        Assert.Contains(
            "IsExpectedDatabaseName",
            postgresMigration,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        string relativePath)
    {
        DirectoryInfo? current =
            new(
                AppContext.BaseDirectory);

        while (current is not null)
        {
            var candidate =
                Path.Combine(
                    current.FullName,
                    relativePath.Replace(
                        '/',
                        Path.DirectorySeparatorChar));

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            current =
                current.Parent;
        }

        throw new FileNotFoundException(
            $"Repository file '{relativePath}' was not found.");
    }
}