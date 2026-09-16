using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240FDScheduledReviewExecutionGovernance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_compliance_scheduled_review_items_disposition",
                table: "compliance_scheduled_review_items");

            migrationBuilder.AddColumn<string>(
                name: "AttestationSnapshotFingerprint",
                table: "compliance_scheduled_reviews",
                type: "character(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AttestationSnapshotSchemaVersion",
                table: "compliance_scheduled_reviews",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LinkedWorkId",
                table: "compliance_scheduled_review_items",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LinkedWorkKind",
                table: "compliance_scheduled_review_items",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            // STEP240FDD_LEGACY_DISPOSITION_UPGRADE
            migrationBuilder.Sql(
                """
                UPDATE compliance_scheduled_review_items
                SET
                    "DispositionReason" =
                        COALESCE(
                            NULLIF(BTRIM("DispositionReason"), ''),
                            CASE "Disposition"
                                WHEN 'Rejected'
                                    THEN 'Migrated from legacy Rejected disposition.'
                                WHEN 'NotApplicable'
                                    THEN 'Migrated from legacy NotApplicable disposition.'
                                ELSE
                                    'Migrated legacy Scheduled Review exception.'
                            END),
                    "Disposition" = 'Exception'
                WHERE "Disposition" IN ('Rejected', 'NotApplicable');
                """);
            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_scheduled_review_items_disposition",
                table: "compliance_scheduled_review_items",
                sql: "\"Disposition\" IN ('Pending','Approved','Exception')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_scheduled_review_items_exception_reason",
                table: "compliance_scheduled_review_items",
                sql: "\"Disposition\" <> 'Exception' OR NULLIF(BTRIM(\"DispositionReason\"), '') IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_scheduled_review_items_remediation",
                table: "compliance_scheduled_review_items",
                sql: "(\"LinkedWorkKind\" IS NULL AND \"LinkedWorkId\" IS NULL) OR (\"Disposition\" = 'Exception' AND \"LinkedWorkKind\" IN ('Task','Finding','POAM') AND \"LinkedWorkId\" IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_compliance_scheduled_review_items_disposition",
                table: "compliance_scheduled_review_items");

            migrationBuilder.DropCheckConstraint(
                name: "CK_compliance_scheduled_review_items_exception_reason",
                table: "compliance_scheduled_review_items");

            migrationBuilder.DropCheckConstraint(
                name: "CK_compliance_scheduled_review_items_remediation",
                table: "compliance_scheduled_review_items");

            migrationBuilder.DropColumn(
                name: "AttestationSnapshotFingerprint",
                table: "compliance_scheduled_reviews");

            migrationBuilder.DropColumn(
                name: "AttestationSnapshotSchemaVersion",
                table: "compliance_scheduled_reviews");

            migrationBuilder.DropColumn(
                name: "LinkedWorkId",
                table: "compliance_scheduled_review_items");

            migrationBuilder.DropColumn(
                name: "LinkedWorkKind",
                table: "compliance_scheduled_review_items");

            // STEP240FDD_LEGACY_DISPOSITION_DOWNGRADE
            migrationBuilder.Sql(
                """
                UPDATE compliance_scheduled_review_items
                SET "Disposition" = 'Rejected'
                WHERE "Disposition" = 'Exception';
                """);
            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_scheduled_review_items_disposition",
                table: "compliance_scheduled_review_items",
                sql: "\"Disposition\" IN ('Pending','Approved','Rejected','NotApplicable')");
        }
    }
}
