namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsInventorySchemaLiveValidationContractTests
{
    [Fact]
    public void Validator_UsesTrustedAuthorityResolution()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsInventorySchemaLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "OrganizationAuthorityState",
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
    public void Validator_IsReadOnly()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsInventorySchemaLiveValidationMaintenanceService.cs");

        Assert.DoesNotContain(
            "SaveChanges",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            ".Migrate",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "ExecuteSql",
            source,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "INSERT ",
            source,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "UPDATE ",
            source,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "DELETE ",
            source,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Validator_ContainsCurrentPhysicalInventoryContract()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceOperationsInventorySchemaLiveValidationMaintenanceService.cs");

        Assert.Contains(
            "20260914221437_Step240DComplianceOperationsInventoryFoundation",
            source,
            StringComparison.Ordinal);

        Assert.Equal(
            20,
            CountOccurrences(
                source,
                "\"compliance_",
                sectionStart:
                    "private static readonly string[] ExpectedTables",
                sectionEnd:
                    "private static readonly string[] ExpectedUniqueIndexes"));

        Assert.Contains(
            "ExpectedUniqueIndexes.Length",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ExpectedCheckConstraints.Length",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "ExpectedJsonbColumns.Length",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "IX_compliance_device_identifier_lookup",
            source,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_ExposesDedicatedPhysicalSchemaCommand()
    {
        var source =
            ReadRepoFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "--validate-compliance-inventory-schema-live",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_INVENTORY_SCHEMA_LIVE|",
            source,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_INVENTORY_SCHEMA_LIVE_COMPLETE|",
            source,
            StringComparison.Ordinal);
    }

    private static int CountOccurrences(
        string source,
        string value,
        string sectionStart,
        string sectionEnd)
    {
        var start =
            source.IndexOf(
                sectionStart,
                StringComparison.Ordinal);

        var end =
            source.IndexOf(
                sectionEnd,
                start,
                StringComparison.Ordinal);

        Assert.True(start >= 0);
        Assert.True(end > start);

        var section =
            source.Substring(
                start,
                end - start);

        var count = 0;
        var index = 0;

        while (
            (
                index =
                    section.IndexOf(
                        value,
                        index,
                        StringComparison.Ordinal)
            ) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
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