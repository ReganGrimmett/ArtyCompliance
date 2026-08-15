using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step169PoamLineageAndCloseout : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AssessmentTrackKey",
                table: "assessment_poam_plans",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "assessment_poam_closeout_assessments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptNumber = table.Column<int>(type: "integer", nullable: false),
                    AssessmentTrackKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    AuthorityKind = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Outcome = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    PerformedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RecordedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RecordedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorityOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    SnapshotJson = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_poam_closeout_assessments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_poam_closeout_assessments_assessment_poam_plans_~",
                        column: x => x.PlanId,
                        principalTable: "assessment_poam_plans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_poam_evidence_links",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    PoamItemId = table.Column<Guid>(type: "uuid", nullable: true),
                    MilestoneId = table.Column<Guid>(type: "uuid", nullable: true),
                    LinkType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TargetId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetStableKey = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    IsRevoked = table.Column<bool>(type: "boolean", nullable: false),
                    RevokedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    RevokedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RevocationReason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_poam_evidence_links", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_poam_evidence_links_assessment_poam_items_PoamIt~",
                        column: x => x.PoamItemId,
                        principalTable: "assessment_poam_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_poam_evidence_links_assessment_poam_milestones_M~",
                        column: x => x.MilestoneId,
                        principalTable: "assessment_poam_milestones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_poam_evidence_links_assessment_poam_plans_PlanId",
                        column: x => x.PlanId,
                        principalTable: "assessment_poam_plans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_poam_closeout_item_results",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CloseoutAssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    PoamItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentFrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequirementStableKeySnapshot = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    DeterminationSnapshot = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    IsRemediated = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_poam_closeout_item_results", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_poam_closeout_item_results_assessment_framework_~",
                        column: x => x.AssessmentFrameworkNodeId,
                        principalTable: "assessment_framework_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_poam_closeout_item_results_assessment_poam_close~",
                        column: x => x.CloseoutAssessmentId,
                        principalTable: "assessment_poam_closeout_assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_poam_closeout_item_results_assessment_poam_items~",
                        column: x => x.PoamItemId,
                        principalTable: "assessment_poam_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_closeout_assessments_PlanId_PerformedAtUtc",
                table: "assessment_poam_closeout_assessments",
                columns: new[] { "PlanId", "PerformedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "UX_assessment_poam_closeout_attempt",
                table: "assessment_poam_closeout_assessments",
                columns: new[] { "PlanId", "AttemptNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_closeout_item_results_AssessmentFrameworkNo~",
                table: "assessment_poam_closeout_item_results",
                column: "AssessmentFrameworkNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_closeout_item_results_PoamItemId",
                table: "assessment_poam_closeout_item_results",
                column: "PoamItemId");

            migrationBuilder.CreateIndex(
                name: "UX_assessment_poam_closeout_item",
                table: "assessment_poam_closeout_item_results",
                columns: new[] { "CloseoutAssessmentId", "PoamItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_evidence_links_LinkType_TargetId_TargetVers~",
                table: "assessment_poam_evidence_links",
                columns: new[] { "LinkType", "TargetId", "TargetVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_evidence_links_MilestoneId",
                table: "assessment_poam_evidence_links",
                column: "MilestoneId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_evidence_links_PlanId",
                table: "assessment_poam_evidence_links",
                column: "PlanId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_evidence_links_PlanId_IsRevoked",
                table: "assessment_poam_evidence_links",
                columns: new[] { "PlanId", "IsRevoked" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_evidence_links_PoamItemId",
                table: "assessment_poam_evidence_links",
                column: "PoamItemId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_poam_closeout_item_results");

            migrationBuilder.DropTable(
                name: "assessment_poam_evidence_links");

            migrationBuilder.DropTable(
                name: "assessment_poam_closeout_assessments");

            migrationBuilder.DropColumn(
                name: "AssessmentTrackKey",
                table: "assessment_poam_plans");
        }
    }
}
