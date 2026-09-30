using System.Text.Json;
using Arty.Api.Data.Tenant;
using Arty.Api.Data.Tenant.ComplianceOperations;
using Arty.Api.Data.Tenant.Integrations;
using Arty.Api.Data.Tenant.Migrations;
using Arty.Api.Migrations;
using Arty.Api.Services.ComplianceOperations;
using Arty.Api.Services.ComplianceOperations.Microsoft;
using Arty.Application.ComplianceOperations;
using Arty.Application.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceDeferredIntegrationRetirementTests
{
    private const string RetiredSource = "SharePoint";
    private const string RetiredPermission =
        "compliance.operations.inventory.sharepoint.view";

    [Fact]
    public void Active_provider_registry_preserves_the_four_remaining_integrations()
    {
        Assert.Equal(
            new[] { "Entra", "Intune", "Defender", "Azure" },
            ComplianceOperationsSourceKeys.All);
        Assert.False(ComplianceOperationsSourceKeys.IsDefined(RetiredSource));

        foreach (var source in ComplianceOperationsSourceKeys.All)
        {
            Assert.Equal(
                source,
                ComplianceOperationsSourceSyncDispatcherTenantService
                    .NormalizeSourceKey(source.ToLowerInvariant()));
        }
    }

    [Fact]
    public void Retired_source_cannot_be_dispatched_even_with_alternate_casing()
    {
        foreach (var source in new[] { RetiredSource, "sharepoint", " SHAREPOINT " })
        {
            Assert.Throws<ComplianceMicrosoftRuntimeException>(
                () => ComplianceOperationsSourceSyncDispatcherTenantService
                    .NormalizeSourceKey(source));
        }
    }

    [Fact]
    public void Default_settings_and_permission_registry_no_longer_offer_retired_integration()
    {
        using var defaults = JsonDocument.Parse(
            ComplianceOperationsSettingsDefaults.GetConfigurationJson(
                ComplianceOperationsSettingsSectionKeys.DataSources));

        Assert.Equal(
            ComplianceOperationsSourceKeys.All.OrderBy(value => value, StringComparer.Ordinal),
            defaults.RootElement.GetProperty("sources")
                .EnumerateArray()
                .Select(value => value.GetProperty("sourceKey").GetString()!)
                .OrderBy(value => value, StringComparer.Ordinal));

        Assert.DoesNotContain(RetiredPermission, ArtyPermissions.All);
        Assert.DoesNotContain(
            ComplianceOperationsPermissionCatalog.Definitions,
            value => value.Key == RetiredPermission);
    }

    [Fact]
    public void User_contract_removes_only_retired_integration_sections()
    {
        var properties = typeof(ComplianceOperationsUserDetailResponse)
            .GetProperties()
            .Select(value => value.Name)
            .ToArray();

        Assert.DoesNotContain(
            properties,
            value => value.Contains(RetiredSource, StringComparison.OrdinalIgnoreCase));

        foreach (var required in new[] { "Identity", "Groups", "Devices", "SourceDetails" })
        {
            Assert.Contains(required, properties);
        }
    }

    [Fact]
    public void Active_model_keeps_document_provenance_but_unmaps_retired_runtime_tables()
    {
        using var db = new TenantDbContext(
            new DbContextOptionsBuilder<TenantDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .Options);

        var names = db.Model.GetEntityTypes().Select(value => value.Name).ToArray();

        Assert.DoesNotContain(
            names,
            value => value.EndsWith(".ComplianceSharePointAccessRelationship", StringComparison.Ordinal) ||
                     value.EndsWith(".ComplianceSharePointConnectionEnrollment", StringComparison.Ordinal));

        Assert.NotNull(db.Model.FindEntityType(typeof(ManagedDocumentExternalImport)));
        Assert.NotNull(db.Model.FindEntityType(typeof(ComplianceUser)));
        Assert.NotNull(db.Model.FindEntityType(typeof(ComplianceSourceObservation)));
    }

    [Fact]
    public void Tenant_retirement_archives_runtime_data_without_dropping_documents_or_shared_connections()
    {
        var migration = new Step240RetireSharePointRuntime();
        Assert.All(migration.UpOperations, value => Assert.IsType<SqlOperation>(value));
        var sql = Sql(migration);

        Assert.Contains(
            "ALTER TABLE compliance_sharepoint_access_relationships SET SCHEMA retired_integrations;",
            sql, StringComparison.Ordinal);
        Assert.Contains(
            "ALTER TABLE compliance_sharepoint_connection_enrollments SET SCHEMA retired_integrations;",
            sql, StringComparison.Ordinal);
        Assert.Contains("candidate connection is shared by another configured provider", sql, StringComparison.Ordinal);
        Assert.Contains("'compliance.sharepoint.tenant-inventory.v1'", sql, StringComparison.Ordinal);
        Assert.Contains("settings.\"TargetOrganizationId\"", sql, StringComparison.Ordinal);
        Assert.Contains("WITH ORDINALITY", sql, StringComparison.Ordinal);
        Assert.Contains("compliance_operations_settings_changed_events", sql, StringComparison.Ordinal);
        Assert.Contains("'SystemMigration'", sql, StringComparison.Ordinal);
        Assert.DoesNotContain("DROP TABLE", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DELETE FROM artimation_connections", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("UPDATE artimation_connection_versions", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DELETE FROM managed_documents", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DELETE FROM managed_document_external_imports", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DELETE FROM compliance_source_observations", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Control_plane_retirement_targets_only_the_exact_retired_permission()
    {
        var migration = new Step240RetireSharePointPermission();
        Assert.All(migration.UpOperations, value => Assert.IsType<SqlOperation>(value));
        var sql = Sql(migration);

        Assert.Contains(RetiredPermission, sql, StringComparison.Ordinal);
        Assert.Contains("954f8cdf-7a26-52e5-8d69-1bb8c4177500", sql, StringComparison.Ordinal);
        Assert.Contains("canonical permission identity mismatch", sql, StringComparison.Ordinal);
        Assert.Contains("retired_integrations.integration_retirement_records", sql, StringComparison.Ordinal);
        Assert.Contains("DELETE FROM role_permissions grant_row", sql, StringComparison.Ordinal);
        Assert.Contains("grant_row.\"PermissionId\" = permission.\"Id\"", sql, StringComparison.Ordinal);
        Assert.DoesNotContain("DELETE FROM arty_roles", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DROP TABLE", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Retirement_cannot_silently_reactivate_connections_by_rolling_back()
    {
        foreach (var migration in new Migration[]
        {
            new Step240RetireSharePointRuntime(),
            new Step240RetireSharePointPermission()
        })
        {
            Assert.Throws<InvalidOperationException>(() => _ = migration.DownOperations);
        }
    }

    private static string Sql(Migration migration) =>
        string.Join("\n", migration.UpOperations.OfType<SqlOperation>().Select(value => value.Sql));
}
