using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240GEServiceAccountGovernance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_compliance_service_account_detection_status",
                table: "compliance_service_account_profiles");

            migrationBuilder.CreateTable(
                name: "compliance_service_account_classification_history",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComplianceServiceAccountProfileId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComplianceUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    PreviousDetectionStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    DetectionStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    PreviousSubtype = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Subtype = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ChangedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_service_account_classification_history", x => x.Id);
                    table.CheckConstraint("CK_compliance_service_account_history_previous_status", "\"PreviousDetectionStatus\" IS NULL OR \"PreviousDetectionStatus\" IN ('Possible','Likely','Confirmed','NotServiceAccount')");
                    table.CheckConstraint("CK_compliance_service_account_history_status", "\"DetectionStatus\" IN ('Confirmed','NotServiceAccount')");
                    table.CheckConstraint("CK_compliance_service_account_history_subtype", "(\"DetectionStatus\" = 'Confirmed' AND \"Subtype\" IN ('BreakGlass','Automation','Application','Integration','SharedTechnical','Other','LegacyUnspecified')) OR (\"DetectionStatus\" = 'NotServiceAccount' AND \"Subtype\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_compliance_service_account_classification_history_complianc~",
                        column: x => x.ComplianceServiceAccountProfileId,
                        principalTable: "compliance_service_account_profiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compliance_service_account_classification_history_complian~1",
                        column: x => x.ComplianceUserId,
                        principalTable: "compliance_users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            // STEP240GE_LEGACY_DATA_NORMALIZATION
            migrationBuilder.Sql(
                """
                UPDATE "compliance_service_account_profiles"
                SET "DetectionStatus" = 'Likely'
                WHERE "DetectionStatus" = 'Candidate';

                UPDATE "compliance_service_account_profiles"
                SET "DetectionStatus" = 'NotServiceAccount'
                WHERE "DetectionStatus" = 'Excluded';
                """);

            /*
             * Historical Confirmed rows could predate mandatory
             * subtype governance. Preserve any absent or historical
             * noncanonical subtype in immutable migration history,
             * then use the persistence-only LegacyUnspecified
             * sentinel.
             *
             * The same history mechanism preserves residual subtype
             * information on legacy Excluded/NotServiceAccount rows
             * before the canonical non-Confirmed/null invariant is
             * enforced.
             */
            migrationBuilder.Sql(
                """
                INSERT INTO "compliance_service_account_classification_history"
                (
                    "Id",
                    "TargetOrganizationId",
                    "ComplianceServiceAccountProfileId",
                    "ComplianceUserId",
                    "PreviousDetectionStatus",
                    "DetectionStatus",
                    "PreviousSubtype",
                    "Subtype",
                    "ChangedByUserId",
                    "ActorOrganizationId",
                    "AccessPath",
                    "Designation",
                    "AccessGrantId",
                    "Reason",
                    "OccurredAtUtc"
                )
                SELECT
                    profile."Id",
                    profile."TargetOrganizationId",
                    profile."Id",
                    profile."ComplianceUserId",
                    profile."DetectionStatus",
                    profile."DetectionStatus",
                    profile."Subtype",
                    CASE
                        WHEN profile."DetectionStatus" = 'Confirmed'
                            THEN 'LegacyUnspecified'
                        ELSE NULL
                    END,
                    NULL,
                    NULL,
                    'SystemMigration',
                    NULL,
                    NULL,
                    CASE
                        WHEN profile."DetectionStatus" = 'Confirmed'
                            THEN 'Step 240GE preserved a historical Confirmed Service Account subtype before canonical subtype enforcement.'
                        ELSE 'Step 240GE preserved residual subtype data while normalizing a Not Service Account classification.'
                    END,
                    CURRENT_TIMESTAMP
                FROM "compliance_service_account_profiles" AS profile
                WHERE
                    (
                        profile."DetectionStatus" = 'Confirmed'
                        AND
                        (
                            profile."Subtype" IS NULL
                            OR profile."Subtype" NOT IN
                            (
                                'BreakGlass',
                                'Automation',
                                'Application',
                                'Integration',
                                'SharedTechnical',
                                'Other'
                            )
                        )
                    )
                    OR
                    (
                        profile."DetectionStatus" = 'NotServiceAccount'
                        AND profile."Subtype" IS NOT NULL
                    );
                """);

            migrationBuilder.Sql(
                """
                UPDATE "compliance_service_account_profiles"
                SET "Subtype" = 'LegacyUnspecified'
                WHERE
                    "DetectionStatus" = 'Confirmed'
                    AND
                    (
                        "Subtype" IS NULL
                        OR "Subtype" NOT IN
                        (
                            'BreakGlass',
                            'Automation',
                            'Application',
                            'Integration',
                            'SharedTechnical',
                            'Other'
                        )
                    );

                UPDATE "compliance_service_account_profiles"
                SET "Subtype" = NULL
                WHERE
                    "DetectionStatus" = 'NotServiceAccount'
                    AND "Subtype" IS NOT NULL;
                """);

            /*
             * Possible/Likely are automatic states. They must never
             * silently discard governed subtype data. A legacy tenant
             * containing that contradictory state requires explicit
             * remediation rather than an inferred migration decision.
             */
            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                    IF EXISTS
                    (
                        SELECT 1
                        FROM "compliance_service_account_profiles"
                        WHERE
                            "DetectionStatus" IN ('Possible', 'Likely')
                            AND "Subtype" IS NOT NULL
                    )
                    THEN
                        RAISE EXCEPTION
                            'Step240GE cannot safely migrate an automatic Service Account state that contains governed subtype data. Explicit remediation is required.';
                    END IF;
                END
                $$;
                """);
            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_service_account_confirmed_subtype",
                table: "compliance_service_account_profiles",
                sql: "(\"DetectionStatus\" = 'Confirmed' AND \"Subtype\" IN ('BreakGlass','Automation','Application','Integration','SharedTechnical','Other','LegacyUnspecified')) OR (\"DetectionStatus\" <> 'Confirmed' AND \"Subtype\" IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_service_account_detection_status",
                table: "compliance_service_account_profiles",
                sql: "\"DetectionStatus\" IN ('Possible','Likely','Confirmed','NotServiceAccount')");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_service_account_classification_history_Complian~1",
                table: "compliance_service_account_classification_history",
                column: "ComplianceUserId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_service_account_classification_history_Complianc~",
                table: "compliance_service_account_classification_history",
                column: "ComplianceServiceAccountProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_service_account_classification_history_TargetOr~1",
                table: "compliance_service_account_classification_history",
                columns: new[] { "TargetOrganizationId", "ComplianceUserId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_service_account_classification_history_TargetOrg~",
                table: "compliance_service_account_classification_history",
                columns: new[] { "TargetOrganizationId", "ComplianceServiceAccountProfileId", "OccurredAtUtc" });
        }

        /// <inheritdoc />
        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_compliance_service_account_confirmed_subtype",
                table: "compliance_service_account_profiles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_compliance_service_account_detection_status",
                table: "compliance_service_account_profiles");

            // STEP240GE_LEGACY_DATA_ROLLBACK_NORMALIZATION
            migrationBuilder.Sql(
                """
                UPDATE "compliance_service_account_profiles" AS profile
                SET "Subtype" = history."PreviousSubtype"
                FROM "compliance_service_account_classification_history" AS history
                WHERE
                    history."ComplianceServiceAccountProfileId" =
                        profile."Id"
                    AND history."AccessPath" = 'SystemMigration'
                    AND
                    (
                        (
                            history."DetectionStatus" = 'Confirmed'
                            AND profile."DetectionStatus" = 'Confirmed'
                            AND profile."Subtype" = 'LegacyUnspecified'
                        )
                        OR
                        (
                            history."DetectionStatus" = 'NotServiceAccount'
                            AND profile."DetectionStatus" = 'NotServiceAccount'
                            AND profile."Subtype" IS NULL
                        )
                    )
                    AND NOT EXISTS
                    (
                        SELECT 1
                        FROM "compliance_service_account_classification_history"
                            AS later
                        WHERE
                            later."ComplianceServiceAccountProfileId" =
                                history."ComplianceServiceAccountProfileId"
                            AND later."OccurredAtUtc" >
                                history."OccurredAtUtc"
                    );

                UPDATE "compliance_service_account_profiles"
                SET "DetectionStatus" = 'Candidate'
                WHERE "DetectionStatus" IN ('Possible', 'Likely');

                UPDATE "compliance_service_account_profiles"
                SET "DetectionStatus" = 'Excluded'
                WHERE "DetectionStatus" = 'NotServiceAccount';
                """);

            migrationBuilder.DropTable(
                name: "compliance_service_account_classification_history");

            migrationBuilder.AddCheckConstraint(
                name: "CK_compliance_service_account_detection_status",
                table: "compliance_service_account_profiles",
                sql: "\"DetectionStatus\" IN ('Candidate','Confirmed','Excluded')");
        }
    }
}
