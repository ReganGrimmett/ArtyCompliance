using Arty.Api.Data.Tenant;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations;

[DbContext(typeof(TenantDbContext))]
[Migration("20261001213500_Step241D2ArtimationCompiledPlans")]
public partial class Step241D2ArtimationCompiledPlans
    : Migration
{
    protected override void Up(
        MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ExecutablePlanJson",
            table: "artimation_versions",
            type: "jsonb",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ExecutablePlanFingerprint",
            table: "artimation_versions",
            type: "character(64)",
            maxLength: 64,
            nullable: true,
            fixedLength: true);

        migrationBuilder.AddColumn<int>(
            name: "ExecutablePlanSchemaVersion",
            table: "artimation_versions",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "WorkflowCompatibilityMode",
            table: "artimation_versions",
            type: "character varying(50)",
            maxLength: 50,
            nullable: true);
    }

    protected override void Down(
        MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "WorkflowCompatibilityMode",
            table: "artimation_versions");

        migrationBuilder.DropColumn(
            name: "ExecutablePlanSchemaVersion",
            table: "artimation_versions");

        migrationBuilder.DropColumn(
            name: "ExecutablePlanFingerprint",
            table: "artimation_versions");

        migrationBuilder.DropColumn(
            name: "ExecutablePlanJson",
            table: "artimation_versions");
    }
}