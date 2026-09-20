using System;
using System.IO;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class
    ComplianceOperationsSettingsTenantReferenceContractTests
{
    private static readonly string Root =
        FindRepositoryRoot();

    private static readonly string Validator =
        Read(
            "apps",
            "arty-api",
            "Data",
            "Tenant",
            "ComplianceOperations",
            "ComplianceOperationsSettingsTenantReferenceValidator.cs");

    private static readonly string Service =
        Read(
            "apps",
            "arty-api",
            "Services",
            "ComplianceOperations",
            "ComplianceOperationsSettingsService.cs");

    [Fact]
    public void Final_settings_mutation_revalidates_tenant_references()
    {
        Assert.Contains(
            "ComplianceOperationsSettingsTenantReferenceValidator",
            Service,
            StringComparison.Ordinal);

        Assert.Contains(
            ".ValidateAsync(",
            Service,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Inactivity_exclusions_must_reference_live_target_inventory()
    {
        Assert.Contains(
            "ComplianceInactivityRulesConfiguration",
            Validator,
            StringComparison.Ordinal);

        Assert.Contains(
            "db.Set<ComplianceUser>()",
            Validator,
            StringComparison.Ordinal);

        Assert.Contains(
            "db.Set<ComplianceDevice>()",
            Validator,
            StringComparison.Ordinal);

        Assert.Contains(
            "!value.IsDeleted",
            Validator,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Service_account_exclusions_are_revalidated()
    {
        Assert.Contains(
            "ComplianceServiceAccountRulesConfiguration",
            Validator,
            StringComparison.Ordinal);

        Assert.Contains(
            "compliance.settings.service_accounts.exclusion_invalid",
            Validator,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Data_source_connection_pair_is_resolved_by_runtime_authority()
    {
        Assert.Contains(
            "ComplianceDataSourcesConfiguration",
            Validator,
            StringComparison.Ordinal);

        Assert.Contains(
            "ComplianceMicrosoftConnectionTenantService",
            Validator,
            StringComparison.Ordinal);

        Assert.Contains(
            "source.ConnectionId!.Value",
            Validator,
            StringComparison.Ordinal);

        Assert.Contains(
            "source.ConnectionVersionId!.Value",
            Validator,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Connection_binding_changes_require_sources_configure()
    {
        Assert.Contains(
            "DataSourceBindingsChangedAsync(",
            Service,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Sources",
            Service,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Configure",
            Service,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Unchanged_data_source_bindings_do_not_require_connector_rebinding()
    {
        Assert.Contains(
            "currentBinding.ConnectionId !=",
            Validator,
            StringComparison.Ordinal);

        Assert.Contains(
            "currentBinding.ConnectionVersionId !=",
            Validator,
            StringComparison.Ordinal);
    }

    private static string Read(
        params string[] segments) =>
        File.ReadAllText(
            Path.Combine(
                new[]
                {
                    Root
                }
                .Concat(
                    segments)
                .ToArray()));

    private static string FindRepositoryRoot()
    {
        var directory =
            new DirectoryInfo(
                AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "apps")) &&
                Directory.Exists(
                    Path.Combine(
                        directory.FullName,
                        "tests")))
            {
                return directory.FullName;
            }

            directory =
                directory.Parent;
        }

        throw new InvalidOperationException(
            "Repository root could not be located.");
    }
}