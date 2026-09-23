using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240OBR31InventoryDashboardAnalytics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "compliance_inventory_metric_snapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceSyncRunId = table.Column<Guid>(type: "uuid", nullable: false),
                    CapturedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Users = table.Column<int>(type: "integer", nullable: false),
                    Devices = table.Column<int>(type: "integer", nullable: false),
                    Groups = table.Column<int>(type: "integer", nullable: false),
                    PrivilegedUsers = table.Column<int>(type: "integer", nullable: false),
                    ServiceAccounts = table.Column<int>(type: "integer", nullable: false),
                    Software = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_inventory_metric_snapshots", x => x.Id);
                    table.CheckConstraint("CK_compliance_inventory_metric_snapshot_counts", "\"Users\" >= 0 AND \"Devices\" >= 0 AND \"Groups\" >= 0 AND \"PrivilegedUsers\" >= 0 AND \"ServiceAccounts\" >= 0 AND \"Software\" >= 0");
                    table.ForeignKey(
                        name: "FK_compliance_inventory_metric_snapshots_compliance_source_syn~",
                        column: x => x.SourceSyncRunId,
                        principalTable: "compliance_source_sync_runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_inventory_metric_snapshot_target_capture",
                table: "compliance_inventory_metric_snapshots",
                columns: new[] { "TargetOrganizationId", "CapturedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_compliance_inventory_metric_snapshot_sync_run",
                table: "compliance_inventory_metric_snapshots",
                column: "SourceSyncRunId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "compliance_inventory_metric_snapshots");
        }
    }
}
