using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step168PoamManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "assessment_poam_plans",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlanKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    PurposeKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ComplianceLevelKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    PolicyProfile = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    PolicySnapshotJson = table.Column<string>(type: "jsonb", nullable: true),
                    ConditionalStatusDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CloseoutDueAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ClosedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ClosedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("PK_assessment_poam_plans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_poam_plans_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_poam_history",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    EntityType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    EntityId = table.Column<Guid>(type: "uuid", nullable: false),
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
                    table.PrimaryKey("PK_assessment_poam_history", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_poam_history_assessment_poam_plans_PlanId",
                        column: x => x.PlanId,
                        principalTable: "assessment_poam_plans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_poam_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlanId = table.Column<Guid>(type: "uuid", nullable: false),
                    FindingId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssessmentFrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: true),
                    RequirementStableKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Deficiency = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    RemediationPlan = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    EligibilityState = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    EligibilityReasonCode = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    EligibilitySnapshotJson = table.Column<string>(type: "jsonb", nullable: true),
                    ResponsibleUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResponsibleParty = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    TargetCompletionDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ActualCompletionDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("PK_assessment_poam_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_poam_items_assessment_findings_FindingId",
                        column: x => x.FindingId,
                        principalTable: "assessment_findings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_poam_items_assessment_framework_nodes_Assessment~",
                        column: x => x.AssessmentFrameworkNodeId,
                        principalTable: "assessment_framework_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_poam_items_assessment_poam_plans_PlanId",
                        column: x => x.PlanId,
                        principalTable: "assessment_poam_plans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_poam_milestones",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PoamItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DueAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_poam_milestones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_poam_milestones_assessment_poam_items_PoamItemId",
                        column: x => x.PoamItemId,
                        principalTable: "assessment_poam_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_history_AccessGrantId",
                table: "assessment_poam_history",
                column: "AccessGrantId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_history_EntityType_EntityId",
                table: "assessment_poam_history",
                columns: new[] { "EntityType", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_history_PlanId",
                table: "assessment_poam_history",
                column: "PlanId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_history_TargetOrganizationId_CreatedAtUtc",
                table: "assessment_poam_history",
                columns: new[] { "TargetOrganizationId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_items_AssessmentFrameworkNodeId",
                table: "assessment_poam_items",
                column: "AssessmentFrameworkNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_items_FindingId",
                table: "assessment_poam_items",
                column: "FindingId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_items_PlanId",
                table: "assessment_poam_items",
                column: "PlanId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_items_PlanId_RequirementStableKey",
                table: "assessment_poam_items",
                columns: new[] { "PlanId", "RequirementStableKey" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_items_PlanId_Status_IsArchived",
                table: "assessment_poam_items",
                columns: new[] { "PlanId", "Status", "IsArchived" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_items_TargetCompletionDateUtc",
                table: "assessment_poam_items",
                column: "TargetCompletionDateUtc");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_milestones_DueAtUtc",
                table: "assessment_poam_milestones",
                column: "DueAtUtc");

            migrationBuilder.CreateIndex(
                name: "UX_assessment_poam_milestone_sequence",
                table: "assessment_poam_milestones",
                columns: new[] { "PoamItemId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_plans_AssessmentId_PurposeKey_Status",
                table: "assessment_poam_plans",
                columns: new[] { "AssessmentId", "PurposeKey", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_poam_plans_CloseoutDueAtUtc",
                table: "assessment_poam_plans",
                column: "CloseoutDueAtUtc");

            migrationBuilder.CreateIndex(
                name: "UX_assessment_poam_plan_key",
                table: "assessment_poam_plans",
                columns: new[] { "AssessmentId", "PlanKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_poam_history");

            migrationBuilder.DropTable(
                name: "assessment_poam_milestones");

            migrationBuilder.DropTable(
                name: "assessment_poam_items");

            migrationBuilder.DropTable(
                name: "assessment_poam_plans");
        }
    }
}
