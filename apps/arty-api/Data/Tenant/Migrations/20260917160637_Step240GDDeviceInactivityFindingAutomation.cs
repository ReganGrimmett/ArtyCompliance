using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240GDDeviceInactivityFindingAutomation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "IntuneLastCheckInAtUtc",
                table: "compliance_devices",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AssignedPrincipalId",
                table: "assessment_findings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssignedPrincipalKind",
                table: "assessment_findings",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AssignedPrincipalOrganizationId",
                table: "assessment_findings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CreatedByUserId",
                table: "assessment_finding_links",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_findings_assigned_principal",
                table: "assessment_findings",
                columns: new[] { "AssignedPrincipalOrganizationId", "AssignedPrincipalId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_assessment_findings_assignment",
                table: "assessment_findings",
                sql: "(\"AssignedPrincipalKind\" IS NULL AND \"AssignedPrincipalOrganizationId\" IS NULL AND \"AssignedPrincipalId\" IS NULL) OR (\"AssignedPrincipalKind\" IN ('User','Role') AND \"AssignedPrincipalOrganizationId\" IS NOT NULL AND \"AssignedPrincipalId\" IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "UX_assessment_finding_link_device_target",
                table: "assessment_finding_links",
                columns: new[] { "FindingId", "LinkType", "TargetId" },
                unique: true,
                filter: "\"LinkType\" = 'ComplianceDevice'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_assessment_findings_assigned_principal",
                table: "assessment_findings");

            migrationBuilder.DropCheckConstraint(
                name: "CK_assessment_findings_assignment",
                table: "assessment_findings");

            migrationBuilder.DropIndex(
                name: "UX_assessment_finding_link_device_target",
                table: "assessment_finding_links");

            migrationBuilder.DropColumn(
                name: "IntuneLastCheckInAtUtc",
                table: "compliance_devices");

            migrationBuilder.DropColumn(
                name: "AssignedPrincipalId",
                table: "assessment_findings");

            migrationBuilder.DropColumn(
                name: "AssignedPrincipalKind",
                table: "assessment_findings");

            migrationBuilder.DropColumn(
                name: "AssignedPrincipalOrganizationId",
                table: "assessment_findings");

            migrationBuilder.AlterColumn<Guid>(
                name: "CreatedByUserId",
                table: "assessment_finding_links",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
