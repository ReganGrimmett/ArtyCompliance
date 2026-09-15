namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsInventoryIngestionLiveValidationContractTests
{
    [Fact]
    public void Ingestion_service_retries_only_PostgreSQL_unique_races()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "ComplianceOperations",
                "ComplianceOperationsInventoryIngestionTenantService.cs");

        Assert.Contains(
            "PostgresErrorCodes.UniqueViolation",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "attempt < 2",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "IsUniqueConstraintViolation",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "_db.ChangeTracker.Clear()",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "AcceptObservationCoreAsync",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Live_validator_uses_canonical_authority_resolution()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsInventoryIngestionLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "OrganizationAuthorityStates",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CreateForTrustedMaintenanceAsync",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "TenantDatabases",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Live_validator_exercises_rollback_and_cross_context_race()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsInventoryIngestionLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "BeginTransactionAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "RollbackAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "Task.WhenAll",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "concurrentRaceConverged",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "CleanupAndVerifyAsync",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "syntheticPersistenceRetained",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Live_validator_cleanup_is_fixture_scoped()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsInventoryIngestionLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "authorities.Contains(",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "canonicalUserIds",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ExecuteDeleteAsync",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ExecuteDeleteAsync();",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_exposes_live_ingestion_validation_command()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "--validate-compliance-inventory-ingestion-live",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_INVENTORY_INGESTION_LIVE|",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_INVENTORY_INGESTION_LIVE_COMPLETE|",
            source,
            StringComparison.Ordinal);
    }

    private static string ReadRepoFile(
        params string[] segments)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (
            directory is not null &&
            !Directory.Exists(
                Path.Combine(
                    directory.FullName,
                    "apps")))
        {
            directory =
                directory.Parent;
        }

        Assert.NotNull(directory);

        return File.ReadAllText(
            Path.Combine(
                new[]
                {
                    directory!.FullName
                }
                .Concat(segments)
                .ToArray()));
    }
}