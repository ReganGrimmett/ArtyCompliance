using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step163AssessmentWorkflowStateMachine : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ArchivedFromWorkflowState",
                table: "assessments",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "WorkflowSequenceNumber",
                table: "assessments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "WorkflowState",
                table: "assessments",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "InProgress");

            migrationBuilder.AddColumn<DateTime>(
                name: "WorkflowStateChangedAtUtc",
                table: "assessments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "assessment_workflow_transitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    SequenceNumber = table.Column<int>(type: "integer", nullable: false),
                    FromState = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ToState = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    TransitionType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Comment = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_workflow_transitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_workflow_transitions_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessments_WorkflowState",
                table: "assessments",
                column: "WorkflowState");

            migrationBuilder.CreateIndex(
                name: "IX_assessments_WorkflowStateChangedAtUtc",
                table: "assessments",
                column: "WorkflowStateChangedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_workflow_transitions_AssessmentId_OccurredAtUtc",
                table: "assessment_workflow_transitions",
                columns: new[] { "AssessmentId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_workflow_transitions_AssessmentId_SequenceNumber",
                table: "assessment_workflow_transitions",
                columns: new[] { "AssessmentId", "SequenceNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_workflow_transitions_ToState",
                table: "assessment_workflow_transitions",
                column: "ToState");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_workflow_transitions");

            migrationBuilder.DropIndex(
                name: "IX_assessments_WorkflowState",
                table: "assessments");

            migrationBuilder.DropIndex(
                name: "IX_assessments_WorkflowStateChangedAtUtc",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "ArchivedFromWorkflowState",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "WorkflowSequenceNumber",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "WorkflowState",
                table: "assessments");

            migrationBuilder.DropColumn(
                name: "WorkflowStateChangedAtUtc",
                table: "assessments");
        }
    }
}
