using Arty.Api.Migrations;
using Arty.Contracts.ComplianceOperations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace Arty.Api.Tests.ComplianceOperations;

public sealed class ComplianceOperationsIntegrationContractTests
{
        private static string UpSql() =>
            string.Join(
                "\n",
                new Step240B2ComplianceOperationsPermissions()
                    .UpOperations
                    .OfType<SqlOperation>()
                    .Select(value => value.Sql));
    [Fact]
    public void Permission_migration_does_not_change_the_database_schema()
    {
        var operations = new Step240B2ComplianceOperationsPermissions().UpOperations;
        Assert.NotEmpty(operations);
        Assert.All(operations, operation => Assert.IsType<SqlOperation>(operation));
        Assert.DoesNotContain("CREATE TABLE", UpSql(), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ALTER TABLE", UpSql(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Every_catalog_permission_is_seeded_without_role_name_authorization()
    {
        var sql = UpSql();
        foreach (var value in Arty.Application.ComplianceOperations.ComplianceOperationsPermissionCatalog.Definitions)
            Assert.Contains("'" + value.Key + "'", sql);
        Assert.Contains("ON CONFLICT", sql);
        Assert.DoesNotContain("33333333-3333-3333-3333-333333333333", sql);
        Assert.DoesNotContain("55555555-5555-5555-5555-555555555555", sql);
    }

    [Fact]
    public void Preset_roles_are_created_without_assigning_any_users_or_delegations()
    {
        var sql = UpSql();
        Assert.Contains("Compliance Operations Viewer", sql);
        Assert.Contains("Compliance Operations Reviewer", sql);
        Assert.Contains("Compliance Inventory Steward", sql);
        Assert.DoesNotContain("organization_memberships", sql);
        Assert.DoesNotContain("third_party_access_grants", sql);
    }

    [Fact]
    public void Rollback_preserves_custom_permission_grants_and_assigned_roles()
    {
        var sql = string.Join("\n", new Step240B2ComplianceOperationsPermissions().DownOperations
            .OfType<SqlOperation>().Select(value => value.Sql));
        Assert.Contains("NOT EXISTS", sql);
        Assert.Contains("organization_memberships", sql);
        Assert.Contains("third_party_access_grants", sql);
        Assert.Contains("role_permissions", sql);
        Assert.DoesNotContain("CASCADE", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Public_access_contract_excludes_physical_and_secret_coordinates()
    {
        var names = typeof(ComplianceOperationsAccessResponse).GetProperties().Select(value => value.Name).ToArray();
        Assert.Contains("TargetKind", names);
        Assert.Contains("ActorOrganizationId", names);
        Assert.Contains("AccessGrantId", names);
        Assert.Contains("Designation", names);
        Assert.Contains("PermissionRequirements", names);
        foreach (var name in names)
        {
            Assert.DoesNotContain("Database", name);
            Assert.DoesNotContain("Credential", name);
            Assert.DoesNotContain("Connection", name);
            Assert.DoesNotContain("Secret", name);
        }
    }

    [Fact]
    public void New_route_uses_canonical_permission_middleware_and_no_store()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName,
            "apps", "arty-api", "Endpoints", "ComplianceOperationsAccessEndpoints.cs")))
            root = root.Parent;
        Assert.NotNull(root);
        var text = File.ReadAllText(Path.Combine(root!.FullName,
            "apps", "arty-api", "Endpoints", "ComplianceOperationsAccessEndpoints.cs"));
        Assert.Contains(".RequirePermission(ArtyPermissions.ComplianceOperations.Workspace.View)", text);
        Assert.Contains("/targets/{targetKind}/{targetId:guid}/access", text);
        Assert.Contains("no-store", text);
        Assert.DoesNotContain("AllowAnonymous", text);
        Assert.DoesNotContain("ResolveConnectionString", text);
    }
}
