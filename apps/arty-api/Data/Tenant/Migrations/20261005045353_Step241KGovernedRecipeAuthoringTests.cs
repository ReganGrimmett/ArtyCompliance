using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241KGovernedRecipeAuthoringTests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "artimation_recipe_test_snapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipeDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PayloadJson = table.Column<string>(type: "jsonb", nullable: false),
                    Fingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_recipe_test_snapshots", x => x.Id);
                    table.UniqueConstraint("AK_artimation_recipe_test_snapshots_Id_TargetOrganizationId_Re~", x => new { x.Id, x.TargetOrganizationId, x.RecipeDefinitionId });
                    table.ForeignKey(
                        name: "FK_artimation_recipe_test_snapshots_artimation_definitions_Rec~",
                        column: x => x.RecipeDefinitionId,
                        principalTable: "artimation_definitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artimation_recipe_test_runs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    SnapshotId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipeDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExecutionId = table.Column<Guid>(type: "uuid", nullable: false),
                    State = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AdmittedNotAfterUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancellationRequested = table.Column<bool>(type: "boolean", nullable: false),
                    RunnerInstanceId = table.Column<Guid>(type: "uuid", nullable: true),
                    TargetMachineId = table.Column<Guid>(type: "uuid", nullable: true),
                    AttemptId = table.Column<Guid>(type: "uuid", nullable: true),
                    LeaseToken = table.Column<Guid>(type: "uuid", nullable: true),
                    LeaseExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RunnerApplicationVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RunnerBuildSha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: true),
                    FailureCode = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    CompletionFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_recipe_test_runs", x => x.Id);
                    table.CheckConstraint("CK_recipe_test_actor_target", "\"RequestedActorOrganizationId\" = \"TargetOrganizationId\"");
                    table.CheckConstraint("CK_recipe_test_deadline", "\"AdmittedNotAfterUtc\" > \"CreatedAtUtc\" AND \"AdmittedNotAfterUtc\" <= \"CreatedAtUtc\" + interval '15 minutes'");
                    table.CheckConstraint("CK_recipe_test_state", "\"State\" IN ('Queued','Running','Succeeded','Failed','Cancelled','TimedOut','InDoubt')");
                    table.ForeignKey(
                        name: "FK_artimation_recipe_test_runs_artimation_recipe_test_snapshot~",
                        columns: x => new { x.SnapshotId, x.TargetOrganizationId, x.RecipeDefinitionId },
                        principalTable: "artimation_recipe_test_snapshots",
                        principalColumns: new[] { "Id", "TargetOrganizationId", "RecipeDefinitionId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artimation_recipe_test_invocations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TestRunId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    FramePath = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    NodeId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ActionType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ActionVersion = table.Column<int>(type: "integer", nullable: false),
                    InputsJson = table.Column<string>(type: "jsonb", nullable: false),
                    InputFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    State = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    NotAfterUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    OutputsJson = table.Column<string>(type: "jsonb", nullable: true),
                    OutcomeFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: true),
                    FailureCode = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_recipe_test_invocations", x => x.Id);
                    table.CheckConstraint("CK_recipe_test_invocation_deadline", "\"NotAfterUtc\" > \"StartedAtUtc\"");
                    table.ForeignKey(
                        name: "FK_artimation_recipe_test_invocations_artimation_recipe_test_r~",
                        column: x => x.TestRunId,
                        principalTable: "artimation_recipe_test_runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_recipe_test_invocations_TestRunId_AttemptId_Fram~",
                table: "artimation_recipe_test_invocations",
                columns: new[] { "TestRunId", "AttemptId", "FramePath" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_recipe_test_runs_ExecutionId",
                table: "artimation_recipe_test_runs",
                column: "ExecutionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_recipe_test_runs_SnapshotId_TargetOrganizationId~",
                table: "artimation_recipe_test_runs",
                columns: new[] { "SnapshotId", "TargetOrganizationId", "RecipeDefinitionId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_recipe_test_runs_TargetOrganizationId_RequestId",
                table: "artimation_recipe_test_runs",
                columns: new[] { "TargetOrganizationId", "RequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_recipe_test_runs_TargetOrganizationId_State_Crea~",
                table: "artimation_recipe_test_runs",
                columns: new[] { "TargetOrganizationId", "State", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_recipe_test_snapshots_RecipeDefinitionId",
                table: "artimation_recipe_test_snapshots",
                column: "RecipeDefinitionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                  IF EXISTS (SELECT 1 FROM artimation_recipe_test_snapshots LIMIT 1)
                     OR EXISTS (SELECT 1 FROM artimation_recipe_test_runs LIMIT 1)
                     OR EXISTS (SELECT 1 FROM artimation_recipe_test_invocations LIMIT 1) THEN
                    RAISE EXCEPTION 'Cannot remove populated immutable Recipe authoring-test history';
                  END IF;
                END $$;
                """);
            migrationBuilder.DropTable(
                name: "artimation_recipe_test_invocations");

            migrationBuilder.DropTable(
                name: "artimation_recipe_test_runs");

            migrationBuilder.DropTable(
                name: "artimation_recipe_test_snapshots");
        }
    }
}
