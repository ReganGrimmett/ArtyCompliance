namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceEntraSourceBindingRepairContractTests
{
    [Fact]
    public void Repair_keeps_current_version_policy_and_uses_audited_settings_mutation()
    {
        var repair =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Services",
                "ComplianceOperations",
                "ComplianceEntraSourceBindingRepairMaintenanceService.cs");

        Assert.Contains(
            "CurrentPublishedVersionNumber",
            repair,
            StringComparison.Ordinal);

        Assert.Contains(
            "connections.ResolveAsync(",
            repair,
            StringComparison.Ordinal);

        Assert.Contains(
            "entraRule.ConnectionVersionId =",
            repair,
            StringComparison.Ordinal);

        Assert.Contains(
            "currentVersion.Id",
            repair,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceOperationsSettingsActor",
            repair,
            StringComparison.Ordinal);

        Assert.Contains(
            "SaveSectionAsync(",
            repair,
            StringComparison.Ordinal);

        var artimation =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Data",
                "Tenant",
                "Artimation",
                "ArtimationConnectionTenantService.cs");

        Assert.Contains(
            "connection.CurrentPublishedVersionNumber !=",
            artimation,
            StringComparison.Ordinal);

        Assert.Contains(
            "Only the current active Artimation Connection version can authorize a new execution.",
            artimation,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Program_registers_an_explicit_operator_driven_binding_repair_command()
    {
        var program =
            ReadRepositoryFile(
                "apps",
                "arty-api",
                "Program.cs");

        Assert.Contains(
            "ComplianceEntraSourceBindingRepairMaintenanceService",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "--repair-compliance-entra-source-current-binding",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "ARTY_COMPLIANCE_LIVE_ENTRA_TENANT_ID",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "ARTY_COMPLIANCE_LIVE_OPERATOR_USER_ID",
            program,
            StringComparison.Ordinal);

        Assert.Contains(
            "COMPLIANCE_ENTRA_SOURCE_BINDING_REPAIR",
            program,
            StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(
        params string[] parts)
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate =
                Path.Combine(
                    new[]
                    {
                        directory.FullName
                    }
                    .Concat(
                        parts)
                    .ToArray());

            if (File.Exists(candidate))
            {
                return File.ReadAllText(
                    candidate);
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository source file could not be located.");
    }
}
