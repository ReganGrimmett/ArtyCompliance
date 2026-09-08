using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step236IGovernedRichTextEditLeases : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "governed_rich_text_edit_lease_audit_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResourceType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ResourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    LeaseToken = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ClientInstanceId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    DetailsJson = table.Column<string>(type: "jsonb", nullable: false, defaultValue: "{}"),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_governed_rich_text_edit_lease_audit_events", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "governed_rich_text_edit_leases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResourceType = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ResourceId = table.Column<Guid>(type: "uuid", nullable: false),
                    LeaseToken = table.Column<Guid>(type: "uuid", nullable: false),
                    HolderUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    ClientInstanceId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    AcquiredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastHeartbeatAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LeaseExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReleasedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReleaseReason = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_governed_rich_text_edit_leases", x => x.Id);
                    table.CheckConstraint("CK_governed_rich_text_edit_lease_expiration", "\"LeaseExpiresAtUtc\" > \"LastHeartbeatAtUtc\"");
                });

            migrationBuilder.CreateIndex(
                name: "IX_governed_rich_text_edit_lease_audit_events_AssessmentId",
                table: "governed_rich_text_edit_lease_audit_events",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_governed_rich_text_edit_lease_audit_events_LeaseToken",
                table: "governed_rich_text_edit_lease_audit_events",
                column: "LeaseToken");

            migrationBuilder.CreateIndex(
                name: "IX_governed_rich_text_edit_lease_audit_events_OccurredAtUtc",
                table: "governed_rich_text_edit_lease_audit_events",
                column: "OccurredAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_governed_rich_text_edit_lease_audit_events_ResourceId",
                table: "governed_rich_text_edit_lease_audit_events",
                column: "ResourceId");

            migrationBuilder.CreateIndex(
                name: "IX_governed_rich_text_edit_lease_audit_events_TargetOrganizati~",
                table: "governed_rich_text_edit_lease_audit_events",
                column: "TargetOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_governed_rich_text_edit_lease_audit_events_UserId",
                table: "governed_rich_text_edit_lease_audit_events",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_governed_rich_text_edit_leases_AssessmentId",
                table: "governed_rich_text_edit_leases",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_governed_rich_text_edit_leases_HolderUserId",
                table: "governed_rich_text_edit_leases",
                column: "HolderUserId");

            migrationBuilder.CreateIndex(
                name: "IX_governed_rich_text_edit_leases_LeaseExpiresAtUtc",
                table: "governed_rich_text_edit_leases",
                column: "LeaseExpiresAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_governed_rich_text_edit_leases_LeaseToken",
                table: "governed_rich_text_edit_leases",
                column: "LeaseToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_governed_rich_text_edit_leases_TargetOrganizationId_Resourc~",
                table: "governed_rich_text_edit_leases",
                columns: new[] { "TargetOrganizationId", "ResourceType", "ResourceId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "governed_rich_text_edit_lease_audit_events");

            migrationBuilder.DropTable(
                name: "governed_rich_text_edit_leases");
        }
    }
}
