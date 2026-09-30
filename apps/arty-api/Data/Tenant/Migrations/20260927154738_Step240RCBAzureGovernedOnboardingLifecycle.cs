using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240RCBAzureGovernedOnboardingLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AccessGrantId",
                table: "compliance_azure_connection_enrollments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AccessPath",
                table: "compliance_azure_connection_enrollments",
                type: "character varying(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "ActorOrganizationId",
                table: "compliance_azure_connection_enrollments",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "CompletionFingerprint",
                table: "compliance_azure_connection_enrollments",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Designation",
                table: "compliance_azure_connection_enrollments",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "IssuedByUserId",
                table: "compliance_azure_connection_enrollments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastFailureAtUtc",
                table: "compliance_azure_connection_enrollments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ObservedActionsJson",
                table: "compliance_azure_connection_enrollments",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ObservedClientId",
                table: "compliance_azure_connection_enrollments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ObservedDirectoryTenantId",
                table: "compliance_azure_connection_enrollments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ObservedEnterpriseApplicationId",
                table: "compliance_azure_connection_enrollments",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_azure_connection_enrollments_ExpiresAtUtc",
                table: "compliance_azure_connection_enrollments",
                column: "ExpiresAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_compliance_azure_connection_enrollments_ExpiresAtUtc",
                table: "compliance_azure_connection_enrollments");

            migrationBuilder.DropColumn(
                name: "AccessGrantId",
                table: "compliance_azure_connection_enrollments");

            migrationBuilder.DropColumn(
                name: "AccessPath",
                table: "compliance_azure_connection_enrollments");

            migrationBuilder.DropColumn(
                name: "ActorOrganizationId",
                table: "compliance_azure_connection_enrollments");

            migrationBuilder.DropColumn(
                name: "CompletionFingerprint",
                table: "compliance_azure_connection_enrollments");

            migrationBuilder.DropColumn(
                name: "Designation",
                table: "compliance_azure_connection_enrollments");

            migrationBuilder.DropColumn(
                name: "IssuedByUserId",
                table: "compliance_azure_connection_enrollments");

            migrationBuilder.DropColumn(
                name: "LastFailureAtUtc",
                table: "compliance_azure_connection_enrollments");

            migrationBuilder.DropColumn(
                name: "ObservedActionsJson",
                table: "compliance_azure_connection_enrollments");

            migrationBuilder.DropColumn(
                name: "ObservedClientId",
                table: "compliance_azure_connection_enrollments");

            migrationBuilder.DropColumn(
                name: "ObservedDirectoryTenantId",
                table: "compliance_azure_connection_enrollments");

            migrationBuilder.DropColumn(
                name: "ObservedEnterpriseApplicationId",
                table: "compliance_azure_connection_enrollments");
        }
    }
}
