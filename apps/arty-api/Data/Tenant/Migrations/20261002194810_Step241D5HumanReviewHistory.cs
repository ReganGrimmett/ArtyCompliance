using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241D5HumanReviewHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_artimation_jobs_TargetOrganizationId_Id_ExecutionId",
                table: "artimation_jobs",
                columns: new[] { "TargetOrganizationId", "Id", "ExecutionId" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_artimation_job_attempts_JobId_Id",
                table: "artimation_job_attempts",
                columns: new[] { "JobId", "Id" });

            migrationBuilder.CreateTable(
                name: "artimation_human_review_requests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    JobId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExecutionId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    NodeId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    FramePath = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    FrameFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ExecutablePlanFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    RuntimeContextFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    CauseFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    RequestFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    RequestedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_human_review_requests", x => x.Id);
                    table.UniqueConstraint("AK_artimation_human_review_requests_TargetOrganizationId_JobId~", x => new { x.TargetOrganizationId, x.JobId, x.Id, x.RequestFingerprint });
                    table.ForeignKey(
                        name: "FK_artimation_human_review_requests_artimation_job_attempts_Jo~",
                        columns: x => new { x.JobId, x.AttemptId },
                        principalTable: "artimation_job_attempts",
                        principalColumns: new[] { "JobId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_human_review_requests_artimation_jobs_TargetOrga~",
                        columns: x => new { x.TargetOrganizationId, x.JobId, x.ExecutionId },
                        principalTable: "artimation_jobs",
                        principalColumns: new[] { "TargetOrganizationId", "Id", "ExecutionId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artimation_human_review_decisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    JobId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ExpectedReviewConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    ExpectedJobConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Decision = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    DecidedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DecisionFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_human_review_decisions", x => x.Id);
                    table.CheckConstraint("ck_artimation_human_review_decision_kind", "\"Decision\" IN ('Continue', 'Reject', 'Cancel')");
                    table.ForeignKey(
                        name: "FK_artimation_human_review_decisions_artimation_human_review_r~",
                        columns: x => new { x.TargetOrganizationId, x.JobId, x.RequestId, x.RequestFingerprint },
                        principalTable: "artimation_human_review_requests",
                        principalColumns: new[] { "TargetOrganizationId", "JobId", "Id", "RequestFingerprint" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_human_review_decisions_RequestId",
                table: "artimation_human_review_decisions",
                column: "RequestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_human_review_decisions_TargetOrganizationId_Deci~",
                table: "artimation_human_review_decisions",
                columns: new[] { "TargetOrganizationId", "DecidedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_human_review_decisions_TargetOrganizationId_Idem~",
                table: "artimation_human_review_decisions",
                columns: new[] { "TargetOrganizationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_human_review_decisions_TargetOrganizationId_JobI~",
                table: "artimation_human_review_decisions",
                columns: new[] { "TargetOrganizationId", "JobId", "RequestId", "RequestFingerprint" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_human_review_requests_JobId_AttemptId",
                table: "artimation_human_review_requests",
                columns: new[] { "JobId", "AttemptId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_human_review_requests_JobId_FrameFingerprint",
                table: "artimation_human_review_requests",
                columns: new[] { "JobId", "FrameFingerprint" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_human_review_requests_TargetOrganizationId_JobId~",
                table: "artimation_human_review_requests",
                columns: new[] { "TargetOrganizationId", "JobId", "ExecutionId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_human_review_requests_TargetOrganizationId_Reque~",
                table: "artimation_human_review_requests",
                columns: new[] { "TargetOrganizationId", "RequestedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // STEP241D5ECM_FORWARD_ONLY
            throw new System.NotSupportedException(
                "Human-review history cannot be removed by rollback. Use a reviewed forward migration.");
        }
    }
}
