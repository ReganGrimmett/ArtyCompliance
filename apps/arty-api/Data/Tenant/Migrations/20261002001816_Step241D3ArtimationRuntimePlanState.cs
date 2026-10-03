using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241D3ArtimationRuntimePlanState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ExecutablePlanFingerprint",
                table: "artimation_jobs",
                type: "character(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExecutablePlanJson",
                table: "artimation_jobs",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ExecutablePlanSchemaVersion",
                table: "artimation_jobs",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WorkflowCompatibilityMode",
                table: "artimation_jobs",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExecutablePlanFingerprint",
                table: "artimation_execution_bindings",
                type: "character(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExecutablePlanJson",
                table: "artimation_execution_bindings",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ExecutablePlanSchemaVersion",
                table: "artimation_execution_bindings",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WorkflowCompatibilityMode",
                table: "artimation_execution_bindings",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "artimation_job_node_states",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JobId = table.Column<Guid>(type: "uuid", nullable: false),
                    NodeId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    NodeType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    State = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ExecutionCount = table.Column<int>(type: "integer", nullable: false),
                    RetryCount = table.Column<int>(type: "integer", nullable: false),
                    IterationCount = table.Column<int>(type: "integer", nullable: false),
                    LastAttemptId = table.Column<Guid>(type: "uuid", nullable: true),
                    SelectedSuccessorId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    CheckpointJson = table.Column<string>(type: "jsonb", nullable: false),
                    FailureCode = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    FailureMessage = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_job_node_states", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artimation_job_node_states_artimation_jobs_JobId",
                        column: x => x.JobId,
                        principalTable: "artimation_jobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_job_node_states_JobId_NodeId",
                table: "artimation_job_node_states",
                columns: new[] { "JobId", "NodeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_job_node_states_LastAttemptId",
                table: "artimation_job_node_states",
                column: "LastAttemptId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_job_node_states_State",
                table: "artimation_job_node_states",
                column: "State");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new System.InvalidOperationException(
                "Step 241D.3 durable workflow runtime state is forward-only. " +
                "Rollback must disable the runtime capability without deleting " +
                "compiled-plan snapshots or node execution history.");
        }
    }
}
