using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step234D1RObjectiveExecutionWorkspace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AssessmentMethodsJson",
                table: "assessment_execution_node_states",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssessorNotes",
                table: "assessment_execution_node_states",
                type: "character varying(16000)",
                maxLength: 16000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AssignedAssessorUserId",
                table: "assessment_execution_node_states",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DueDateUtc",
                table: "assessment_execution_node_states",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OrganizationFacingNotes",
                table: "assessment_execution_node_states",
                type: "character varying(16000)",
                maxLength: 16000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TrendingDetermination",
                table: "assessment_execution_node_states",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "assessment_execution_assessor_note_history",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentFrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Notes = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: true),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_execution_assessor_note_history", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_execution_assessor_note_history_assessment_frame~",
                        column: x => x.AssessmentFrameworkNodeId,
                        principalTable: "assessment_framework_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_execution_assessor_note_history_assessments_Asse~",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_execution_provider_internal_note_history",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentFrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProviderOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Notes = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: true),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_execution_provider_internal_note_history", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "assessment_execution_provider_internal_notes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentFrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProviderOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Notes = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_execution_provider_internal_notes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_execution_node_states_AssignedAssessorUserId",
                table: "assessment_execution_node_states",
                column: "AssignedAssessorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_execution_node_states_DueDateUtc",
                table: "assessment_execution_node_states",
                column: "DueDateUtc");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_execution_node_states_TrendingDetermination",
                table: "assessment_execution_node_states",
                column: "TrendingDetermination");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_execution_assessor_note_history_AssessmentFramew~",
                table: "assessment_execution_assessor_note_history",
                columns: new[] { "AssessmentFrameworkNodeId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_execution_assessor_note_history_AssessmentId",
                table: "assessment_execution_assessor_note_history",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_execution_provider_internal_note_history_Assessm~",
                table: "assessment_execution_provider_internal_note_history",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_execution_provider_internal_note_history_Target~1",
                table: "assessment_execution_provider_internal_note_history",
                columns: new[] { "TargetOrganizationId", "AssessmentId", "AssessmentFrameworkNodeId", "ProviderOrganizationId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_execution_provider_internal_note_history_TargetO~",
                table: "assessment_execution_provider_internal_note_history",
                column: "TargetOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_execution_provider_internal_notes_AssessmentId",
                table: "assessment_execution_provider_internal_notes",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_execution_provider_internal_notes_TargetOrganiza~",
                table: "assessment_execution_provider_internal_notes",
                column: "TargetOrganizationId");

            migrationBuilder.CreateIndex(
                name: "UX_assessment_execution_provider_note_target_assessment_node_provider",
                table: "assessment_execution_provider_internal_notes",
                columns: new[] { "TargetOrganizationId", "AssessmentId", "AssessmentFrameworkNodeId", "ProviderOrganizationId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_execution_assessor_note_history");

            migrationBuilder.DropTable(
                name: "assessment_execution_provider_internal_note_history");

            migrationBuilder.DropTable(
                name: "assessment_execution_provider_internal_notes");

            migrationBuilder.DropIndex(
                name: "IX_assessment_execution_node_states_AssignedAssessorUserId",
                table: "assessment_execution_node_states");

            migrationBuilder.DropIndex(
                name: "IX_assessment_execution_node_states_DueDateUtc",
                table: "assessment_execution_node_states");

            migrationBuilder.DropIndex(
                name: "IX_assessment_execution_node_states_TrendingDetermination",
                table: "assessment_execution_node_states");

            migrationBuilder.DropColumn(
                name: "AssessmentMethodsJson",
                table: "assessment_execution_node_states");

            migrationBuilder.DropColumn(
                name: "AssessorNotes",
                table: "assessment_execution_node_states");

            migrationBuilder.DropColumn(
                name: "AssignedAssessorUserId",
                table: "assessment_execution_node_states");

            migrationBuilder.DropColumn(
                name: "DueDateUtc",
                table: "assessment_execution_node_states");

            migrationBuilder.DropColumn(
                name: "OrganizationFacingNotes",
                table: "assessment_execution_node_states");

            migrationBuilder.DropColumn(
                name: "TrendingDetermination",
                table: "assessment_execution_node_states");
        }
    }
}
