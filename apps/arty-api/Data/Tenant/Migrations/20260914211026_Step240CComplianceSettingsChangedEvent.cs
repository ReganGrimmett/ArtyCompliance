using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240CComplianceSettingsChangedEvent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "compliance_operations_settings_changed_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventName = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    EventSchemaVersion = table.Column<int>(type: "integer", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SectionKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SettingsVersion = table.Column<int>(type: "integer", nullable: false),
                    ChangeKind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    BeforeJson = table.Column<string>(type: "jsonb", nullable: false),
                    AfterJson = table.Column<string>(type: "jsonb", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_operations_settings_changed_events", x => x.Id);
                    table.CheckConstraint("CK_compliance_settings_changed_event_schema", "\"EventSchemaVersion\" > 0");
                    table.CheckConstraint("CK_compliance_settings_changed_settings_version", "\"SettingsVersion\" > 0");
                });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_operations_settings_changed_events_AccessGrantId",
                table: "compliance_operations_settings_changed_events",
                column: "AccessGrantId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_operations_settings_changed_events_ActorOrganiza~",
                table: "compliance_operations_settings_changed_events",
                column: "ActorOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_operations_settings_changed_events_UserId",
                table: "compliance_operations_settings_changed_events",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_settings_changed_occurred",
                table: "compliance_operations_settings_changed_events",
                column: "OccurredAtUtc");

            migrationBuilder.CreateIndex(
                name: "UX_compliance_settings_changed_target_section_version",
                table: "compliance_operations_settings_changed_events",
                columns: new[] { "TargetOrganizationId", "SectionKey", "SettingsVersion" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "compliance_operations_settings_changed_events");
        }
    }
}
