using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240CComplianceOperationsSettingsFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "compliance_operations_settings_audit_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SectionKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    EventType = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("PK_compliance_operations_settings_audit_events", x => x.Id);
                    table.CheckConstraint("CK_compliance_settings_audit_version", "\"Version\" > 0");
                });

            migrationBuilder.CreateTable(
                name: "compliance_operations_settings_sections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SectionKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SchemaVersion = table.Column<int>(type: "integer", nullable: false),
                    ConfigurationJson = table.Column<string>(type: "jsonb", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_operations_settings_sections", x => x.Id);
                    table.CheckConstraint("CK_compliance_settings_schema_version", "\"SchemaVersion\" > 0");
                    table.CheckConstraint("CK_compliance_settings_version", "\"Version\" > 0");
                });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_operations_settings_audit_events_AccessGrantId",
                table: "compliance_operations_settings_audit_events",
                column: "AccessGrantId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_operations_settings_audit_events_ActorOrganizati~",
                table: "compliance_operations_settings_audit_events",
                column: "ActorOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_operations_settings_audit_events_UserId",
                table: "compliance_operations_settings_audit_events",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_settings_audit_target_section_time",
                table: "compliance_operations_settings_audit_events",
                columns: new[] { "TargetOrganizationId", "SectionKey", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_operations_settings_sections_UpdatedAtUtc",
                table: "compliance_operations_settings_sections",
                column: "UpdatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "UX_compliance_settings_target_section",
                table: "compliance_operations_settings_sections",
                columns: new[] { "TargetOrganizationId", "SectionKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "compliance_operations_settings_audit_events");

            migrationBuilder.DropTable(
                name: "compliance_operations_settings_sections");
        }
    }
}
