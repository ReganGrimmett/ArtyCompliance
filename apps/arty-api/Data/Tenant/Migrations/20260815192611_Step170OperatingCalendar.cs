using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step170OperatingCalendar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "compliance_calendar_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Description = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    KindKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    PriorityKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SourceType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceStableKey = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    StartAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DueAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsAllDay = table.Column<bool>(type: "boolean", nullable: false),
                    TimeZoneId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    RecurrenceRule = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    RecurrenceAnchorUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    OwnerRoleKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CancelledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancelledByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    ArchivedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ArchivedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_calendar_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_compliance_calendar_items_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_calendar_history",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CalendarItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SnapshotJson = table.Column<string>(type: "jsonb", nullable: false),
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
                    table.PrimaryKey("PK_compliance_calendar_history", x => x.Id);
                    table.ForeignKey(
                        name: "FK_compliance_calendar_history_compliance_calendar_items_Calen~",
                        column: x => x.CalendarItemId,
                        principalTable: "compliance_calendar_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "compliance_calendar_reminders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CalendarItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    OffsetMinutes = table.Column<int>(type: "integer", nullable: false),
                    ChannelKey = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RecipientUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_calendar_reminders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_compliance_calendar_reminders_compliance_calendar_items_Cal~",
                        column: x => x.CalendarItemId,
                        principalTable: "compliance_calendar_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_calendar_history_AccessGrantId",
                table: "compliance_calendar_history",
                column: "AccessGrantId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_calendar_history_CalendarItemId",
                table: "compliance_calendar_history",
                column: "CalendarItemId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_calendar_history_TargetOrganizationId_CreatedAtU~",
                table: "compliance_calendar_history",
                columns: new[] { "TargetOrganizationId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_calendar_items_AssessmentId",
                table: "compliance_calendar_items",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_calendar_items_AssessmentId_KindKey_IsArchived",
                table: "compliance_calendar_items",
                columns: new[] { "AssessmentId", "KindKey", "IsArchived" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_calendar_items_DueAtUtc",
                table: "compliance_calendar_items",
                column: "DueAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_calendar_items_SourceType_SourceId_SourceVersion~",
                table: "compliance_calendar_items",
                columns: new[] { "SourceType", "SourceId", "SourceVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_calendar_items_StartAtUtc",
                table: "compliance_calendar_items",
                column: "StartAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_calendar_items_Status_IsArchived_DueAtUtc",
                table: "compliance_calendar_items",
                columns: new[] { "Status", "IsArchived", "DueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_calendar_reminders_CalendarItemId",
                table: "compliance_calendar_reminders",
                column: "CalendarItemId");

            migrationBuilder.CreateIndex(
                name: "UX_compliance_calendar_reminder",
                table: "compliance_calendar_reminders",
                columns: new[] { "CalendarItemId", "OffsetMinutes", "ChannelKey", "RecipientUserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "compliance_calendar_history");

            migrationBuilder.DropTable(
                name: "compliance_calendar_reminders");

            migrationBuilder.DropTable(
                name: "compliance_calendar_items");
        }
    }
}
