using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Migrations;

public partial class SeedPermissionsAndRoleMappings : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.InsertData(
            table: "permissions",
            columns: new[]
            {
                "Id",
                "Name",
                "Module",
                "Description"
            },
            values: new object[,]
            {
                {
                    Guid.Parse("10000000-0000-0000-0000-000000000001"),
                    "organization.view",
                    "Organization",
                    "View organization information"
                },
                {
                    Guid.Parse("10000000-0000-0000-0000-000000000002"),
                    "organization.manage",
                    "Organization",
                    "Manage organization settings"
                },
                {
                    Guid.Parse("10000000-0000-0000-0000-000000000003"),
                    "users.view",
                    "Users",
                    "View organization users"
                },
                {
                    Guid.Parse("10000000-0000-0000-0000-000000000004"),
                    "users.manage",
                    "Users",
                    "Manage organization users"
                },
                {
                    Guid.Parse("10000000-0000-0000-0000-000000000005"),
                    "assessment.view",
                    "Assessment",
                    "View assessments"
                },
                {
                    Guid.Parse("10000000-0000-0000-0000-000000000006"),
                    "assessment.create",
                    "Assessment",
                    "Create assessments"
                },
                {
                    Guid.Parse("10000000-0000-0000-0000-000000000007"),
                    "assessment.manage",
                    "Assessment",
                    "Manage assessments"
                },
                {
                    Guid.Parse("10000000-0000-0000-0000-000000000008"),
                    "artifact.view",
                    "Artifact",
                    "View artifacts"
                },
                {
                    Guid.Parse("10000000-0000-0000-0000-000000000009"),
                    "artifact.upload",
                    "Artifact",
                    "Upload artifacts"
                },
                {
                    Guid.Parse("10000000-0000-0000-0000-000000000010"),
                    "artifact.review",
                    "Artifact",
                    "Review artifacts"
                },
                {
                    Guid.Parse("10000000-0000-0000-0000-000000000011"),
                    "artifact.approve",
                    "Artifact",
                    "Approve artifacts"
                },
                {
                    Guid.Parse("10000000-0000-0000-0000-000000000012"),
                    "report.view",
                    "Report",
                    "View reports"
                },
                {
                    Guid.Parse("10000000-0000-0000-0000-000000000013"),
                    "report.export",
                    "Report",
                    "Export reports"
                }
            });


        migrationBuilder.InsertData(
            table: "role_permissions",
            columns: new[]
            {
                "Id",
                "RoleId",
                "PermissionId"
            },
            values: new object[,]
            {
                // Owner
                {
                    Guid.Parse("20000000-0000-0000-0000-000000000001"),
                    Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    Guid.Parse("10000000-0000-0000-0000-000000000002")
                },
                {
                    Guid.Parse("20000000-0000-0000-0000-000000000002"),
                    Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    Guid.Parse("10000000-0000-0000-0000-000000000004")
                },
                {
                    Guid.Parse("20000000-0000-0000-0000-000000000003"),
                    Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    Guid.Parse("10000000-0000-0000-0000-000000000007")
                },
                {
                    Guid.Parse("20000000-0000-0000-0000-000000000004"),
                    Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    Guid.Parse("10000000-0000-0000-0000-000000000011")
                },
                {
                    Guid.Parse("20000000-0000-0000-0000-000000000005"),
                    Guid.Parse("11111111-1111-1111-1111-111111111111"),
                    Guid.Parse("10000000-0000-0000-0000-000000000013")
                }
            });
    }


    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "role_permissions",
            keyColumn: "Id",
            keyValue: new Guid("20000000-0000-0000-0000-000000000001"));

        migrationBuilder.DeleteData(
            table: "role_permissions",
            keyColumn: "Id",
            keyValue: new Guid("20000000-0000-0000-0000-000000000002"));

        migrationBuilder.DeleteData(
            table: "role_permissions",
            keyColumn: "Id",
            keyValue: new Guid("20000000-0000-0000-0000-000000000003"));

        migrationBuilder.DeleteData(
            table: "role_permissions",
            keyColumn: "Id",
            keyValue: new Guid("20000000-0000-0000-0000-000000000004"));

        migrationBuilder.DeleteData(
            table: "role_permissions",
            keyColumn: "Id",
            keyValue: new Guid("20000000-0000-0000-0000-000000000005"));


        migrationBuilder.DeleteData(
            table: "permissions",
            keyColumn: "Id",
            keyValue: new Guid("10000000-0000-0000-0000-000000000001"));

        migrationBuilder.DeleteData(
            table: "permissions",
            keyColumn: "Id",
            keyValue: new Guid("10000000-0000-0000-0000-000000000002"));

        migrationBuilder.DeleteData(
            table: "permissions",
            keyColumn: "Id",
            keyValue: new Guid("10000000-0000-0000-0000-000000000003"));

        migrationBuilder.DeleteData(
            table: "permissions",
            keyColumn: "Id",
            keyValue: new Guid("10000000-0000-0000-0000-000000000004"));

        migrationBuilder.DeleteData(
            table: "permissions",
            keyColumn: "Id",
            keyValue: new Guid("10000000-0000-0000-0000-000000000005"));

        migrationBuilder.DeleteData(
            table: "permissions",
            keyColumn: "Id",
            keyValue: new Guid("10000000-0000-0000-0000-000000000006"));

        migrationBuilder.DeleteData(
            table: "permissions",
            keyColumn: "Id",
            keyValue: new Guid("10000000-0000-0000-0000-000000000007"));

        migrationBuilder.DeleteData(
            table: "permissions",
            keyColumn: "Id",
            keyValue: new Guid("10000000-0000-0000-0000-000000000008"));

        migrationBuilder.DeleteData(
            table: "permissions",
            keyColumn: "Id",
            keyValue: new Guid("10000000-0000-0000-0000-000000000009"));

        migrationBuilder.DeleteData(
            table: "permissions",
            keyColumn: "Id",
            keyValue: new Guid("10000000-0000-0000-0000-000000000010"));

        migrationBuilder.DeleteData(
            table: "permissions",
            keyColumn: "Id",
            keyValue: new Guid("10000000-0000-0000-0000-000000000011"));

        migrationBuilder.DeleteData(
            table: "permissions",
            keyColumn: "Id",
            keyValue: new Guid("10000000-0000-0000-0000-000000000012"));

        migrationBuilder.DeleteData(
            table: "permissions",
            keyColumn: "Id",
            keyValue: new Guid("10000000-0000-0000-0000-000000000013"));
    }
}