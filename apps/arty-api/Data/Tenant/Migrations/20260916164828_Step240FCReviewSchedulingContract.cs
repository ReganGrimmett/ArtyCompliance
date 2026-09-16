using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240FCReviewSchedulingContract : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DueAfterDays",
                table: "compliance_scheduled_review_template_versions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RecurrenceAnchorUtc",
                table: "compliance_scheduled_review_template_versions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ScopeFilterJson",
                table: "compliance_scheduled_review_template_versions",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DueAfterDays",
                table: "compliance_scheduled_review_schedule_versions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ScopeFilterJson",
                table: "compliance_scheduled_review_schedule_versions",
                type: "jsonb",
                nullable: true);
            /*
             * Step 240FB immutable definition versions predate
             * server-resolved Scheduled Review scope filters.
             *
             * Preserve that historical semantic as an unrestricted
             * empty filter object. Do not assign a narrower filter
             * and do not leave a permanent database default.
             */
            migrationBuilder.Sql(
                """
                UPDATE "compliance_scheduled_review_template_versions"
                SET "ScopeFilterJson" = '{}'::jsonb
                WHERE "ScopeFilterJson" IS NULL;
                """);

            migrationBuilder.Sql(
                """
                UPDATE "compliance_scheduled_review_schedule_versions"
                SET "ScopeFilterJson" = '{}'::jsonb
                WHERE "ScopeFilterJson" IS NULL;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "ScopeFilterJson",
                table: "compliance_scheduled_review_template_versions",
                type: "jsonb",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "jsonb",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ScopeFilterJson",
                table: "compliance_scheduled_review_schedule_versions",
                type: "jsonb",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "jsonb",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DueAfterDays",
                table: "compliance_scheduled_review_template_versions");

            migrationBuilder.DropColumn(
                name: "RecurrenceAnchorUtc",
                table: "compliance_scheduled_review_template_versions");

            migrationBuilder.DropColumn(
                name: "ScopeFilterJson",
                table: "compliance_scheduled_review_template_versions");

            migrationBuilder.DropColumn(
                name: "DueAfterDays",
                table: "compliance_scheduled_review_schedule_versions");

            migrationBuilder.DropColumn(
                name: "ScopeFilterJson",
                table: "compliance_scheduled_review_schedule_versions");
        }
    }
}
