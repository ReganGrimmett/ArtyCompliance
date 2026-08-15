using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step173AssessmentExecution : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "assessment_execution_node_states",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentFrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    ImplementationStatement = table.Column<string>(type: "character varying(16000)", maxLength: 16000, nullable: true),
                    AssessmentNotes = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    DeterminationRationale = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_execution_node_states", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_execution_node_states_assessment_framework_nodes~",
                        column: x => x.AssessmentFrameworkNodeId,
                        principalTable: "assessment_framework_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_execution_node_states_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_execution_node_history",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentFrameworkNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExecutionNodeStateId = table.Column<Guid>(type: "uuid", nullable: true),
                    Action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    BeforeJson = table.Column<string>(type: "jsonb", nullable: true),
                    AfterJson = table.Column<string>(type: "jsonb", nullable: false),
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
                    table.PrimaryKey("PK_assessment_execution_node_history", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_execution_node_history_assessment_execution_node~",
                        column: x => x.ExecutionNodeStateId,
                        principalTable: "assessment_execution_node_states",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_execution_node_history_assessment_framework_node~",
                        column: x => x.AssessmentFrameworkNodeId,
                        principalTable: "assessment_framework_nodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_assessment_execution_node_history_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_execution_node_history_AssessmentFrameworkNodeId",
                table: "assessment_execution_node_history",
                column: "AssessmentFrameworkNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_execution_node_history_AssessmentFrameworkNodeId~",
                table: "assessment_execution_node_history",
                columns: new[] { "AssessmentFrameworkNodeId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_execution_node_history_AssessmentId",
                table: "assessment_execution_node_history",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_execution_node_history_ExecutionNodeStateId",
                table: "assessment_execution_node_history",
                column: "ExecutionNodeStateId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_execution_node_history_TargetOrganizationId_Crea~",
                table: "assessment_execution_node_history",
                columns: new[] { "TargetOrganizationId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_execution_node_states_AssessmentId",
                table: "assessment_execution_node_states",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "UX_assessment_execution_node_state_node",
                table: "assessment_execution_node_states",
                column: "AssessmentFrameworkNodeId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_execution_node_history");

            migrationBuilder.DropTable(
                name: "assessment_execution_node_states");
        }
    }
}
