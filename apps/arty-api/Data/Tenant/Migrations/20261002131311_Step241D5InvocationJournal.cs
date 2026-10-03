using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241D5InvocationJournal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "artimation_action_invocations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JobId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    InvocationKey = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    FramePath = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    NodeId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ActionType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ActionVersion = table.Column<int>(type: "integer", nullable: false),
                    PlanFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    InputFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    State = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    OutputsJson = table.Column<string>(type: "jsonb", nullable: true),
                    OutcomeFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: true),
                    FailureCode = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    FailureMessage = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    StartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_action_invocations", x => x.Id);
                    table.CheckConstraint("ck_artimation_invocation_outcome", "(\"State\" = 'Running' AND \"CompletedAtUtc\" IS NULL AND \"OutputsJson\" IS NULL AND \"OutcomeFingerprint\" IS NULL) OR (\"State\" IN ('Succeeded','Failed') AND \"CompletedAtUtc\" IS NOT NULL AND \"CompletedAtUtc\" >= \"StartedAtUtc\" AND \"OutputsJson\" IS NOT NULL AND \"OutcomeFingerprint\" IS NOT NULL) OR (\"State\" = 'InDoubt' AND \"CompletedAtUtc\" IS NOT NULL AND \"CompletedAtUtc\" >= \"StartedAtUtc\" AND \"OutputsJson\" IS NULL AND \"OutcomeFingerprint\" IS NULL)");
                    table.CheckConstraint("ck_artimation_invocation_state", "\"State\" IN ('Running','Succeeded','Failed','InDoubt')");
                    table.CheckConstraint("ck_artimation_invocation_version", "\"ActionVersion\" > 0");
                    table.ForeignKey(
                        name: "FK_artimation_action_invocations_artimation_job_attempts_Attem~",
                        column: x => x.AttemptId,
                        principalTable: "artimation_job_attempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_action_invocations_artimation_jobs_JobId",
                        column: x => x.JobId,
                        principalTable: "artimation_jobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artimation_invocation_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InvocationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    SequenceNumber = table.Column<int>(type: "integer", nullable: false),
                    State = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    OutcomeFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_invocation_events", x => x.Id);
                    table.CheckConstraint("ck_artimation_invocation_event_sequence", "(\"SequenceNumber\" = 1 AND \"State\" = 'Running') OR (\"SequenceNumber\" = 2 AND \"State\" IN ('Succeeded','Failed','InDoubt'))");
                    table.ForeignKey(
                        name: "FK_artimation_invocation_events_artimation_action_invocations_~",
                        column: x => x.InvocationId,
                        principalTable: "artimation_action_invocations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_invocation_events_artimation_job_attempts_Attemp~",
                        column: x => x.AttemptId,
                        principalTable: "artimation_job_attempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_action_invocations_AttemptId",
                table: "artimation_action_invocations",
                column: "AttemptId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_action_invocations_JobId_InvocationKey",
                table: "artimation_action_invocations",
                columns: new[] { "JobId", "InvocationKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_action_invocations_JobId_State",
                table: "artimation_action_invocations",
                columns: new[] { "JobId", "State" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_invocation_events_AttemptId",
                table: "artimation_invocation_events",
                column: "AttemptId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_invocation_events_InvocationId_SequenceNumber",
                table: "artimation_invocation_events",
                columns: new[] { "InvocationId", "SequenceNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new System.InvalidOperationException(
                "Artimation invocation history is forward-only. Disable the capability without deleting durable outcomes.");
        }
    }
}
