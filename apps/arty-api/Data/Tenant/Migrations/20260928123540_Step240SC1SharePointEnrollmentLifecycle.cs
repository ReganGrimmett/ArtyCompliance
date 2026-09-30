using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240SC1SharePointEnrollmentLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AccessGrantId",
                table: "compliance_sharepoint_connection_enrollments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AccessPath",
                table: "compliance_sharepoint_connection_enrollments",
                type: "character varying(160)",
                maxLength: 160,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "ActorOrganizationId",
                table: "compliance_sharepoint_connection_enrollments",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "CompletionFingerprint",
                table: "compliance_sharepoint_connection_enrollments",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Designation",
                table: "compliance_sharepoint_connection_enrollments",
                type: "character varying(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IssuedByUserId",
                table: "compliance_sharepoint_connection_enrollments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastFailureAtUtc",
                table: "compliance_sharepoint_connection_enrollments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MicrosoftSourceId",
                table: "compliance_sharepoint_connection_enrollments",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<int>(
                name: "MicrosoftSourceVersionNumber",
                table: "compliance_sharepoint_connection_enrollments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_sharepoint_connection_enrollments_TargetOrganiz~3",
                table: "compliance_sharepoint_connection_enrollments",
                columns: new[] { "TargetOrganizationId", "MicrosoftSourceId", "MicrosoftSourceVersionNumber" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_compliance_sharepoint_connection_enrollments_TargetOrganiz~3",
                table: "compliance_sharepoint_connection_enrollments");

            migrationBuilder.DropColumn(
                name: "AccessGrantId",
                table: "compliance_sharepoint_connection_enrollments");

            migrationBuilder.DropColumn(
                name: "AccessPath",
                table: "compliance_sharepoint_connection_enrollments");

            migrationBuilder.DropColumn(
                name: "ActorOrganizationId",
                table: "compliance_sharepoint_connection_enrollments");

            migrationBuilder.DropColumn(
                name: "CompletionFingerprint",
                table: "compliance_sharepoint_connection_enrollments");

            migrationBuilder.DropColumn(
                name: "Designation",
                table: "compliance_sharepoint_connection_enrollments");

            migrationBuilder.DropColumn(
                name: "IssuedByUserId",
                table: "compliance_sharepoint_connection_enrollments");

            migrationBuilder.DropColumn(
                name: "LastFailureAtUtc",
                table: "compliance_sharepoint_connection_enrollments");

            migrationBuilder.DropColumn(
                name: "MicrosoftSourceId",
                table: "compliance_sharepoint_connection_enrollments");

            migrationBuilder.DropColumn(
                name: "MicrosoftSourceVersionNumber",
                table: "compliance_sharepoint_connection_enrollments");
        }
    }
}
