using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step183CalendarScheduling : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "calendar_scheduling_audit_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EntityType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    EntityId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    CalendarItemId = table.Column<Guid>(type: "uuid", nullable: true),
                    Action = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    DetailJson = table.Column<string>(type: "jsonb", nullable: true),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_calendar_scheduling_audit_events", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "calendar_scheduling_settings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    MaximumAssessmentsPerDay = table.Column<int>(type: "integer", nullable: true),
                    TimeZoneId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    BlockResourceConflicts = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_calendar_scheduling_settings", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "UX_compliance_calendar_assessment_source",
                table: "compliance_calendar_items",
                columns: new[] { "SourceType", "SourceStableKey" },
                unique: true,
                filter: "\"SourceType\" = 'Assessment' AND \"SourceStableKey\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_calendar_scheduling_audit_events_AccessGrantId",
                table: "calendar_scheduling_audit_events",
                column: "AccessGrantId");

            migrationBuilder.CreateIndex(
                name: "IX_calendar_scheduling_audit_events_AssessmentId",
                table: "calendar_scheduling_audit_events",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_calendar_scheduling_audit_events_CalendarItemId",
                table: "calendar_scheduling_audit_events",
                column: "CalendarItemId");

            migrationBuilder.CreateIndex(
                name: "IX_calendar_scheduling_audit_events_EntityType_EntityId_Create~",
                table: "calendar_scheduling_audit_events",
                columns: new[] { "EntityType", "EntityId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_calendar_scheduling_audit_events_TargetOrganizationId_Creat~",
                table: "calendar_scheduling_audit_events",
                columns: new[] { "TargetOrganizationId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_calendar_scheduling_settings_target",
                table: "calendar_scheduling_settings",
                column: "TargetOrganizationId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "calendar_scheduling_audit_events");

            migrationBuilder.DropTable(
                name: "calendar_scheduling_settings");

            migrationBuilder.DropIndex(
                name: "UX_compliance_calendar_assessment_source",
                table: "compliance_calendar_items");
        }
    }
}
