using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241GRunScheduleWorker : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_artimation_run_schedule_occurrences_TargetOrganizationId_Id",
                table: "artimation_run_schedule_occurrences",
                columns: new[] { "TargetOrganizationId", "Id" });

            migrationBuilder.CreateTable(
                name: "artimation_run_schedule_dispatch_state",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduleId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduleVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduleFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    EvaluationFromUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpectedScheduleConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    ClaimId = table.Column<Guid>(type: "uuid", nullable: true),
                    ClaimExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConsecutiveFailures = table.Column<int>(type: "integer", nullable: false),
                    NextAttemptAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Outcome = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    LastObservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_run_schedule_dispatch_state", x => x.Id);
                    table.UniqueConstraint("AK_artimation_run_schedule_dispatch_state_TargetOrganizationId~", x => new { x.TargetOrganizationId, x.Id, x.ScheduleId, x.ScheduleVersionId });
                    table.CheckConstraint("CK_artimation_schedule_dispatch_backoff", "(\"Outcome\" IN ('BlockedAuthorizer','BlockedPublication','AuthorityUnavailable','TransientFailure','UncertainCommit')) = (\"NextAttemptAtUtc\" IS NOT NULL)");
                    table.CheckConstraint("CK_artimation_schedule_dispatch_claim", "(\"ClaimId\" IS NULL) = (\"ClaimExpiresAtUtc\" IS NULL)");
                    table.CheckConstraint("CK_artimation_schedule_dispatch_claim_outcome", "(\"Outcome\" = 'Claimed') = (\"ClaimId\" IS NOT NULL)");
                    table.CheckConstraint("CK_artimation_schedule_dispatch_code", "\"Code\" IN ('None','AuthorizerDenied','PublicationDenied','AuthorityUnavailable','PersistenceUnavailable','InternalFailure','SelectionChanged','UncertainCommit')");
                    table.CheckConstraint("CK_artimation_schedule_dispatch_failures", "\"ConsecutiveFailures\" BETWEEN 0 AND 16");
                    table.CheckConstraint("CK_artimation_schedule_dispatch_hash", "\"ScheduleFingerprint\" ~ '^[0-9a-f]{64}$'");
                    table.CheckConstraint("CK_artimation_schedule_dispatch_identity", "\"Id\" <> '00000000-0000-0000-0000-000000000000' AND \"TargetOrganizationId\" <> '00000000-0000-0000-0000-000000000000' AND \"ExpectedScheduleConcurrencyToken\" <> '00000000-0000-0000-0000-000000000000' AND \"LastObservationId\" <> '00000000-0000-0000-0000-000000000000'");
                    table.CheckConstraint("CK_artimation_schedule_dispatch_outcome", "\"Outcome\" IN ('Claimed','Committed','Acknowledged','BlockedAuthorizer','BlockedPublication','AuthorityUnavailable','TransientFailure','Superseded','UncertainCommit')");
                    table.ForeignKey(
                        name: "FK_artimation_run_schedule_dispatch_state_artimation_run_sched~",
                        columns: x => new { x.TargetOrganizationId, x.ScheduleId, x.ScheduleVersionId },
                        principalTable: "artimation_run_schedule_versions",
                        principalColumns: new[] { "TargetOrganizationId", "ScheduleId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artimation_run_schedule_worker_cursor",
                columns: table => new
                {
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    LastScheduleId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_run_schedule_worker_cursor", x => x.TargetOrganizationId);
                });

            migrationBuilder.CreateTable(
                name: "artimation_run_schedule_evaluation_event",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DispatchStateId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduleId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduleVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduleFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    EvaluationFromUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    Origin = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Outcome = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ConsecutiveFailures = table.Column<int>(type: "integer", nullable: false),
                    NextAttemptAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    OccurrenceId = table.Column<Guid>(type: "uuid", nullable: true),
                    PreviousStateConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    ResultStateConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    ObservedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Fingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_run_schedule_evaluation_event", x => x.Id);
                    table.CheckConstraint("CK_artimation_schedule_evaluation_attempt", "\"AttemptId\" <> '00000000-0000-0000-0000-000000000000'");
                    table.CheckConstraint("CK_artimation_schedule_evaluation_code", "\"Code\" IN ('None','AuthorizerDenied','PublicationDenied','AuthorityUnavailable','PersistenceUnavailable','InternalFailure','SelectionChanged','UncertainCommit')");
                    table.CheckConstraint("CK_artimation_schedule_evaluation_failures", "\"ConsecutiveFailures\" BETWEEN 0 AND 16");
                    table.CheckConstraint("CK_artimation_schedule_evaluation_hash", "\"Fingerprint\" ~ '^[0-9a-f]{64}$' AND \"ScheduleFingerprint\" ~ '^[0-9a-f]{64}$'");
                    table.CheckConstraint("CK_artimation_schedule_evaluation_occurrence", "(\"Outcome\" IN ('Committed','Acknowledged')) = (\"OccurrenceId\" IS NOT NULL)");
                    table.CheckConstraint("CK_artimation_schedule_evaluation_origin", "\"Origin\" = 'SystemScheduler'");
                    table.CheckConstraint("CK_artimation_schedule_evaluation_outcome", "\"Outcome\" IN ('Claimed','Committed','Acknowledged','BlockedAuthorizer','BlockedPublication','AuthorityUnavailable','TransientFailure','Superseded','UncertainCommit')");
                    table.CheckConstraint("CK_artimation_schedule_evaluation_token", "\"ResultStateConcurrencyToken\" <> '00000000-0000-0000-0000-000000000000' AND \"ResultStateConcurrencyToken\" <> \"PreviousStateConcurrencyToken\"");
                    table.ForeignKey(
                        name: "FK_artimation_run_schedule_evaluation_event_artimation_run_sch~",
                        columns: x => new { x.TargetOrganizationId, x.OccurrenceId },
                        principalTable: "artimation_run_schedule_occurrences",
                        principalColumns: new[] { "TargetOrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_run_schedule_evaluation_event_artimation_run_sc~1",
                        columns: x => new { x.TargetOrganizationId, x.DispatchStateId, x.ScheduleId, x.ScheduleVersionId },
                        principalTable: "artimation_run_schedule_dispatch_state",
                        principalColumns: new[] { "TargetOrganizationId", "Id", "ScheduleId", "ScheduleVersionId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_dispatch_state_TargetOrganizationI~1",
                table: "artimation_run_schedule_dispatch_state",
                columns: new[] { "TargetOrganizationId", "NextAttemptAtUtc", "ClaimExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_dispatch_state_TargetOrganizationI~2",
                table: "artimation_run_schedule_dispatch_state",
                columns: new[] { "TargetOrganizationId", "ScheduleId", "ScheduleVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_dispatch_state_TargetOrganizationId~",
                table: "artimation_run_schedule_dispatch_state",
                columns: new[] { "TargetOrganizationId", "ScheduleVersionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_evaluation_event_DispatchStateId_Re~",
                table: "artimation_run_schedule_evaluation_event",
                columns: new[] { "DispatchStateId", "ResultStateConcurrencyToken" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_evaluation_event_TargetOrganizatio~1",
                table: "artimation_run_schedule_evaluation_event",
                columns: new[] { "TargetOrganizationId", "DispatchStateId", "ScheduleId", "ScheduleVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_evaluation_event_TargetOrganizatio~2",
                table: "artimation_run_schedule_evaluation_event",
                columns: new[] { "TargetOrganizationId", "ScheduleVersionId", "ObservedAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_evaluation_event_TargetOrganization~",
                table: "artimation_run_schedule_evaluation_event",
                columns: new[] { "TargetOrganizationId", "OccurrenceId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $worker_history$
                BEGIN
                  IF EXISTS (SELECT 1 FROM artimation_run_schedule_dispatch_state)
                     OR EXISTS (SELECT 1 FROM artimation_run_schedule_evaluation_event) THEN
                    RAISE EXCEPTION USING ERRCODE = 'P0001', MESSAGE = 'Schedule worker history must be preserved.';
                  END IF;
                END
                $worker_history$;
                """);
            migrationBuilder.DropTable(
                name: "artimation_run_schedule_evaluation_event");

            migrationBuilder.DropTable(
                name: "artimation_run_schedule_worker_cursor");

            migrationBuilder.DropTable(
                name: "artimation_run_schedule_dispatch_state");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_artimation_run_schedule_occurrences_TargetOrganizationId_Id",
                table: "artimation_run_schedule_occurrences");
        }
    }
}
