using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240B3TargetFriendlyNumberFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM assessment_findings
                        GROUP BY "ReferenceCode"
                        HAVING COUNT(*) > 1
                    ) THEN
                        RAISE EXCEPTION USING
                            ERRCODE = '23505',
                            MESSAGE = 'Step240B3 cannot enforce target-global Finding references because duplicate ReferenceCode values exist.';
                    END IF;

                    IF EXISTS (
                        SELECT 1
                        FROM assessment_poam_plans
                        GROUP BY "PlanKey"
                        HAVING COUNT(*) > 1
                    ) THEN
                        RAISE EXCEPTION USING
                            ERRCODE = '23505',
                            MESSAGE = 'Step240B3 cannot enforce target-global POA&M identifiers because duplicate PlanKey values exist.';
                    END IF;

                    IF EXISTS (
                        SELECT 1
                        FROM assessment_work_items
                        GROUP BY "WorkItemKey"
                        HAVING COUNT(*) > 1
                    ) THEN
                        RAISE EXCEPTION USING
                            ERRCODE = '23505',
                            MESSAGE = 'Step240B3 cannot enforce target-global Task identifiers because duplicate WorkItemKey values exist.';
                    END IF;
                END
                $$;
                """);
            migrationBuilder.DropIndex(
                name: "UX_assessment_work_item_key",
                table: "assessment_work_items");

            migrationBuilder.DropIndex(
                name: "UX_assessment_poam_plan_key",
                table: "assessment_poam_plans");

            migrationBuilder.DropIndex(
                name: "UX_assessment_finding_reference",
                table: "assessment_findings");

            migrationBuilder.CreateTable(
                name: "target_friendly_number_sequences",
                columns: table => new
                {
                    Prefix = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    NextValue = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_target_friendly_number_sequences", x => x.Prefix);
                    table.CheckConstraint("CK_target_friendly_number_sequence_positive", "\"NextValue\" > 0");
                });

            migrationBuilder.Sql(
                """
                INSERT INTO target_friendly_number_sequences ("Prefix", "NextValue")
                SELECT
                    'T',
                    MAX(substring("WorkItemKey" from 3)::bigint)
                FROM assessment_work_items
                WHERE "WorkItemKey" ~ '^T-[0-9]+$'
                  AND substring("WorkItemKey" from 3)::numeric > 0
                HAVING MAX(substring("WorkItemKey" from 3)::bigint) IS NOT NULL;

                INSERT INTO target_friendly_number_sequences ("Prefix", "NextValue")
                SELECT
                    'F',
                    MAX(substring("ReferenceCode" from 3)::bigint)
                FROM assessment_findings
                WHERE "ReferenceCode" ~ '^F-[0-9]+$'
                  AND substring("ReferenceCode" from 3)::numeric > 0
                HAVING MAX(substring("ReferenceCode" from 3)::bigint) IS NOT NULL;

                INSERT INTO target_friendly_number_sequences ("Prefix", "NextValue")
                SELECT
                    'P',
                    MAX(substring("PlanKey" from 3)::bigint)
                FROM assessment_poam_plans
                WHERE "PlanKey" ~ '^P-[0-9]+$'
                  AND substring("PlanKey" from 3)::numeric > 0
                HAVING MAX(substring("PlanKey" from 3)::bigint) IS NOT NULL;
                """);
            migrationBuilder.CreateIndex(
                name: "UX_target_work_item_key",
                table: "assessment_work_items",
                column: "WorkItemKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_target_poam_plan_key",
                table: "assessment_poam_plans",
                column: "PlanKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_target_finding_reference",
                table: "assessment_findings",
                column: "ReferenceCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "target_friendly_number_sequences");

            migrationBuilder.DropIndex(
                name: "UX_target_work_item_key",
                table: "assessment_work_items");

            migrationBuilder.DropIndex(
                name: "UX_target_poam_plan_key",
                table: "assessment_poam_plans");

            migrationBuilder.DropIndex(
                name: "UX_target_finding_reference",
                table: "assessment_findings");

            migrationBuilder.CreateIndex(
                name: "UX_assessment_work_item_key",
                table: "assessment_work_items",
                columns: new[] { "AssessmentId", "WorkItemKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_assessment_poam_plan_key",
                table: "assessment_poam_plans",
                columns: new[] { "AssessmentId", "PlanKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_assessment_finding_reference",
                table: "assessment_findings",
                columns: new[] { "AssessmentId", "ReferenceCode" },
                unique: true);
        }
    }
}
