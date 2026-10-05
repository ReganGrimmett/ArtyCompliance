using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241KLiveRecorder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "LiveRequested",
                table: "artimation_recording_sessions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "artimation_live_recording_claims",
                columns: table => new
                {
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    RunnerInstanceId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetMachineId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptId = table.Column<Guid>(type: "uuid", nullable: false),
                    LeaseToken = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkloadBindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkloadIdentityFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ProtocolVersion = table.Column<int>(type: "integer", nullable: false),
                    ApplicationVersion = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    BuildSha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    RequestFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ContextFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Fingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_live_recording_claims", x => x.SessionId);
                    table.CheckConstraint("CK_live_recording_claim_deadline", "\"ExpiresAtUtc\" > \"CreatedAtUtc\" AND \"ExpiresAtUtc\" <= \"CreatedAtUtc\" + interval '15 minutes'");
                    table.ForeignKey(
                        name: "FK_artimation_live_recording_claims_artimation_recording_sessi~",
                        column: x => x.SessionId,
                        principalTable: "artimation_recording_sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artimation_live_recording_commands",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExpectedRecordingConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    ActionJson = table.Column<string>(type: "jsonb", nullable: false),
                    Fingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    State = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ProtectedVariablesJson = table.Column<string>(type: "jsonb", nullable: true),
                    ProtectedFrameJson = table.Column<string>(type: "jsonb", nullable: true),
                    ObservationFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AdmittedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_live_recording_commands", x => x.Id);
                    table.CheckConstraint("CK_live_recording_command_completion", "(\"State\" IN ('Succeeded','Failed')) = (\"CompletedAtUtc\" IS NOT NULL)");
                    table.CheckConstraint("CK_live_recording_command_sequence", "\"Sequence\" BETWEEN 1 AND 200");
                    table.CheckConstraint("CK_live_recording_command_state", "\"State\" IN ('Queued','Executing','Succeeded','Failed')");
                    table.ForeignKey(
                        name: "FK_artimation_live_recording_commands_artimation_recording_ses~",
                        column: x => x.SessionId,
                        principalTable: "artimation_recording_sessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_live_recording_claims_TargetOrganizationId_Reque~",
                table: "artimation_live_recording_claims",
                columns: new[] { "TargetOrganizationId", "RequestId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_live_recording_commands_SessionId",
                table: "artimation_live_recording_commands",
                column: "SessionId",
                unique: true,
                filter: "\"State\" IN ('Queued','Executing')");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_live_recording_commands_SessionId_Sequence",
                table: "artimation_live_recording_commands",
                columns: new[] { "SessionId", "Sequence" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Preserve immutable manual authoring provenance. Rollback is supported only before live admission.
            migrationBuilder.Sql("""
                DO $guard$
                BEGIN
                    IF EXISTS (SELECT 1 FROM artimation_live_recording_claims)
                       OR EXISTS (SELECT 1 FROM artimation_live_recording_commands)
                       OR EXISTS (SELECT 1 FROM artimation_recording_sessions WHERE "LiveRequested") THEN
                        RAISE EXCEPTION 'Live recording history exists; migration rollback requires an approved preservation procedure.';
                    END IF;
                END $guard$;
                """);
            migrationBuilder.DropTable(
                name: "artimation_live_recording_claims");

            migrationBuilder.DropTable(
                name: "artimation_live_recording_commands");

            migrationBuilder.DropColumn(
                name: "LiveRequested",
                table: "artimation_recording_sessions");
        }
    }
}
