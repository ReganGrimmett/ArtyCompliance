using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241EScriptTestRunOrchestration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "artimation_script_test_runs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ScriptDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ValidationSnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExecutionId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    CloudEnvironment = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DraftFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ContentSha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ContractFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    RuntimeEngine = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ParametersJson = table.Column<string>(type: "jsonb", nullable: false),
                    ScriptConcurrencyTokenAtQueue = table.Column<Guid>(type: "uuid", nullable: false),
                    TimeoutSeconds = table.Column<int>(type: "integer", nullable: false),
                    State = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedAccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RequestedDesignation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    RequestedAccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RunnerInstanceId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetMachineId = table.Column<Guid>(type: "uuid", nullable: true),
                    AttemptId = table.Column<Guid>(type: "uuid", nullable: true),
                    RunnerApplicationVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RunnerBuildSha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: true),
                    LeaseToken = table.Column<Guid>(type: "uuid", nullable: true),
                    LeaseExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    StartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancellationRequestedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TestSnapshotId = table.Column<Guid>(type: "uuid", nullable: true),
                    FailureCode = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_script_test_runs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artimation_script_test_runs_artimation_script_definitions_S~",
                        column: x => x.ScriptDefinitionId,
                        principalTable: "artimation_script_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_script_test_runs_artimation_script_test_snapshot~",
                        column: x => x.TestSnapshotId,
                        principalTable: "artimation_script_test_snapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_script_test_runs_artimation_script_validation_sn~",
                        column: x => x.ValidationSnapshotId,
                        principalTable: "artimation_script_validation_snapshots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_script_test_runs_ExecutionId",
                table: "artimation_script_test_runs",
                column: "ExecutionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_script_test_runs_RunnerInstanceId_State",
                table: "artimation_script_test_runs",
                columns: new[] { "RunnerInstanceId", "State" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_script_test_runs_ScriptDefinitionId_CreatedAtUtc",
                table: "artimation_script_test_runs",
                columns: new[] { "ScriptDefinitionId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_script_test_runs_TargetOrganizationId_State_Crea~",
                table: "artimation_script_test_runs",
                columns: new[] { "TargetOrganizationId", "State", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_script_test_runs_TestSnapshotId",
                table: "artimation_script_test_runs",
                column: "TestSnapshotId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_script_test_runs_ValidationSnapshotId",
                table: "artimation_script_test_runs",
                column: "ValidationSnapshotId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artimation_script_test_runs");
        }
    }
}
