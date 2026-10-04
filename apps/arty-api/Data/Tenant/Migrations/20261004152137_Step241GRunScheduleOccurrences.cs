using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241GRunScheduleOccurrences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_artimation_run_admissions_operation",
                table: "artimation_run_admissions");

            migrationBuilder.AddColumn<bool>(
                name: "CursorInitialized",
                table: "artimation_run_schedules",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "CursorVersionNumber",
                table: "artimation_run_schedules",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "NextEvaluationAtUtc",
                table: "artimation_run_schedules",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "NextOccurrenceUtc",
                table: "artimation_run_schedules",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ScheduleFingerprint",
                table: "artimation_run_admissions",
                type: "character(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ScheduleId",
                table: "artimation_run_admissions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ScheduleVersionId",
                table: "artimation_run_admissions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ScheduledForUtc",
                table: "artimation_run_admissions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_artimation_run_admissions_TargetOrganizationId_Id_Execution~",
                table: "artimation_run_admissions",
                columns: new[] { "TargetOrganizationId", "Id", "ExecutionBindingId", "JobId" });

            migrationBuilder.CreateTable(
                name: "artimation_run_schedule_occurrences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduleId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduleVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduleFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    EvaluationFromUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ScheduledForUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    SkippedThroughUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RangeDisposition = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Outcome = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    NextOccurrenceUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PreviousScheduleConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    ResultScheduleConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    RunAdmissionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ExecutionBindingId = table.Column<Guid>(type: "uuid", nullable: true),
                    JobId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Fingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_run_schedule_occurrences", x => x.Id);
                    table.CheckConstraint("CK_artimation_run_schedule_occurrences_cursor", "\"ScheduledForUtc\" >= \"EvaluationFromUtc\" AND \"CreatedAtUtc\" >= \"ScheduledForUtc\" AND (\"NextOccurrenceUtc\" IS NULL OR \"NextOccurrenceUtc\" > GREATEST(\"ScheduledForUtc\", COALESCE(\"SkippedThroughUtc\", \"ScheduledForUtc\")))");
                    table.CheckConstraint("CK_artimation_run_schedule_occurrences_hash", "\"Fingerprint\" ~ '^[0-9a-f]{64}$' AND \"ScheduleFingerprint\" ~ '^[0-9a-f]{64}$'");
                    table.CheckConstraint("CK_artimation_run_schedule_occurrences_outcome", "(\"Outcome\" = 'Queued' AND \"RunAdmissionId\" IS NOT NULL AND \"ExecutionBindingId\" IS NOT NULL AND \"JobId\" IS NOT NULL) OR (\"Outcome\" IN ('SkippedMisfire','SkippedOverlap') AND \"RunAdmissionId\" IS NULL AND \"ExecutionBindingId\" IS NULL AND \"JobId\" IS NULL)");
                    table.CheckConstraint("CK_artimation_run_schedule_occurrences_range", "(\"RangeDisposition\" = 'None' AND \"ScheduledForUtc\" = \"EvaluationFromUtc\" AND \"SkippedThroughUtc\" IS NULL AND \"Outcome\" <> 'SkippedMisfire') OR (\"RangeDisposition\" = 'Coalesced' AND \"ScheduledForUtc\" > \"EvaluationFromUtc\" AND \"SkippedThroughUtc\" IS NOT NULL AND \"SkippedThroughUtc\" >= \"EvaluationFromUtc\" AND \"SkippedThroughUtc\" < \"ScheduledForUtc\" AND \"Outcome\" <> 'SkippedMisfire') OR (\"RangeDisposition\" = 'Missed' AND \"ScheduledForUtc\" = \"EvaluationFromUtc\" AND \"SkippedThroughUtc\" IS NOT NULL AND \"SkippedThroughUtc\" >= \"EvaluationFromUtc\" AND \"Outcome\" = 'SkippedMisfire')");
                    table.CheckConstraint("CK_artimation_run_schedule_occurrences_tokens", "\"PreviousScheduleConcurrencyToken\" <> '00000000-0000-0000-0000-000000000000' AND \"ResultScheduleConcurrencyToken\" <> '00000000-0000-0000-0000-000000000000' AND \"PreviousScheduleConcurrencyToken\" <> \"ResultScheduleConcurrencyToken\"");
                    table.ForeignKey(
                        name: "FK_artimation_run_schedule_occurrences_artimation_run_admissio~",
                        columns: x => new { x.TargetOrganizationId, x.RunAdmissionId, x.ExecutionBindingId, x.JobId },
                        principalTable: "artimation_run_admissions",
                        principalColumns: new[] { "TargetOrganizationId", "Id", "ExecutionBindingId", "JobId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_run_schedule_occurrences_artimation_run_schedule~",
                        columns: x => new { x.TargetOrganizationId, x.ScheduleId, x.ScheduleVersionId },
                        principalTable: "artimation_run_schedule_versions",
                        principalColumns: new[] { "TargetOrganizationId", "ScheduleId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedules_TargetOrganizationId_Status_Cursor~",
                table: "artimation_run_schedules",
                columns: new[] { "TargetOrganizationId", "Status", "CursorInitialized", "NextEvaluationAtUtc", "NextOccurrenceUtc" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_artimation_run_schedules_cursor_state",
                table: "artimation_run_schedules",
                sql: "(\"Status\" = 'Active' AND ((\"NextOccurrenceUtc\" IS NULL AND \"NextEvaluationAtUtc\" IS NULL) OR (\"NextOccurrenceUtc\" IS NOT NULL AND \"NextEvaluationAtUtc\" IS NOT NULL))) OR (\"Status\" IN ('Paused','Retired') AND \"NextEvaluationAtUtc\" IS NULL)");

            migrationBuilder.Sql("UPDATE artimation_run_schedules SET \"CursorVersionNumber\" = \"CurrentVersionNumber\";");

            migrationBuilder.AddCheckConstraint(
                name: "CK_artimation_run_schedules_cursor_version",
                table: "artimation_run_schedules",
                sql: "\"CursorVersionNumber\" = \"CurrentVersionNumber\"");

            migrationBuilder.AddCheckConstraint(
                name: "CK_artimation_run_schedules_uninitialized",
                table: "artimation_run_schedules",
                sql: "\"CursorInitialized\" OR (\"NextOccurrenceUtc\" IS NULL AND \"NextEvaluationAtUtc\" IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_admissions_TargetOrganizationId_ScheduleId_S~",
                table: "artimation_run_admissions",
                columns: new[] { "TargetOrganizationId", "ScheduleId", "ScheduleVersionId", "ScheduledForUtc" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_artimation_run_admissions_operation",
                table: "artimation_run_admissions",
                sql: "(((\"OperationKind\" = 'Manual' AND \"ParentJobId\" IS NULL) OR (\"OperationKind\" IN ('Retry','Rerun') AND \"ParentJobId\" IS NOT NULL AND \"ParentJobId\" <> \"JobId\")) AND \"ScheduleId\" IS NULL AND \"ScheduleVersionId\" IS NULL AND \"ScheduleFingerprint\" IS NULL AND \"ScheduledForUtc\" IS NULL) OR (\"OperationKind\" = 'Scheduled' AND \"ParentJobId\" IS NULL AND \"ScheduleId\" IS NOT NULL AND \"ScheduleVersionId\" IS NOT NULL AND \"ScheduleFingerprint\" IS NOT NULL AND \"ScheduledForUtc\" IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_artimation_run_admissions_schedule_hash",
                table: "artimation_run_admissions",
                sql: "\"ScheduleFingerprint\" IS NULL OR \"ScheduleFingerprint\" ~ '^[0-9a-f]{64}$'");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_occurrences_RunAdmissionId",
                table: "artimation_run_schedule_occurrences",
                column: "RunAdmissionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_occurrences_TargetOrganizationId_Ru~",
                table: "artimation_run_schedule_occurrences",
                columns: new[] { "TargetOrganizationId", "RunAdmissionId", "ExecutionBindingId", "JobId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_occurrences_TargetOrganizationId_S~1",
                table: "artimation_run_schedule_occurrences",
                columns: new[] { "TargetOrganizationId", "ScheduleVersionId", "EvaluationFromUtc" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_occurrences_TargetOrganizationId_S~2",
                table: "artimation_run_schedule_occurrences",
                columns: new[] { "TargetOrganizationId", "ScheduleVersionId", "ScheduledForUtc" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_occurrences_TargetOrganizationId_S~3",
                table: "artimation_run_schedule_occurrences",
                columns: new[] { "TargetOrganizationId", "ScheduleId", "CreatedAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_occurrences_TargetOrganizationId_Sc~",
                table: "artimation_run_schedule_occurrences",
                columns: new[] { "TargetOrganizationId", "ScheduleId", "ScheduleVersionId" });

            migrationBuilder.AddForeignKey(
                name: "FK_artimation_run_admissions_artimation_run_schedule_versions_~",
                table: "artimation_run_admissions",
                columns: new[] { "TargetOrganizationId", "ScheduleId", "ScheduleVersionId" },
                principalTable: "artimation_run_schedule_versions",
                principalColumns: new[] { "TargetOrganizationId", "ScheduleId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                  IF EXISTS (SELECT 1 FROM artimation_run_schedule_occurrences)
                     OR EXISTS (SELECT 1 FROM artimation_run_admissions WHERE "OperationKind" = 'Scheduled') THEN
                    RAISE EXCEPTION USING ERRCODE = 'P0001', MESSAGE = 'Scheduled occurrence history cannot be removed.';
                  END IF;
                END $$;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_artimation_run_admissions_artimation_run_schedule_versions_~",
                table: "artimation_run_admissions");

            migrationBuilder.DropTable(
                name: "artimation_run_schedule_occurrences");

            migrationBuilder.DropIndex(
                name: "IX_artimation_run_schedules_TargetOrganizationId_Status_Cursor~",
                table: "artimation_run_schedules");

            migrationBuilder.DropCheckConstraint(
                name: "CK_artimation_run_schedules_cursor_state",
                table: "artimation_run_schedules");

            migrationBuilder.DropCheckConstraint(
                name: "CK_artimation_run_schedules_cursor_version",
                table: "artimation_run_schedules");

            migrationBuilder.DropCheckConstraint(
                name: "CK_artimation_run_schedules_uninitialized",
                table: "artimation_run_schedules");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_artimation_run_admissions_TargetOrganizationId_Id_Execution~",
                table: "artimation_run_admissions");

            migrationBuilder.DropIndex(
                name: "IX_artimation_run_admissions_TargetOrganizationId_ScheduleId_S~",
                table: "artimation_run_admissions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_artimation_run_admissions_operation",
                table: "artimation_run_admissions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_artimation_run_admissions_schedule_hash",
                table: "artimation_run_admissions");

            migrationBuilder.DropColumn(
                name: "CursorInitialized",
                table: "artimation_run_schedules");

            migrationBuilder.DropColumn(
                name: "CursorVersionNumber",
                table: "artimation_run_schedules");

            migrationBuilder.DropColumn(
                name: "NextEvaluationAtUtc",
                table: "artimation_run_schedules");

            migrationBuilder.DropColumn(
                name: "NextOccurrenceUtc",
                table: "artimation_run_schedules");

            migrationBuilder.DropColumn(
                name: "ScheduleFingerprint",
                table: "artimation_run_admissions");

            migrationBuilder.DropColumn(
                name: "ScheduleId",
                table: "artimation_run_admissions");

            migrationBuilder.DropColumn(
                name: "ScheduleVersionId",
                table: "artimation_run_admissions");

            migrationBuilder.DropColumn(
                name: "ScheduledForUtc",
                table: "artimation_run_admissions");

            migrationBuilder.AddCheckConstraint(
                name: "CK_artimation_run_admissions_operation",
                table: "artimation_run_admissions",
                sql: "(\"OperationKind\" = 'Manual' AND \"ParentJobId\" IS NULL) OR (\"OperationKind\" IN ('Retry','Rerun') AND \"ParentJobId\" IS NOT NULL AND \"ParentJobId\" <> \"JobId\")");
        }
    }
}
