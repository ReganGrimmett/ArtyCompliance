using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241GRunScheduleManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "artimation_run_schedules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CurrentVersionNumber = table.Column<int>(type: "integer", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_run_schedules", x => x.Id);
                    table.UniqueConstraint("AK_artimation_run_schedules_TargetOrganizationId_Id", x => new { x.TargetOrganizationId, x.Id });
                    table.CheckConstraint("CK_artimation_run_schedules_key", "\"Key\" ~ '^[a-z][a-z0-9._-]{0,127}$'");
                    table.CheckConstraint("CK_artimation_run_schedules_status", "\"Status\" IN ('Active','Paused','Retired')");
                    table.CheckConstraint("CK_artimation_run_schedules_version", "\"CurrentVersionNumber\" >= 1");
                });

            migrationBuilder.CreateTable(
                name: "artimation_run_schedule_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduleId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    SchemaVersion = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Fingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ArtifactDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactDefinitionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ArtimationDefinitionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtimationVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipeSourceType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RecipeOwnerOrganizationId = table.Column<Guid>(type: "uuid", nullable: true),
                    RecipeFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    RunnerType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ServiceType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ExecutablePlanFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConnectionFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    AuthorizerAssessmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    MaxAttempts = table.Column<int>(type: "integer", nullable: false),
                    RetryBaseDelaySeconds = table.Column<int>(type: "integer", nullable: false),
                    TimeoutSeconds = table.Column<int>(type: "integer", nullable: false),
                    InitialVariablesJson = table.Column<string>(type: "jsonb", nullable: false),
                    SchedulingLimitsJson = table.Column<string>(type: "jsonb", nullable: true),
                    RuntimeContextFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: true),
                    AnchorUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TimeZoneId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    RecurrenceRule = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    EndsAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    MisfirePolicy = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    MaximumCatchUpOccurrences = table.Column<int>(type: "integer", nullable: false),
                    MisfireGraceSeconds = table.Column<int>(type: "integer", nullable: false),
                    OverlapPolicy = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    MaximumConcurrentRuns = table.Column<int>(type: "integer", nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_run_schedule_versions", x => x.Id);
                    table.UniqueConstraint("AK_artimation_run_schedule_versions_TargetOrganizationId_Sched~", x => new { x.TargetOrganizationId, x.ScheduleId, x.Id });
                    table.CheckConstraint("CK_artimation_run_schedule_versions_authorizer_scope", "\"AuthorizerAssessmentId\" IS NULL OR (\"AssessmentId\" IS NOT NULL AND \"AuthorizerAssessmentId\" = \"AssessmentId\")");
                    table.CheckConstraint("CK_artimation_run_schedule_versions_end", "\"EndsAtUtc\" IS NULL OR \"EndsAtUtc\" > \"AnchorUtc\"");
                    table.CheckConstraint("CK_artimation_run_schedule_versions_hashes", "\"Fingerprint\" ~ '^[0-9a-f]{64}$' AND \"ArtifactFingerprint\" ~ '^[0-9a-f]{64}$' AND \"RecipeFingerprint\" ~ '^[0-9a-f]{64}$' AND \"ExecutablePlanFingerprint\" ~ '^[0-9a-f]{64}$' AND \"ConnectionFingerprint\" ~ '^[0-9a-f]{64}$' AND (\"RuntimeContextFingerprint\" IS NULL OR \"RuntimeContextFingerprint\" ~ '^[0-9a-f]{64}$')");
                    table.CheckConstraint("CK_artimation_run_schedule_versions_number", "\"VersionNumber\" >= 1 AND \"SchemaVersion\" = 1");
                    table.CheckConstraint("CK_artimation_run_schedule_versions_policy", "\"MisfireGraceSeconds\" BETWEEN 0 AND 86400 AND \"MaximumCatchUpOccurrences\" BETWEEN 1 AND 100 AND \"MaximumConcurrentRuns\" BETWEEN 1 AND 8 AND ((\"MisfirePolicy\" IN ('SkipMissed','CoalesceLatest') AND \"MaximumCatchUpOccurrences\" = 1) OR \"MisfirePolicy\" = 'CatchUpBounded') AND ((\"OverlapPolicy\" = 'SkipWhileActive' AND \"MaximumConcurrentRuns\" = 1) OR \"OverlapPolicy\" = 'AllowBounded')");
                    table.ForeignKey(
                        name: "FK_artimation_run_schedule_versions_artifact_definition_versio~",
                        columns: x => new { x.ArtifactDefinitionVersionId, x.ArtifactDefinitionId },
                        principalTable: "artifact_definition_versions",
                        principalColumns: new[] { "Id", "ArtifactDefinitionId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_run_schedule_versions_artimation_connection_vers~",
                        columns: x => new { x.ConnectionVersionId, x.ConnectionId },
                        principalTable: "artimation_connection_versions",
                        principalColumns: new[] { "Id", "ArtimationConnectionId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_run_schedule_versions_artimation_connections_Tar~",
                        columns: x => new { x.TargetOrganizationId, x.ConnectionId },
                        principalTable: "artimation_connections",
                        principalColumns: new[] { "TargetOrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_run_schedule_versions_artimation_run_schedules_T~",
                        columns: x => new { x.TargetOrganizationId, x.ScheduleId },
                        principalTable: "artimation_run_schedules",
                        principalColumns: new[] { "TargetOrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_run_schedule_versions_assessments_AssessmentId",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_run_schedule_versions_assessments_AuthorizerAsse~",
                        column: x => x.AuthorizerAssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artimation_run_schedule_audit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduleId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScheduleVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Fingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_run_schedule_audit", x => x.Id);
                    table.CheckConstraint("CK_artimation_run_schedule_audit_event", "\"EventType\" IN ('Created','VersionPublished','Paused','Resumed','Retired') AND \"Fingerprint\" ~ '^[0-9a-f]{64}$'");
                    table.ForeignKey(
                        name: "FK_artimation_run_schedule_audit_artimation_run_schedule_versi~",
                        columns: x => new { x.TargetOrganizationId, x.ScheduleId, x.ScheduleVersionId },
                        principalTable: "artimation_run_schedule_versions",
                        principalColumns: new[] { "TargetOrganizationId", "ScheduleId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_run_schedule_audit_artimation_run_schedules_Targ~",
                        columns: x => new { x.TargetOrganizationId, x.ScheduleId },
                        principalTable: "artimation_run_schedules",
                        principalColumns: new[] { "TargetOrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_audit_TargetOrganizationId_Schedul~1",
                table: "artimation_run_schedule_audit",
                columns: new[] { "TargetOrganizationId", "ScheduleId", "OccurredAtUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_audit_TargetOrganizationId_Schedule~",
                table: "artimation_run_schedule_audit",
                columns: new[] { "TargetOrganizationId", "ScheduleId", "ScheduleVersionId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_versions_ArtifactDefinitionVersionI~",
                table: "artimation_run_schedule_versions",
                columns: new[] { "ArtifactDefinitionVersionId", "ArtifactDefinitionId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_versions_AssessmentId",
                table: "artimation_run_schedule_versions",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_versions_AuthorizerAssessmentId",
                table: "artimation_run_schedule_versions",
                column: "AuthorizerAssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_versions_ConnectionVersionId_Connec~",
                table: "artimation_run_schedule_versions",
                columns: new[] { "ConnectionVersionId", "ConnectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_versions_ScheduleId_VersionNumber",
                table: "artimation_run_schedule_versions",
                columns: new[] { "ScheduleId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedule_versions_TargetOrganizationId_Conne~",
                table: "artimation_run_schedule_versions",
                columns: new[] { "TargetOrganizationId", "ConnectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedules_TargetOrganizationId_Key",
                table: "artimation_run_schedules",
                columns: new[] { "TargetOrganizationId", "Key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_run_schedules_TargetOrganizationId_Status",
                table: "artimation_run_schedules",
                columns: new[] { "TargetOrganizationId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artimation_run_schedule_audit");

            migrationBuilder.DropTable(
                name: "artimation_run_schedule_versions");

            migrationBuilder.DropTable(
                name: "artimation_run_schedules");
        }
    }
}
