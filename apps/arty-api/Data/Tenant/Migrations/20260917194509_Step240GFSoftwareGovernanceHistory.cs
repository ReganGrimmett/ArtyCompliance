using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step240GFSoftwareGovernanceHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "compliance_software_governance_history",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComplianceSoftwareProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    ComplianceSoftwareVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    GovernanceLevel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PreviousGovernanceStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    GovernanceStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    PreviousGovernanceReason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    GovernanceReason = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    ChangedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_compliance_software_governance_history", x => x.Id);
                    table.CheckConstraint("CK_compliance_software_governance_history_level", "\"GovernanceLevel\" IN ('Product','Version')");
                    table.CheckConstraint("CK_compliance_software_governance_history_previous_status", "\"PreviousGovernanceStatus\" IN ('ReviewRequired','Authorized','Unauthorized','Exception')");
                    table.CheckConstraint("CK_compliance_software_governance_history_scope", "(\"GovernanceLevel\" = 'Product' AND \"ComplianceSoftwareVersionId\" IS NULL) OR (\"GovernanceLevel\" = 'Version' AND \"ComplianceSoftwareVersionId\" IS NOT NULL)");
                    table.CheckConstraint("CK_compliance_software_governance_history_status", "\"GovernanceStatus\" IN ('ReviewRequired','Authorized','Unauthorized','Exception')");
                    table.ForeignKey(
                        name: "FK_compliance_software_governance_history_compliance_software_~",
                        column: x => x.ComplianceSoftwareProductId,
                        principalTable: "compliance_software_products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_compliance_software_governance_history_compliance_software~1",
                        column: x => x.ComplianceSoftwareVersionId,
                        principalTable: "compliance_software_versions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_software_governance_history_ComplianceSoftwarePr~",
                table: "compliance_software_governance_history",
                column: "ComplianceSoftwareProductId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_software_governance_history_ComplianceSoftwareVe~",
                table: "compliance_software_governance_history",
                column: "ComplianceSoftwareVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_compliance_software_governance_history_TargetOrganizationI~1",
                table: "compliance_software_governance_history",
                columns: new[] { "TargetOrganizationId", "ComplianceSoftwareVersionId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_compliance_software_governance_history_TargetOrganizationId~",
                table: "compliance_software_governance_history",
                columns: new[] { "TargetOrganizationId", "ComplianceSoftwareProductId", "OccurredAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "compliance_software_governance_history");
        }
    }
}
