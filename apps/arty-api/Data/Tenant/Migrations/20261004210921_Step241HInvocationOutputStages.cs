using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241HInvocationOutputStages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_artimation_jobs_Id_TargetOrganizationId_ExecutionId_Executi~",
                table: "artimation_jobs",
                columns: new[] { "Id", "TargetOrganizationId", "ExecutionId", "ExecutionBindingId" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_artimation_job_attempts_Id_JobId_RunnerInstanceId",
                table: "artimation_job_attempts",
                columns: new[] { "Id", "JobId", "RunnerInstanceId" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_artimation_execution_bindings_Id_TargetOrganizationId_Execu~",
                table: "artimation_execution_bindings",
                columns: new[] { "Id", "TargetOrganizationId", "ExecutionId" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_artimation_action_invocations_Id_JobId_AttemptId",
                table: "artimation_action_invocations",
                columns: new[] { "Id", "JobId", "AttemptId" });

            migrationBuilder.CreateTable(
                name: "artimation_invocation_output_stages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UploadOperationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExecutionBindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExecutionId = table.Column<Guid>(type: "uuid", nullable: false),
                    JobId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    InvocationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RunnerInstanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkloadBindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkloadIdentityFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    StorageBindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    StorageBindingFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    OutputKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ExpectedBytes = table.Column<long>(type: "bigint", nullable: false),
                    PartSizeBytes = table.Column<int>(type: "integer", nullable: false),
                    PartCount = table.Column<int>(type: "integer", nullable: false),
                    AdmissionJson = table.Column<string>(type: "jsonb", nullable: false),
                    AdmissionFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    AdmittedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    State = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ProviderSessionId = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_invocation_output_stages", x => x.Id);
                    table.UniqueConstraint("AK_artimation_invocation_output_stages_Id_TargetOrganizationId", x => new { x.Id, x.TargetOrganizationId });
                    table.CheckConstraint("ck_artimation_output_stage_completion", "(\"State\" IN ('Created','Uploading','Completing') AND \"CompletedAtUtc\" IS NULL) OR (\"State\" IN ('Quarantined','Aborted','Expired') AND \"CompletedAtUtc\" IS NOT NULL AND \"CompletedAtUtc\" >= \"AdmittedAtUtc\")");
                    table.CheckConstraint("ck_artimation_output_stage_integrity", "\"ExpectedBytes\" > 0 AND \"PartSizeBytes\" > 0 AND \"PartCount\" BETWEEN 1 AND 10000 AND \"PartCount\" = ((\"ExpectedBytes\" - 1) / \"PartSizeBytes\") + 1 AND \"ExpiresAtUtc\" > \"AdmittedAtUtc\" AND \"WorkloadBindingId\" <> '00000000-0000-0000-0000-000000000000'::uuid AND \"WorkloadIdentityFingerprint\" ~ '^[0-9a-f]{64}$' AND \"StorageBindingFingerprint\" ~ '^[0-9a-f]{64}$' AND \"AdmissionFingerprint\" ~ '^[0-9a-f]{64}$'");
                    table.CheckConstraint("ck_artimation_output_stage_state", "\"State\" IN ('Created','Uploading','Completing','Quarantined','Aborted','Expired')");
                    table.ForeignKey(
                        name: "FK_artimation_invocation_output_stages_artimation_action_invoc~",
                        columns: x => new { x.InvocationId, x.JobId, x.AttemptId },
                        principalTable: "artimation_action_invocations",
                        principalColumns: new[] { "Id", "JobId", "AttemptId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_invocation_output_stages_artimation_execution_bi~",
                        columns: x => new { x.ExecutionBindingId, x.TargetOrganizationId, x.ExecutionId },
                        principalTable: "artimation_execution_bindings",
                        principalColumns: new[] { "Id", "TargetOrganizationId", "ExecutionId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_invocation_output_stages_artimation_job_attempts~",
                        columns: x => new { x.AttemptId, x.JobId, x.RunnerInstanceId },
                        principalTable: "artimation_job_attempts",
                        principalColumns: new[] { "Id", "JobId", "RunnerInstanceId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_invocation_output_stages_artimation_jobs_JobId_T~",
                        columns: x => new { x.JobId, x.TargetOrganizationId, x.ExecutionId, x.ExecutionBindingId },
                        principalTable: "artimation_jobs",
                        principalColumns: new[] { "Id", "TargetOrganizationId", "ExecutionId", "ExecutionBindingId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artimation_invocation_output_parts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StageId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    PartNumber = table.Column<int>(type: "integer", nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256Hex = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ProviderETag = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    RecordedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_invocation_output_parts", x => x.Id);
                    table.CheckConstraint("ck_artimation_output_part_integrity", "\"PartNumber\" BETWEEN 1 AND 10000 AND \"FileSizeBytes\" > 0 AND \"Sha256Hex\" ~ '^[0-9a-f]{64}$'");
                    table.ForeignKey(
                        name: "FK_artimation_invocation_output_parts_artimation_invocation_ou~",
                        columns: x => new { x.StageId, x.TargetOrganizationId },
                        principalTable: "artimation_invocation_output_stages",
                        principalColumns: new[] { "Id", "TargetOrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artimation_invocation_output_stage_receipts",
                columns: table => new
                {
                    StageId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SchemaVersion = table.Column<int>(type: "integer", nullable: false),
                    AdmissionFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ObjectKey = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    ObjectVersionId = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256Hex = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    PartsFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    VerifiedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReceiptFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_invocation_output_stage_receipts", x => x.StageId);
                    table.CheckConstraint("ck_artimation_output_receipt_integrity", "\"SchemaVersion\" = 1 AND \"FileSizeBytes\" > 0 AND \"AdmissionFingerprint\" ~ '^[0-9a-f]{64}$' AND \"Sha256Hex\" ~ '^[0-9a-f]{64}$' AND \"PartsFingerprint\" ~ '^[0-9a-f]{64}$' AND \"ReceiptFingerprint\" ~ '^[0-9a-f]{64}$'");
                    table.ForeignKey(
                        name: "FK_artimation_invocation_output_stage_receipts_artimation_invo~",
                        columns: x => new { x.StageId, x.TargetOrganizationId },
                        principalTable: "artimation_invocation_output_stages",
                        principalColumns: new[] { "Id", "TargetOrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_invocation_output_parts_StageId_PartNumber",
                table: "artimation_invocation_output_parts",
                columns: new[] { "StageId", "PartNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_invocation_output_parts_StageId_TargetOrganizati~",
                table: "artimation_invocation_output_parts",
                columns: new[] { "StageId", "TargetOrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_invocation_output_stage_receipts_StageId_TargetO~",
                table: "artimation_invocation_output_stage_receipts",
                columns: new[] { "StageId", "TargetOrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_invocation_output_stages_AttemptId_JobId_RunnerI~",
                table: "artimation_invocation_output_stages",
                columns: new[] { "AttemptId", "JobId", "RunnerInstanceId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_invocation_output_stages_ExecutionBindingId_Targ~",
                table: "artimation_invocation_output_stages",
                columns: new[] { "ExecutionBindingId", "TargetOrganizationId", "ExecutionId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_invocation_output_stages_InvocationId_JobId_Atte~",
                table: "artimation_invocation_output_stages",
                columns: new[] { "InvocationId", "JobId", "AttemptId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_invocation_output_stages_JobId_TargetOrganizatio~",
                table: "artimation_invocation_output_stages",
                columns: new[] { "JobId", "TargetOrganizationId", "ExecutionId", "ExecutionBindingId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_invocation_output_stages_TargetOrganizationId_In~",
                table: "artimation_invocation_output_stages",
                columns: new[] { "TargetOrganizationId", "InvocationId", "OutputKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_invocation_output_stages_TargetOrganizationId_St~",
                table: "artimation_invocation_output_stages",
                columns: new[] { "TargetOrganizationId", "State", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_invocation_output_stages_UploadOperationId",
                table: "artimation_invocation_output_stages",
                column: "UploadOperationId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Historical execution/output proof must survive rollback. Guard first,
            // before dropping any receipt, part, stage or existing principal key.
            migrationBuilder.Sql("""
                DO $guard$
                BEGIN
                    IF EXISTS (SELECT 1 FROM artimation_invocation_output_stages)
                       OR EXISTS (SELECT 1 FROM artimation_invocation_output_parts)
                       OR EXISTS (SELECT 1 FROM artimation_invocation_output_stage_receipts) THEN
                        RAISE EXCEPTION 'Step241H output staging rollback requires empty immutable output history';
                    END IF;
                END
                $guard$;
                """);
            migrationBuilder.DropTable(
                name: "artimation_invocation_output_parts");

            migrationBuilder.DropTable(
                name: "artimation_invocation_output_stage_receipts");

            migrationBuilder.DropTable(
                name: "artimation_invocation_output_stages");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_artimation_jobs_Id_TargetOrganizationId_ExecutionId_Executi~",
                table: "artimation_jobs");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_artimation_job_attempts_Id_JobId_RunnerInstanceId",
                table: "artimation_job_attempts");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_artimation_execution_bindings_Id_TargetOrganizationId_Execu~",
                table: "artimation_execution_bindings");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_artimation_action_invocations_Id_JobId_AttemptId",
                table: "artimation_action_invocations");
        }
    }
}
