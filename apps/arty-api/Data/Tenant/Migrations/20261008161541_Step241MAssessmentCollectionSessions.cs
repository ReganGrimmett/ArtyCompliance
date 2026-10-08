using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Arty.Api.Data.Tenant.Migrations
{
    /// <inheritdoc />
    public partial class Step241MAssessmentCollectionSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "artimation_assessment_collection_sessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccessPath = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Designation = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    AccessGrantId = table.Column<Guid>(type: "uuid", nullable: true),
                    IdempotencyKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    RequestFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    ItemCount = table.Column<int>(type: "integer", nullable: false),
                    State = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ReusePolicyFingerprint = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReadyAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_assessment_collection_sessions", x => x.Id);
                    table.UniqueConstraint("AK_artimation_assessment_collection_sessions_TargetOrganizatio~", x => new { x.TargetOrganizationId, x.Id });
                    table.CheckConstraint("CK_artimation_assessment_collection_sessions_count", "\"ItemCount\" BETWEEN 1 AND 100");
                    table.CheckConstraint("CK_artimation_assessment_collection_sessions_ready", "(\"State\" = 'Preparing' AND \"ReadyAtUtc\" IS NULL AND \"ReusePolicyFingerprint\" IS NULL) OR (\"State\" = 'Ready' AND \"ReadyAtUtc\" IS NOT NULL)");
                    table.CheckConstraint("CK_artimation_assessment_collection_sessions_state", "\"State\" IN ('Preparing','Ready')");
                    table.ForeignKey(
                        name: "FK_artimation_assessment_collection_sessions_assessments_Asses~",
                        column: x => x.AssessmentId,
                        principalTable: "assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "artimation_assessment_collection_session_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetOrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Ordinal = table.Column<int>(type: "integer", nullable: false),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    AdmissionId = table.Column<Guid>(type: "uuid", nullable: true),
                    JobId = table.Column<Guid>(type: "uuid", nullable: true),
                    FailureCode = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ConcurrencyToken = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_artimation_assessment_collection_session_items", x => x.Id);
                    table.CheckConstraint("CK_artimation_assessment_collection_session_items_ordinal", "\"Ordinal\" BETWEEN 0 AND 99");
                    table.CheckConstraint("CK_artimation_assessment_collection_session_items_outcome", "(\"AdmissionId\" IS NULL AND \"JobId\" IS NULL AND \"FailureCode\" IS NULL) OR (\"AdmissionId\" IS NOT NULL AND \"JobId\" IS NOT NULL AND \"FailureCode\" IS NULL) OR (\"AdmissionId\" IS NULL AND \"JobId\" IS NULL AND \"FailureCode\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_artimation_assessment_collection_session_items_artifacts_Ar~",
                        column: x => x.ArtifactId,
                        principalTable: "artifacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_assessment_collection_session_items_artimation_a~",
                        columns: x => new { x.TargetOrganizationId, x.SessionId },
                        principalTable: "artimation_assessment_collection_sessions",
                        principalColumns: new[] { "TargetOrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_assessment_collection_session_items_artimation_j~",
                        column: x => x.JobId,
                        principalTable: "artimation_jobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_artimation_assessment_collection_session_items_artimation_r~",
                        column: x => x.AdmissionId,
                        principalTable: "artimation_run_admissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_assessment_collection_session_items_AdmissionId",
                table: "artimation_assessment_collection_session_items",
                column: "AdmissionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_assessment_collection_session_items_ArtifactId",
                table: "artimation_assessment_collection_session_items",
                column: "ArtifactId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_assessment_collection_session_items_JobId",
                table: "artimation_assessment_collection_session_items",
                column: "JobId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_assessment_collection_session_items_SessionId_Ar~",
                table: "artimation_assessment_collection_session_items",
                columns: new[] { "SessionId", "ArtifactId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_assessment_collection_session_items_SessionId_Or~",
                table: "artimation_assessment_collection_session_items",
                columns: new[] { "SessionId", "Ordinal" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_artimation_assessment_collection_session_items_TargetOrgani~",
                table: "artimation_assessment_collection_session_items",
                columns: new[] { "TargetOrganizationId", "SessionId" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_assessment_collection_sessions_AssessmentId",
                table: "artimation_assessment_collection_sessions",
                column: "AssessmentId");

            migrationBuilder.CreateIndex(
                name: "IX_artimation_assessment_collection_sessions_TargetOrganizati~1",
                table: "artimation_assessment_collection_sessions",
                columns: new[] { "TargetOrganizationId", "State", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_artimation_assessment_collection_sessions_TargetOrganizatio~",
                table: "artimation_assessment_collection_sessions",
                columns: new[] { "TargetOrganizationId", "AssessmentId", "IdempotencyKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "artimation_assessment_collection_session_items");

            migrationBuilder.DropTable(
                name: "artimation_assessment_collection_sessions");
        }
    }
}
