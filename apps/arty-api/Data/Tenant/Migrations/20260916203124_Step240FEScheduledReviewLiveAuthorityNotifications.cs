using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240FEScheduledReviewLiveAuthorityNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EscalateDaysPastDue",
                table: "compliance_scheduled_reviews",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReminderOffsetsDaysJson",
                table: "compliance_scheduled_reviews",
                type: "jsonb",
                nullable: true);

            /*
             * STEP240FER20_SAFE_REMINDER_PLAN_BACKFILL
             *
             * Existing Scheduled Reviews predate the frozen reminder
             * plan contract. Backfill them with the canonical empty
             * reminder array before enforcing the current NOT NULL
             * persistence invariant.
             */
            migrationBuilder.Sql(
                """
                UPDATE "compliance_scheduled_reviews"
                SET "ReminderOffsetsDaysJson" = '[]'::jsonb
                WHERE "ReminderOffsetsDaysJson" IS NULL;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "ReminderOffsetsDaysJson",
                table: "compliance_scheduled_reviews",
                type: "jsonb",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "jsonb",
                oldNullable: true);
            migrationBuilder.AddColumn<Guid>(
                name: "TemplateVersionId",
                table: "compliance_scheduled_review_schedule_versions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_compliance_scheduled_review_schedule_versions_TemplateVersi~",
                table: "compliance_scheduled_review_schedule_versions",
                column: "TemplateVersionId");

            migrationBuilder.AddForeignKey(
                name: "FK_compliance_scheduled_review_schedule_versions_compliance_sc~",
                table: "compliance_scheduled_review_schedule_versions",
                column: "TemplateVersionId",
                principalTable: "compliance_scheduled_review_template_versions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_compliance_scheduled_review_schedule_versions_compliance_sc~",
                table: "compliance_scheduled_review_schedule_versions");

            migrationBuilder.DropIndex(
                name: "IX_compliance_scheduled_review_schedule_versions_TemplateVersi~",
                table: "compliance_scheduled_review_schedule_versions");

            migrationBuilder.DropColumn(
                name: "EscalateDaysPastDue",
                table: "compliance_scheduled_reviews");

            migrationBuilder.DropColumn(
                name: "ReminderOffsetsDaysJson",
                table: "compliance_scheduled_reviews");

            migrationBuilder.DropColumn(
                name: "TemplateVersionId",
                table: "compliance_scheduled_review_schedule_versions");
        }
    }
}
