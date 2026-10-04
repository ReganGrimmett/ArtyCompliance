using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241GRunBatchIntents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_artimation_run_admissions_operation",
                table: "artimation_run_admissions");

            migrationBuilder.AddColumn<string>(
                name: "BatchFingerprint",
                table: "artimation_run_admissions",
                type: "character(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BatchId",
                table: "artimation_run_admissions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BatchItemFingerprint",
                table: "artimation_run_admissions",
                type: "character(64)",
                fixedLength: true,
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BatchItemId",
                table: "artimation_run_admissions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "artimation_run_batch_intents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    BatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    BatchItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    BatchFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    BatchItemFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    AdmissionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExecutionBindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    JobId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Fingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_run_batch_intents", x => x.Id);
                    table.CheckConstraint("CK_artimation_run_batch_intents_hashes", "\"Fingerprint\" ~ '^[0-9a-f]{64}$' AND \"RequestFingerprint\" ~ '^[0-9a-f]{64}$' AND \"BatchFingerprint\" IS NOT NULL AND \"BatchItemFingerprint\" IS NOT NULL AND \"BatchFingerprint\" ~ '^[0-9a-f]{64}$' AND \"BatchItemFingerprint\" ~ '^[0-9a-f]{64}$'");
                    table.ForeignKey(
                        name: "FK_artimation_run_batch_intents_artimation_run_admissions_Targ~",
                        columns: x => new { x.TargetOrganizationId, x.AdmissionId, x.ExecutionBindingId, x.JobId },
                        principalTable: "artimation_run_admissions",
                        principalColumns: new[] { "TargetOrganizationId", "Id", "ExecutionBindingId", "JobId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_admissions_TargetOrganizationId_BatchId_Batc~",
                table: "artimation_run_admissions",
                columns: new[] { "TargetOrganizationId", "BatchId", "BatchItemId" },
                unique: true,
                filter: "\"BatchId\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_artimation_run_admissions_batch",
                table: "artimation_run_admissions",
                sql: "(\"OperationKind\" = 'Bulk' AND \"BatchId\" IS NOT NULL AND \"BatchItemId\" IS NOT NULL AND \"BatchFingerprint\" IS NOT NULL AND \"BatchItemFingerprint\" IS NOT NULL AND \"BatchFingerprint\" ~ '^[0-9a-f]{64}$' AND \"BatchItemFingerprint\" ~ '^[0-9a-f]{64}$') OR (\"OperationKind\" <> 'Bulk' AND \"BatchId\" IS NULL AND \"BatchItemId\" IS NULL AND \"BatchFingerprint\" IS NULL AND \"BatchItemFingerprint\" IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_artimation_run_admissions_operation",
                table: "artimation_run_admissions",
                sql: "(((\"OperationKind\" IN ('Manual','Bulk') AND \"ParentJobId\" IS NULL) OR (\"OperationKind\" IN ('Retry','Rerun') AND \"ParentJobId\" IS NOT NULL AND \"ParentJobId\" <> \"JobId\")) AND \"ScheduleId\" IS NULL AND \"ScheduleVersionId\" IS NULL AND \"ScheduleFingerprint\" IS NULL AND \"ScheduledForUtc\" IS NULL) OR (\"OperationKind\" = 'Scheduled' AND \"ParentJobId\" IS NULL AND \"ScheduleId\" IS NOT NULL AND \"ScheduleVersionId\" IS NOT NULL AND \"ScheduleFingerprint\" IS NOT NULL AND \"ScheduledForUtc\" IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_batch_intents_AdmissionId",
                table: "artimation_run_batch_intents",
                column: "AdmissionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_batch_intents_TargetOrganizationId_Admission~",
                table: "artimation_run_batch_intents",
                columns: new[] { "TargetOrganizationId", "AdmissionId", "ExecutionBindingId", "JobId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_batch_intents_TargetOrganizationId_BatchId_B~",
                table: "artimation_run_batch_intents",
                columns: new[] { "TargetOrganizationId", "BatchId", "BatchItemId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Check before dropping tables, indexes, constraints or receipt pins; never relabel Bulk history as Manual.
            migrationBuilder.Sql("""
                DO $batch_history$
                BEGIN
                    IF EXISTS (SELECT 1 FROM artimation_run_batch_intents) OR EXISTS (SELECT 1 FROM artimation_run_admissions WHERE "OperationKind" = 'Bulk' OR "BatchId" IS NOT NULL OR "BatchItemId" IS NOT NULL) THEN
                        RAISE EXCEPTION USING ERRCODE = 'P0001', MESSAGE = 'Immutable Artimation batch child history prevents rollback.';
                    END IF;
                END $batch_history$;
                """);
            migrationBuilder.DropTable(
                name: "artimation_run_batch_intents");

            migrationBuilder.DropIndex(
                name: "IX_artimation_run_admissions_TargetOrganizationId_BatchId_Batc~",
                table: "artimation_run_admissions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_artimation_run_admissions_batch",
                table: "artimation_run_admissions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_artimation_run_admissions_operation",
                table: "artimation_run_admissions");

            migrationBuilder.DropColumn(
                name: "BatchFingerprint",
                table: "artimation_run_admissions");

            migrationBuilder.DropColumn(
                name: "BatchId",
                table: "artimation_run_admissions");

            migrationBuilder.DropColumn(
                name: "BatchItemFingerprint",
                table: "artimation_run_admissions");

            migrationBuilder.DropColumn(
                name: "BatchItemId",
                table: "artimation_run_admissions");

            migrationBuilder.AddCheckConstraint(
                name: "CK_artimation_run_admissions_operation",
                table: "artimation_run_admissions",
                sql: "(((\"OperationKind\" = 'Manual' AND \"ParentJobId\" IS NULL) OR (\"OperationKind\" IN ('Retry','Rerun') AND \"ParentJobId\" IS NOT NULL AND \"ParentJobId\" <> \"JobId\")) AND \"ScheduleId\" IS NULL AND \"ScheduleVersionId\" IS NULL AND \"ScheduleFingerprint\" IS NULL AND \"ScheduledForUtc\" IS NULL) OR (\"OperationKind\" = 'Scheduled' AND \"ParentJobId\" IS NULL AND \"ScheduleId\" IS NOT NULL AND \"ScheduleVersionId\" IS NOT NULL AND \"ScheduleFingerprint\" IS NOT NULL AND \"ScheduledForUtc\" IS NOT NULL)");
        }
    }
}
