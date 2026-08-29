using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step234D1SObjectiveOperationalState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "assessment_objective_operational_states",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentFrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    TrendingDetermination = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    ImplementationStatement = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: true),
                    SummaryNotesJson = table.Column<string>(type: "text", nullable: true),
                    SummaryNotesSchemaVersion = table.Column<int>(type: "integer", nullable: true),
                    C3PaoAssessmentNotesJson = table.Column<string>(type: "text", nullable: true),
                    C3PaoAssessmentNotesSchemaVersion = table.Column<int>(type: "integer", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_objective_operational_states", x => x.Id);
                    table.CheckConstraint("CK_assessment_objective_operational_state_c3pao_notes_schema", "\"C3PaoAssessmentNotesSchemaVersion\" IS NULL OR \"C3PaoAssessmentNotesSchemaVersion\" > 0");
                    table.CheckConstraint("CK_assessment_objective_operational_state_summary_schema", "\"SummaryNotesSchemaVersion\" IS NULL OR \"SummaryNotesSchemaVersion\" > 0");
                    table.CheckConstraint("CK_assessment_objective_operational_state_trending", "\"TrendingDetermination\" IS NULL OR \"TrendingDetermination\" IN ('Met', 'NotMet', 'NotApplicable')");
                    table.ForeignKey(
                        name: "FK_assessment_objective_operational_states_assessment_framewor~",
                        column: x => x.AssessmentFrameworkNodeId,
                        principalTable: "assessment_framework_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_objective_operational_states_assessments_Assessm~",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_objective_c3pao_evidence_statuses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ObjectiveOperationalStateId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_objective_c3pao_evidence_statuses", x => x.Id);
                    table.CheckConstraint("CK_assessment_objective_c3pao_evidence_status_value", "\"Status\" IN ('Complete', 'NeedsDocumentation', 'NeedsTechnicalUpdate', 'NeedsArtifact', 'NeedMoreInformation')");
                    table.ForeignKey(
                        name: "FK_assessment_objective_c3pao_evidence_statuses_assessment_obj~",
                        column: x => x.ObjectiveOperationalStateId,
                        principalTable: "assessment_objective_operational_states",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "assessment_objective_operational_revisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ObjectiveOperationalStateId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentFrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    BeforeJson = table.Column<string>(type: "text", nullable: true),
                    AfterJson = table.Column<string>(type: "text", nullable: true),
                    ChangedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_objective_operational_revisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_objective_operational_revisions_assessment_frame~",
                        column: x => x.AssessmentFrameworkNodeId,
                        principalTable: "assessment_framework_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_objective_operational_revisions_assessment_objec~",
                        column: x => x.ObjectiveOperationalStateId,
                        principalTable: "assessment_objective_operational_states",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_objective_operational_revisions_assessments_Asse~",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_objective_preparation_statuses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ObjectiveOperationalStateId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_objective_preparation_statuses", x => x.Id);
                    table.CheckConstraint("CK_assessment_objective_preparation_status_value", "\"Status\" IN ('Complete', 'NeedsDocumentation', 'NeedsTechnicalUpdate', 'NeedsArtifact', 'NeedMoreInformation')");
                    table.ForeignKey(
                        name: "FK_assessment_objective_preparation_statuses_assessment_object~",
                        column: x => x.ObjectiveOperationalStateId,
                        principalTable: "assessment_objective_operational_states",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "UX_assessment_objective_c3pao_evidence_status_state_value",
                table: "assessment_objective_c3pao_evidence_statuses",
                columns: new[] { "ObjectiveOperationalStateId", "Status" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_objective_operational_revisions_AssessmentFrame~1",
                table: "assessment_objective_operational_revisions",
                columns: new[] { "AssessmentFrameworkNodeId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_objective_operational_revisions_AssessmentFramew~",
                table: "assessment_objective_operational_revisions",
                column: "AssessmentFrameworkNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_objective_operational_revisions_AssessmentId",
                table: "assessment_objective_operational_revisions",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_objective_operational_revisions_ObjectiveOperati~",
                table: "assessment_objective_operational_revisions",
                column: "ObjectiveOperationalStateId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_objective_operational_revisions_TargetOrganizati~",
                table: "assessment_objective_operational_revisions",
                columns: new[] { "TargetOrganizationId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_objective_operational_states_AssessmentFramework~",
                table: "assessment_objective_operational_states",
                column: "AssessmentFrameworkNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_objective_operational_states_UpdatedAtUtc",
                table: "assessment_objective_operational_states",
                column: "UpdatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "UX_assessment_objective_operational_state_assessment_node",
                table: "assessment_objective_operational_states",
                columns: new[] { "AssessmentId", "AssessmentFrameworkNodeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_assessment_objective_preparation_status_state_value",
                table: "assessment_objective_preparation_statuses",
                columns: new[] { "ObjectiveOperationalStateId", "Status" },
                unique: true);

            /*
             * Step234D1S deterministic legacy Objective adoption.
             *
             * Only values with an unambiguous semantic equivalent
             * are adopted into the new active Objective state:
             *
             * - ImplementationStatement is copied as-is.
             * - TrendingMet becomes Met.
             * - TrendingNotMet becomes NotMet.
             * - Met / NotMet / NotApplicable remain unchanged.
             * - NeedsEvidence and all unknown legacy values become NULL.
             *
             * Legacy AssessmentNotes, OrganizationFacingNotes,
             * AssessorNotes, AssessmentMethodsJson,
             * AssignedAssessorUserId and DueDateUtc are intentionally
             * not adopted. Preparation Status and C3PAO Evidence Status
             * are also intentionally not inferred.
             */
            migrationBuilder.Sql(
                """
                INSERT INTO assessment_objective_operational_states
                (
                    "Id",
                    "AssessmentId",
                    "AssessmentFrameworkNodeId",
                    "TrendingDetermination",
                    "ImplementationStatement",
                    "SummaryNotesJson",
                    "SummaryNotesSchemaVersion",
                    "C3PaoAssessmentNotesJson",
                    "C3PaoAssessmentNotesSchemaVersion",
                    "UpdatedByUserId",
                    "UpdatedAtUtc",
                    "ConcurrencyToken"
                )
                SELECT
                    legacy."Id",
                    legacy."AssessmentId",
                    legacy."AssessmentFrameworkNodeId",
                    CASE
                        WHEN legacy."TrendingDetermination" = 'TrendingMet'
                            THEN 'Met'
                        WHEN legacy."TrendingDetermination" = 'TrendingNotMet'
                            THEN 'NotMet'
                        WHEN legacy."TrendingDetermination" IN
                            ('Met', 'NotMet', 'NotApplicable')
                            THEN legacy."TrendingDetermination"
                        ELSE NULL
                    END,
                    legacy."ImplementationStatement",
                    NULL,
                    NULL,
                    NULL,
                    NULL,
                    legacy."UpdatedByUserId",
                    legacy."UpdatedAtUtc",
                    legacy."ConcurrencyToken"
                FROM assessment_execution_node_states AS legacy
                WHERE
                    legacy."ImplementationStatement" IS NOT NULL
                    OR legacy."TrendingDetermination" IN
                    (
                        'TrendingMet',
                        'TrendingNotMet',
                        'Met',
                        'NotMet',
                        'NotApplicable'
                    );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_objective_c3pao_evidence_statuses");

            migrationBuilder.DropTable(
                name: "assessment_objective_operational_revisions");

            migrationBuilder.DropTable(
                name: "assessment_objective_preparation_statuses");

            migrationBuilder.DropTable(
                name: "assessment_objective_operational_states");
        }
    }
}
