using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step176ArtimationOrchestration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "artimation_jobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ExecutionBindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExecutionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CorrelationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    IdempotencyKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    BindingFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    RunnerType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CloudEnvironment = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    State = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    MaxAttempts = table.Column<int>(type: "integer", nullable: false),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false),
                    RetryBaseDelaySeconds = table.Column<int>(type: "integer", nullable: false),
                    TimeoutSeconds = table.Column<int>(type: "integer", nullable: false),
                    NextAttemptAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancellationRequestedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancellationRequestedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    QueuedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_jobs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artimation_jobs_artimation_execution_bindings_ExecutionBind~",
                        column: x => x.ExecutionBindingId,
                        principalTable: "artimation_execution_bindings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artimation_job_attempts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JobId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptNumber = table.Column<int>(type: "integer", nullable: false),
                    RunnerInstanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    RunnerApplicationVersion = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    RunnerBuildSha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    State = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    LeaseToken = table.Column<Guid>(type: "uuid", nullable: false),
                    LeaseAcquiredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LeaseExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastHeartbeatAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    StartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FailureCode = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    FailureMessage = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Retryable = table.Column<bool>(type: "boolean", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_job_attempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artimation_job_attempts_artimation_jobs_JobId",
                        column: x => x.JobId,
                        principalTable: "artimation_jobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artimation_job_transitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JobId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptId = table.Column<Guid>(type: "uuid", nullable: true),
                    SequenceNumber = table.Column<int>(type: "integer", nullable: false),
                    FromState = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    ToState = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ReasonCode = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    RunnerInstanceId = table.Column<Guid>(type: "uuid", nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_job_transitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_artimation_job_transitions_artimation_jobs_JobId",
                        column: x => x.JobId,
                        principalTable: "artimation_jobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_job_attempts_JobId_AttemptNumber",
                table: "artimation_job_attempts",
                columns: new[] { "JobId", "AttemptNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_job_attempts_LeaseExpiresAtUtc",
                table: "artimation_job_attempts",
                column: "LeaseExpiresAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_job_attempts_LeaseToken",
                table: "artimation_job_attempts",
                column: "LeaseToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_job_attempts_RunnerInstanceId",
                table: "artimation_job_attempts",
                column: "RunnerInstanceId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_job_attempts_State",
                table: "artimation_job_attempts",
                column: "State");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_job_transitions_AttemptId",
                table: "artimation_job_transitions",
                column: "AttemptId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_job_transitions_JobId_SequenceNumber",
                table: "artimation_job_transitions",
                columns: new[] { "JobId", "SequenceNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_job_transitions_OccurredAtUtc",
                table: "artimation_job_transitions",
                column: "OccurredAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_jobs_AssessmentId",
                table: "artimation_jobs",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_jobs_ExecutionBindingId",
                table: "artimation_jobs",
                column: "ExecutionBindingId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_jobs_ExecutionId",
                table: "artimation_jobs",
                column: "ExecutionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_jobs_State_NextAttemptAtUtc",
                table: "artimation_jobs",
                columns: new[] { "State", "NextAttemptAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_jobs_TargetOrganizationId",
                table: "artimation_jobs",
                column: "TargetOrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_jobs_TargetOrganizationId_IdempotencyKey",
                table: "artimation_jobs",
                columns: new[] { "TargetOrganizationId", "IdempotencyKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artimation_job_attempts");

            migrationBuilder.DropTable(
                name: "artimation_job_transitions");

            migrationBuilder.DropTable(
                name: "artimation_jobs");
        }
    }
}
