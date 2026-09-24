using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240OBR33CR2B2ServiceAccountReviewScheduling : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "GovernanceExpiresAtUtc",
                table: "compliance_service_account_profiles",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReviewAnchorUtc",
                table: "compliance_service_account_profiles",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReviewPolicySnapshotJson",
                table: "compliance_service_account_profiles",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_service_account_review_schedule_complete",
                table: "compliance_service_account_profiles",
                sql: "(\"ReviewAnchorUtc\" IS NULL AND \"ReviewPolicySnapshotJson\" IS NULL AND \"GovernanceExpiresAtUtc\" IS NULL)\nOR (\"ReviewAnchorUtc\" IS NOT NULL AND \"ReviewPolicySnapshotJson\" IS NOT NULL\n    AND \"ReviewCadence\" IS NOT NULL AND \"NextReviewAtUtc\" IS NOT NULL\n    AND \"NextReviewAtUtc\" > \"ReviewAnchorUtc\"\n    AND (\"GovernanceExpiresAtUtc\" IS NULL OR \"GovernanceExpiresAtUtc\" > \"ReviewAnchorUtc\"))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_service_account_review_schedule_complete",
                table: "compliance_service_account_profiles");

            migrationBuilder.DropColumn(
                name: "GovernanceExpiresAtUtc",
                table: "compliance_service_account_profiles");

            migrationBuilder.DropColumn(
                name: "ReviewAnchorUtc",
                table: "compliance_service_account_profiles");

            migrationBuilder.DropColumn(
                name: "ReviewPolicySnapshotJson",
                table: "compliance_service_account_profiles");
        }
    }
}
